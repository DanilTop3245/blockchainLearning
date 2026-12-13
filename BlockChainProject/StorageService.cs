using System.Text.Json;

namespace BlockChainITStep;

public sealed record PeerEndpoint(string Ip, int Port);

public sealed class BlockchainStateDto
{
    public int Difficulty { get; set; } = 1;
    public List<Block> Chain { get; set; } = new();
}

public sealed class WalletsStateDto
{
    public string? ActiveWalletAddress { get; set; }
    public List<Wallet> Wallets { get; set; } = new();
}

public class StorageService
{
    private readonly string _nodeDirectory;
    private readonly object _fileLock = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public StorageService(int port)
    {
        _nodeDirectory = Path.Combine(
            AppContext.BaseDirectory,
            "data",
            $"node_{port}"
        );
        Directory.CreateDirectory(_nodeDirectory);
    }

    public String NodeDirectory => _nodeDirectory;
    private string GetPath(string fileName) => Path.Combine(_nodeDirectory, fileName);

    private void SaveAtomic<T>(string fileName, T data)
    {
        lock (_fileLock)
        {
            Directory.CreateDirectory(_nodeDirectory);
            var targetPath = GetPath(fileName);
            var tempPath = targetPath + ".tmp";
            var json = JsonSerializer.Serialize(data, JsonOptions);
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, targetPath, overwrite: true);
        }
    }

    private T? LoadSafe<T>(string fileName, string label) where T : class
    {
        var path = GetPath(fileName);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Storage] Пошкоджений або невалідний файл {label} ({fileName}): {ex.Message}");
            return null;
        }
    }

    public void SaveBlockchain(List<Block> chain, int difficulty)
    {
        SaveAtomic("blockchain.json", new BlockchainStateDto
        {
            Difficulty = difficulty,
            Chain = chain
        });
    }

    public BlockchainStateDto? LoadBlockchain() =>
        LoadSafe<BlockchainStateDto>("blockchain.json", "блокчейну");

    public void SaveMempool(IReadOnlyList<Transaction> transactions)
    {
        SaveAtomic("mempool.json", transactions.ToList());
    }

    public List<Transaction>? LoadMempool() =>
        LoadSafe<List<Transaction>>("mempool.json", "мемпулу");
    
    public void SaveWallets(WalletService walletService)
    {
        SaveAtomic("wallets.json", new WalletsStateDto
        {
            ActiveWalletAddress = walletService.ActiveWalletAddress,
            Wallets = walletService.Wallets
        });
    }

    public WalletsStateDto? LoadWallets() =>
        LoadSafe<WalletsStateDto>("wallets.json", "гаманців");

    public void SavePeers(IEnumerable<PeerEndpoint> peers)
    {
        SaveAtomic("peers.json", peers.ToList());
    }

    public List<PeerEndpoint>? LoadPeers() =>
        LoadSafe<List<PeerEndpoint>>("peers.json", "учасників мережі");
}
