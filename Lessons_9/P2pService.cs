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
        public string Status { get; set; } = "OFFLINE";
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

    public P2pService(BlockChain blockChain, int port)
    {
        _blockChain = blockChain;
        _listener = new TcpListener(IPAddress.Any, port);
    }

    public void AddPeer(string ip, int port)
    {
        _peers.Add(new Peer(ip, port));
    }

    public async Task SendBroadcastAsync<T>(string type, T data)
    {
        foreach (var peer in _peers)
        {
            await SendMessageAsync(type, data, peer.Ip, peer.Port);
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

        using var client = new TcpClient();
        await client.ConnectAsync(ipAddress, port);
        using var writer = CreateWriter(client.GetStream());
        await WriteMessageAsync(writer, message);
    }

    public async Task CheckPeersAsync()
    {
        foreach (var peer in _peers)
        {
            using var timeout = new CancellationTokenSource(
                TimeSpan.FromSeconds(3));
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
                    ProcessMessage(response);
                    peer.Status = "ONLINE";
                    peer.PingMilliseconds = stopwatch.ElapsedMilliseconds;
                }
                else
                {
                    SetOffline(peer);
                }
            }
            catch (OperationCanceledException)
            {
                SetOffline(peer);
            }
            catch (SocketException)
            {
                SetOffline(peer);
            }
            catch (IOException)
            {
                SetOffline(peer);
            }
            catch (JsonException)
            {
                SetOffline(peer);
            }

            var pingResult = peer.PingMilliseconds.HasValue
                ? $" ({peer.PingMilliseconds.Value} ms)"
                : string.Empty;
            Console.WriteLine(
                $"{peer.Ip}:{peer.Port} - {peer.Status}{pingResult}");
        }
    }

    private async Task ListenAsync()
    {
        while (true)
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
            case "PING":
                return new NetworkMessage
                {
                    Type = "PONG",
                    Data = JsonSerializer.SerializeToElement(new { })
                };
            case "PONG":
                break;
            default:
                Console.WriteLine(
                    $"Unknown message type: {networkMessage.Type}");
                break;
        }

        return null;
    }

    private void HandleBlock(JsonElement jsonElement)
    {
        var block = jsonElement.Deserialize<Block>();
        if (block != null)
        {
            lock (_blockChain)
            {
                if (_blockChain.TryAddBlock(block))
                {
                    Console.WriteLine(
                        $"Отримано блок #{block.Index} від іншого вузла.");
                }
                else
                {
                    Console.WriteLine(
                        $"Блок #{block.Index} відхилено: він не підходить до поточного ланцюжка.");
                }
            }
        }
    }

    private void HandleTransaction(JsonElement jsonElement)
    {
        var transaction = jsonElement.Deserialize<Transaction>();
        if (transaction == null)
        {
            Console.WriteLine("Вузол надіслав порожню транзакцію.");
            return;
        }

        lock (_blockChain)
        {
            var validationResult =
                _transactionService.ValidateTransactionBalance(
                    transaction,
                    _blockChain.Chain,
                    _blockChain.Mempool.Pending.ToList());

            if (!validationResult.IsValid)
            {
                Console.WriteLine(
                    $"Транзакцію {transaction.Id} відхилено: " +
                    validationResult.ErrorMessage);
                return;
            }

            var addResult =
                _blockChain.Mempool.AddTransaction(transaction);
            if (!addResult.isValid)
            {
                Console.WriteLine(
                    $"Транзакцію {transaction.Id} не додано до мемпулу: " +
                    addResult.errorMessage);
                return;
            }

            Console.WriteLine(
                $"Отримано транзакцію від іншого вузла. TxId: {transaction.Id}");
        }
    }

    private static StreamReader CreateReader(NetworkStream stream)
    {
        return new StreamReader(stream, Encoding.UTF8, true, 1024, true);
    }

    private static StreamWriter CreateWriter(NetworkStream stream)
    {
        return new StreamWriter(stream, Encoding.UTF8, 1024, true)
        {
            AutoFlush = true
        };
    }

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
