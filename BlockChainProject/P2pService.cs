using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using BlockChainITStep;

public class P2pService
{
    private sealed class Peer
    {
        public string Ip { get; }
        public int Port { get; }
        public string Status { get; set; } = "UNKNOWN";
        public long? PingMilliseconds { get; set; }

        public Peer(string ip, int port)
        {
            Ip = ip;
            Port = port;
        }
    }

    private readonly BlockChain _blockChain;
    private readonly TransactionService _transactionService = new();
    private readonly TcpListener _listener;
    private readonly List<Peer> _peers = new();
    private readonly object _peersLock = new();

    public string SelfIp { get; }
    public int SelfPort { get; }
    public Action? OnStateChanged { get; set; }

    public P2pService(BlockChain blockChain, int port, string selfIp = "127.0.0.1")
    {
        _blockChain = blockChain;
        SelfIp = selfIp;
        SelfPort = port;
        _listener = new TcpListener(IPAddress.Any, port);
    }

    public List<PeerEndpoint> GetPeersSnapshot()
    {
        lock (_peersLock)
        {
            return _peers.Select(p => new PeerEndpoint(p.Ip, p.Port)).ToList();
        }
    }

    public bool AddPeer(string ip, int port)
    {
        if (string.IsNullOrWhiteSpace(ip) || port <= 0 || port > 65535)
        {
            return false;
        }

        var normalizedIp = ip.Trim();
        if (normalizedIp.Equals("localhost", StringComparison.OrdinalIgnoreCase))
        {
            normalizedIp = "127.0.0.1";
        }

        // Забороняємо додавати власну адресу
        if (port == SelfPort &&
            (normalizedIp == SelfIp || normalizedIp == "127.0.0.1"))
        {
            return false;
        }

        lock (_peersLock)
        {
            if (_peers.Any(p => p.Ip == normalizedIp && p.Port == port))
            {
                return false;
            }

            _peers.Add(new Peer(normalizedIp, port));
        }

        OnStateChanged?.Invoke();
        return true;
    }

    public void LoadPeers(IEnumerable<PeerEndpoint>? peers)
    {
        if (peers == null)
        {
            return;
        }

        foreach (var peer in peers)
        {
            AddPeer(peer.Ip, peer.Port);
        }
    }

    public async Task ConnectToSeedNodeAsync(string seedIp, int seedPort)
    {
        AddPeer(seedIp, seedPort);

        // 1. Отримуємо список учасників від стартової ноди
        var peersResponse = await SendRequestAsync(
            "GET_PEERS",
            new { },
            seedIp,
            seedPort);

        if (peersResponse?.Type == "PEERS_LIST")
        {
            var discovered = peersResponse.Data.Deserialize<List<PeerEndpoint>>();
            if (discovered != null)
            {
                foreach (var p in discovered)
                {
                    AddPeer(p.Ip, p.Port);
                }
            }
        }

        // 2. Повідомляємо всіх відомих учасників про своє існування
        var selfInfo = new PeerEndpoint(SelfIp, SelfPort);
        await SendBroadcastAsync("ANNOUNCE_PEER", selfInfo);

        // 3. Синхронізуємо блокчейн та мемпул
        await SyncWithPeersAsync();
    }

    public async Task SyncWithPeersAsync()
    {
        var peers = GetPeersSnapshot();
        var chainUpdated = false;
        var mempoolAdded = 0;

        foreach (var peer in peers)
        {
            var chainResp = await SendRequestAsync("GET_CHAIN", new { }, peer.Ip, peer.Port);
            if (chainResp?.Type == "CHAIN_RESPONSE")
            {
                var remoteChain = chainResp.Data.Deserialize<List<Block>>();
                if (remoteChain != null && _blockChain.TryReplaceChain(remoteChain))
                {
                    chainUpdated = true;
                }
            }

            var mempoolResp = await SendRequestAsync("GET_MEMPOOL", new { }, peer.Ip, peer.Port);
            if (mempoolResp?.Type == "MEMPOOL_RESPONSE")
            {
                var remoteTxs = mempoolResp.Data.Deserialize<List<Transaction>>();
                if (remoteTxs != null)
                {
                    mempoolAdded += _blockChain.LoadMempoolTransactions(remoteTxs);
                }
            }
        }

        if (chainUpdated || mempoolAdded > 0)
        {
            OnStateChanged?.Invoke();
            Console.WriteLine(
                $"[Sync] Синхронізація завершена. Блоків у ланцюжку: {_blockChain.Chain.Count}, додано в Mempool: {mempoolAdded}.");
        }
        else
        {
            Console.WriteLine("[Sync] Локальний стан актуальний.");
        }
    }

    public async Task<MerkleProofResponse?> RequestMerkleProofAsync(
        string txId,
        string? targetIp = null,
        int? targetPort = null)
    {
        if (!string.IsNullOrWhiteSpace(targetIp) && targetPort.HasValue)
        {
            var resp = await SendRequestAsync("GET_MERKLE_PROOF", txId, targetIp, targetPort.Value);
            return resp?.Type == "MERKLE_PROOF_RESPONSE"
                ? resp.Data.Deserialize<MerkleProofResponse>()
                : null;
        }

        var peers = GetPeersSnapshot();
        MerkleProofResponse? lastResponse = null;

        foreach (var peer in peers)
        {
            var resp = await SendRequestAsync("GET_MERKLE_PROOF", txId, peer.Ip, peer.Port);
            if (resp?.Type == "MERKLE_PROOF_RESPONSE")
            {
                var proofResp = resp.Data.Deserialize<MerkleProofResponse>();
                if (proofResp != null)
                {
                    lastResponse = proofResp;
                    if (proofResp.Status == "Confirmed")
                    {
                        return proofResp;
                    }
                }
            }
        }

        return lastResponse;
    }

    public async Task SendBroadcastAsync<T>(string type, T data)
    {
        var peers = GetPeersSnapshot();
        foreach (var peer in peers)
        {
            try
            {
                await SendMessageAsync(type, data, peer.Ip, peer.Port);
            }
            catch
            {
                // Недоступність окремої ноди не перешкоджає роботі з іншими
            }
        }
    }

    public async Task SendMessageAsync<T>(
        string type,
        T data,
        string ipAddress,
        int port)
    {
        var message = new NetworkMessage
        {
            Type = type,
            Data = JsonSerializer.SerializeToElement(data)
        };

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        using var client = new TcpClient();
        await client.ConnectAsync(ipAddress, port, timeout.Token);
        using var writer = CreateWriter(client.GetStream());
        await WriteMessageAsync(writer, message, timeout.Token);
    }

    public async Task<NetworkMessage?> SendRequestAsync<T>(
        string type,
        T data,
        string ipAddress,
        int port)
    {
        try
        {
            var message = new NetworkMessage
            {
                Type = type,
                Data = JsonSerializer.SerializeToElement(data)
            };

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            using var client = new TcpClient();
            await client.ConnectAsync(ipAddress, port, timeout.Token);

            var stream = client.GetStream();
            using var reader = CreateReader(stream);
            using var writer = CreateWriter(stream);

            await WriteMessageAsync(writer, message, timeout.Token);
            var responseJson = await reader.ReadLineAsync(timeout.Token);

            return string.IsNullOrEmpty(responseJson)
                ? null
                : JsonSerializer.Deserialize<NetworkMessage>(responseJson);
        }
        catch
        {
            return null;
        }
    }

    public async Task CheckPeersAsync()
    {
        List<Peer> peersCopy;
        lock (_peersLock)
        {
            peersCopy = _peers.ToList();
        }

        if (peersCopy.Count == 0)
        {
            Console.WriteLine("Список відомих вузлів порожній.");
            return;
        }

        foreach (var peer in peersCopy)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            using var client = new TcpClient();

            try
            {
                await client.ConnectAsync(peer.Ip, peer.Port, timeout.Token);

                var stream = client.GetStream();
                using var reader = CreateReader(stream);
                using var writer = CreateWriter(stream);
                var ping = new NetworkMessage
                {
                    Type = "PING",
                    Data = JsonSerializer.SerializeToElement(new { })
                };
                var stopwatch = Stopwatch.StartNew();

                await WriteMessageAsync(writer, ping, timeout.Token);
                var responseJson = await reader.ReadLineAsync(timeout.Token);
                stopwatch.Stop();

                var response = responseJson == null
                    ? null
                    : JsonSerializer.Deserialize<NetworkMessage>(responseJson);
                if (response?.Type == "PONG")
                {
                    peer.Status = "ONLINE";
                    peer.PingMilliseconds = stopwatch.ElapsedMilliseconds;
                }
                else
                {
                    SetOffline(peer);
                }
            }
            catch
            {
                SetOffline(peer);
            }

            var pingResult = peer.PingMilliseconds.HasValue
                ? $" ({peer.PingMilliseconds.Value} ms)"
                : string.Empty;
            Console.WriteLine($"{peer.Ip}:{peer.Port} - {peer.Status}{pingResult}");
        }
    }

    private async Task ListenAsync()
    {
        while (true)
        {
            try
            {
                using var client = await _listener.AcceptTcpClientAsync();
                var stream = client.GetStream();
                using var reader = CreateReader(stream);
                using var writer = CreateWriter(stream);
                var jsonData = await reader.ReadLineAsync();
                if (string.IsNullOrEmpty(jsonData))
                {
                    continue;
                }

                var message = JsonSerializer.Deserialize<NetworkMessage>(jsonData);
                if (message != null)
                {
                    var response = ProcessMessage(message);
                    if (response != null)
                    {
                        await WriteMessageAsync(writer, response);
                    }
                }
            }
            catch
            {
                // Ігноруємо розірвані з'єднання окремих клієнтів
            }
        }
    }

    private NetworkMessage? ProcessMessage(NetworkMessage networkMessage)
    {
        switch (networkMessage.Type)
        {
            case "Block":
                HandleBlock(networkMessage.Data);
                break;
            case "Transaction":
                HandleTransaction(networkMessage.Data);
                break;
            case "ANNOUNCE_PEER":
                var announced = networkMessage.Data.Deserialize<PeerEndpoint>();
                if (announced != null && AddPeer(announced.Ip, announced.Port))
                {
                    Console.WriteLine($"[P2P] Новий учасник мережі: {announced.Ip}:{announced.Port}");
                }
                break;
            case "GET_PEERS":
                var knownPeers = GetPeersSnapshot();
                knownPeers.Add(new PeerEndpoint(SelfIp, SelfPort));
                return new NetworkMessage
                {
                    Type = "PEERS_LIST",
                    Data = JsonSerializer.SerializeToElement(knownPeers)
                };
            case "GET_CHAIN":
                List<Block> chainCopy;
                lock (_blockChain)
                {
                    chainCopy = _blockChain.Chain.ToList();
                }
                return new NetworkMessage
                {
                    Type = "CHAIN_RESPONSE",
                    Data = JsonSerializer.SerializeToElement(chainCopy)
                };
            case "GET_MEMPOOL":
                List<Transaction> mempoolCopy;
                lock (_blockChain)
                {
                    mempoolCopy = _blockChain.Mempool.Pending.ToList();
                }
                return new NetworkMessage
                {
                    Type = "MEMPOOL_RESPONSE",
                    Data = JsonSerializer.SerializeToElement(mempoolCopy)
                };
            case "GET_MERKLE_PROOF":
                var txId = networkMessage.Data.Deserialize<string>() ?? string.Empty;
                var proofResponse = _blockChain.BuildMerkleProofResponse(txId);
                return new NetworkMessage
                {
                    Type = "MERKLE_PROOF_RESPONSE",
                    Data = JsonSerializer.SerializeToElement(proofResponse)
                };
            case "PING":
                return new NetworkMessage
                {
                    Type = "PONG",
                    Data = JsonSerializer.SerializeToElement(new { })
                };
            case "PONG":
                break;
            default:
                Console.WriteLine($"Unknown message type: {networkMessage.Type}");
                break;
        }

        return null;
    }

    private void HandleBlock(JsonElement jsonElement)
    {
        var block = jsonElement.Deserialize<Block>();
        if (block == null)
        {
            return;
        }

        var added = false;
        lock (_blockChain)
        {
            if (_blockChain.Chain.Any(b => b.Hash == block.Hash))
            {
                return; // Вже маємо цей блок — зупиняємо повторну розсилку
            }

            added = _blockChain.TryAddBlock(block);
        }

        if (added)
        {
            Console.WriteLine($"[P2P] Отримано та додано блок #{block.Index}.");
            OnStateChanged?.Invoke();
            _ = SendBroadcastAsync("Block", block);
        }
    }

    private void HandleTransaction(JsonElement jsonElement)
    {
        var transaction = jsonElement.Deserialize<Transaction>();
        if (transaction == null)
        {
            return;
        }

        var added = false;
        lock (_blockChain)
        {
            if (_blockChain.Mempool.Pending.Any(t => t.Id == transaction.Id) ||
                _blockChain.Chain.Any(b => b.Transactions.Any(t => t.Id == transaction.Id)))
            {
                return; // Вже бачили цю транзакцію — зупиняємо цикл
            }

            var validationResult = _transactionService.ValidateTransactionBalance(
                transaction,
                _blockChain.Chain,
                _blockChain.Mempool.Pending.ToList());

            if (!validationResult.IsValid)
            {
                return;
            }

            var addResult = _blockChain.Mempool.AddTransaction(transaction);
            added = addResult.isValid;
        }

        if (added)
        {
            Console.WriteLine($"[P2P] Отримано транзакцію. TxId: {transaction.Id}");
            OnStateChanged?.Invoke();
            _ = SendBroadcastAsync("Transaction", transaction);
        }
    }

    private static StreamReader CreateReader(NetworkStream stream) =>
        new(stream, Encoding.UTF8, true, 1024, true);

    private static StreamWriter CreateWriter(NetworkStream stream) =>
        new(stream, Encoding.UTF8, 1024, true) { AutoFlush = true };

    private static async Task WriteMessageAsync(
        StreamWriter writer,
        NetworkMessage message,
        CancellationToken cancellationToken = default)
    {
        await writer.WriteLineAsync(
            JsonSerializer.Serialize(message).AsMemory(),
            cancellationToken);
    }

    private static void SetOffline(Peer peer)
    {
        peer.Status = "OFFLINE";
        peer.PingMilliseconds = null;
    }

    public void StartListening()
    {
        _listener.Start();
        Task.Run(() => ListenAsync());
    }
}