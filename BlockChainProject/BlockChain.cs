using System.Collections.Generic;
using System.Threading.Tasks.Dataflow;

namespace BlockChainITStep;

public enum TransactionSearchMode
{
    All,
    Sent,
    Received
}

public class BlockChain
{
    public List<Block> Chain { get; set; }
    private readonly HashingService _hashingService;
    private readonly MiningService _miningService;
    private readonly MerkleService _merkleService;
    private readonly TransactionService _transactionService = new();
    private readonly BalanceService _balanceService = new();
    private int _difficulty = 1;
    private readonly decimal _miningReward = 10; // Награда за нахождение блока
    private const int HalvingInterval = 5;
    private int _maxTransactionsPerBlock = 4;
    public readonly decimal _targetBlockTime = 2; // Целевое время для нахождения блока в секундах
    public readonly int _adjustmentEveryNBlocks = 3; // Количество блоков, после которых будет происходить корректировка сложности

    public Mempool Mempool { get; private set; }
    private readonly WalletService _walletService;

    public int MaxTransactionsPerBlock
    {
        get => _maxTransactionsPerBlock;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            _maxTransactionsPerBlock = value;
        }
    }

    public BlockChain(int difficulty)
    {
        Chain = new List<Block>();
        _hashingService = new HashingService();
        _miningService = new MiningService(_hashingService);
        _merkleService = new MerkleService(_hashingService);
        _difficulty = difficulty; // Устанавливаем сложность майнинга (количество ведущих нулей)
        _walletService = new WalletService();
        Mempool = new Mempool(_transactionService);
        AddGenesisBlock("Genesis Block");

    }

    private void AddGenesisBlock(string data)
    {
        var genesisBlock = new Block
        {
            Index = 0,
            Data = data,
            Transactions = new(),
            PrevHash = "0",
            TimeStamp = DateTime.Parse("2023-01-01T00:00:00Z"),
            Author = "Dani",
            DifficultyAtMining = _difficulty
        };

        genesisBlock.MerkleRoot =
            _merkleService.ComputeMerkleRoot(genesisBlock.Transactions);
        genesisBlock.Hash = _hashingService.ComputeBlockHash(genesisBlock);
        Chain.Add(genesisBlock);
    }

    public void MineBlock(string minerAddress)
    {
        MineBlockAsync(minerAddress).GetAwaiter().GetResult();
    }

    public async Task MineBlockAsync(
        string minerAddress,
        bool showMiningDetails = true)
    {
        if (string.IsNullOrWhiteSpace(minerAddress))
        {
            throw new ArgumentException(
                "Miner address is required.",
                nameof(minerAddress));
        }

        PrintExpiredTransactionsRemoved(Mempool.RemoveExpiredTransactions());
        var transactionsToMine = Mempool.PeekTransactions(
            MaxTransactionsPerBlock - 1);
        await AddBlockCore(
            transactionsToMine,
            minerAddress,
            showMiningDetails);
    }

    public async Task AddBlock(List<Transaction> transactions, string minerAddress)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        if (string.IsNullOrWhiteSpace(minerAddress))
        {
            throw new ArgumentException(
                "Miner address is required.",
                nameof(minerAddress));
        }

        var expiredTransactions = Mempool.RemoveExpiredTransactions();
        PrintExpiredTransactionsRemoved(expiredTransactions);
        var expiredTransactionIds = expiredTransactions
            .Select(transaction => transaction.Id)
            .ToHashSet(StringComparer.Ordinal);
        var transactionsToMine = transactions
            .Where(transaction =>
                transaction == null ||
                !expiredTransactionIds.Contains(transaction.Id))
            .ToList();

        await AddBlockCore(transactionsToMine, minerAddress);
    }

    private async Task AddBlockCore(
        List<Transaction> transactions,
        string minerAddress,
        bool showMiningDetails = true)
    {
        if (transactions.Count + 1 > MaxTransactionsPerBlock)
        {
            throw new ArgumentException(
                $"A block can contain at most {MaxTransactionsPerBlock} transactions, including coinbase.",
                nameof(transactions));
        }

        var transactionIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var transaction in transactions)
        {
            ArgumentNullException.ThrowIfNull(transaction);

            if (!transactionIds.Add(transaction.Id))
            {
                throw new ArgumentException(
                    $"Duplicate transaction Id: {transaction.Id}");
            }

            var validationResult = _transactionService.ValidateTransaction(transaction);
            if (!validationResult.IsValid)
            {
                throw new ArgumentException(
                    $"Invalid transaction: {validationResult.ErrorMessage}");
            }
            if (transaction.IsCoinbase)
            {
                throw new ArgumentException(
                    "Coinbase transactions can only be created while mining.");
            }

            var balanceCheck = _transactionService.ValidateBalance(
                transaction,
                Chain,
                transactions);
            if (!balanceCheck.IsValid)
            {
                throw new ArgumentException(
                    $"Invalid transaction: {balanceCheck.ErrorMessage}");
            }
        }

        var totalFees = transactions.Sum(transaction => transaction.Fee);
        var coinbaseTransaction = Transaction.CreateCoinbaseTransaction(
            minerAddress,
            GetCurrentReward() + totalFees);
        var transactionCopy = new List<Transaction>
        {
            coinbaseTransaction
        };

        transactionCopy.AddRange(transactions);
        var lastBlock = Chain[Chain.Count - 1];
        var newBlock = new Block
        {
            Index = lastBlock.Index + 1,
            Transactions = transactionCopy,
            PrevHash = lastBlock.Hash,
            MerkleRoot = _merkleService.ComputeMerkleRoot(transactionCopy),
            TimeStamp = DateTime.Now,
            Author = minerAddress
        };

        newBlock.DifficultyAtMining = _difficulty; // Сохраняем текущую сложность майнинга в блоке
        await _miningService.MineBlockAsync(
            newBlock,
            _difficulty,
            showMiningDetails);
        Chain.Add(newBlock);
        Mempool.RemoveTransactions(transactionCopy
            .Where(transaction => !transaction.IsCoinbase)
            .ToList());
        AdjustDifficulty(showMiningDetails);
    }

    private static void PrintExpiredTransactionsRemoved(
        IReadOnlyCollection<Transaction> expiredTransactions)
    {
        if (expiredTransactions.Count > 0)
        {
            Console.WriteLine(
                $"Expired transactions removed: {expiredTransactions.Count}");
        }
    }

    public decimal GetCurrentReward()
    {
        var minedBlocks = Math.Max(0, Chain.Count - 1);
        var halvingCount = minedBlocks / HalvingInterval;
        var reward = _miningReward;

        for (var i = 0; i < halvingCount; i++)
        {
            reward /= 2;
        }

        return reward;
    }

    public decimal GetTotalMinedCoins()
    {
        decimal totalMinedCoins = 0;

        foreach (var block in Chain)
        {
            var coinbaseTransactions = block.Transactions
                .Where(transaction => transaction.IsCoinbase)
                .ToList();
            if (coinbaseTransactions.Count == 0)
            {
                continue;
            }

            var coinbaseAmount = coinbaseTransactions
                .Sum(transaction => transaction.Amount);
            var blockFees = block.Transactions
                .Where(transaction => !transaction.IsCoinbase)
                .Sum(transaction => transaction.Fee);
            totalMinedCoins += coinbaseAmount - blockFees;
        }

        return totalMinedCoins;
    }

    public async Task AddEventBlock(string data)
    {
        if (string.IsNullOrWhiteSpace(data))
        {
            throw new ArgumentException("Event data is required.", nameof(data));
        }

        var lastBlock = Chain[Chain.Count - 1];
        var newBlock = new Block
        {
            Index = lastBlock.Index + 1,
            Data = data,
            PrevHash = lastBlock.Hash,
            MerkleRoot = _merkleService.ComputeMerkleRoot(new List<Transaction>()),
            TimeStamp = DateTime.Now,
            Author = "Danil"
        };

        newBlock.DifficultyAtMining = _difficulty;
        await _miningService.MineBlockAsync(newBlock, _difficulty);
        Chain.Add(newBlock);
        AdjustDifficulty();
    }

    public bool IsValid()
    {
        for (int i = 0; i < Chain.Count; i++)
        {
            var currentBlock = Chain[i];
            if (!HasValidMerkleRoot(currentBlock))
            {
                return false;
            }

            var expectedHash = _hashingService.ComputeBlockHash(currentBlock);

            if (currentBlock.Hash != expectedHash)
            {
                return false;
            }

            if (i == 0)
            {
                if (currentBlock.PrevHash != "0")
                {
                    return false;
                }

                continue;
            }

            var previousBlock = Chain[i - 1];
            if (currentBlock.PrevHash != previousBlock.Hash)
            {
                return false;
            }

            var target = new string(MiningService.Target,
                currentBlock.DifficultyAtMining);
            if (!currentBlock.Hash.StartsWith(target, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    public bool IsChainValid()
    {
        return IsValid();
    }

    public bool VerifyTransactionInChain(string txId)
    {
        if (string.IsNullOrWhiteSpace(txId))
        {
            return false;
        }

        foreach (var block in Chain)
        {
            var transactionIndex = block.Transactions.FindIndex(
                transaction => transaction.Id == txId);
            if (transactionIndex == -1)
            {
                continue;
            }

            var proof = _merkleService.BuildProof(
                block.Transactions,
                transactionIndex);
            return _merkleService.VerifyProof(
                block.Transactions[transactionIndex],
                proof,
                block.MerkleRoot);
        }

        return false;
    }

    public void AuditBlockchain()
    {
        var errors = new List<string>();
        var transactionIds = new Dictionary<string, int>();
        var userOperations = new Dictionary<string, int>();
        var totalTransactions = 0;
        decimal totalAmount = 0;

        for (var i = 0; i < Chain.Count; i++)
        {
            var currentBlock = Chain[i];
            var expectedHash = _hashingService.ComputeBlockHash(currentBlock);

            if (!HasValidMerkleRoot(currentBlock))
            {
                errors.Add(
                    $"Block {currentBlock.Index}: Merkle root mismatch.");
            }

            if (currentBlock.Hash != expectedHash)
            {
                errors.Add(
                    $"Block {currentBlock.Index}: Hash mismatch.");
            }

            if (i == 0)
            {
                if (currentBlock.PrevHash != "0")
                {
                    errors.Add(
                        $"Block {currentBlock.Index}: PreviousHash must be 0.");
                }
            }
            else
            {
                var previousBlock = Chain[i - 1];
                if (currentBlock.PrevHash != previousBlock.Hash)
                {
                    errors.Add(
                        $"Block {currentBlock.Index}: PreviousHash mismatch.");
                }
            }

            foreach (var transaction in currentBlock.Transactions)
            {
                totalTransactions++;
                totalAmount += transaction.Amount;

                var validationResult =
                    _transactionService.ValidateTransaction(transaction);
                if (!validationResult.IsValid)
                {
                    errors.Add(
                        $"Block {currentBlock.Index}, Transaction " +
                        $"{transaction.Id}: {validationResult.ErrorMessage}");
                }

                if (transactionIds.TryGetValue(transaction.Id,
                    out var previousBlockIndex) &&
                    previousBlockIndex != currentBlock.Index)
                {
                    errors.Add(
                        $"Block {currentBlock.Index}, Transaction " +
                        $"{transaction.Id}: duplicate Transaction Id. " +
                        $"It was already found in block {previousBlockIndex}.");
                }
                else
                {
                    transactionIds[transaction.Id] = currentBlock.Index;
                }

                AddUserOperation(userOperations, transaction.From);
                AddUserOperation(userOperations, transaction.To);
            }
        }

        var mostActiveUser = userOperations.Count == 0
            ? "No users"
            : userOperations
                .OrderByDescending(item => item.Value)
                .First()
                .Key;
        var mostActiveUserOperations = userOperations.Count == 0
            ? 0
            : userOperations[mostActiveUser];

        Console.WriteLine();
        Console.WriteLine("Blockchain Audit Report:");
        Console.WriteLine($"Blocks: {Chain.Count}");
        Console.WriteLine($"Transactions: {totalTransactions}");
        Console.WriteLine($"Total transfer amount: {totalAmount}");
        Console.WriteLine(
            $"User with most operations: {mostActiveUser} " +
            $"({mostActiveUserOperations})");

        if (errors.Count == 0)
        {
            Console.WriteLine("Blockchain result: VALID");
        }
        else
        {
            Console.WriteLine("Blockchain result: INVALID");
            Console.WriteLine("Problems found:");
            foreach (var error in errors)
            {
                Console.WriteLine($"- {error}");
            }
        }

        Console.WriteLine(new string('-', 30));
    }

    private void AddUserOperation(
        Dictionary<string, int> userOperations,
        string user)
    {
        if (userOperations.ContainsKey(user))
        {
            userOperations[user]++;
        }
        else
        {
            userOperations[user] = 1;
        }
    }

    public void SearchBlockByIndex(int Index)
    {
        var block = Chain.Find(b => b.Index == Index);
        if (block != null)
        {
            new DisplayService().DisplayBlock(block);
        }
        else
        {
            Console.WriteLine($"Block with index {Index} not found.");
        }
    }

    public void SearchEventByText(string text)
    {
        var blocks = Chain.FindAll(b =>
            b.Data.Contains(text, StringComparison.OrdinalIgnoreCase));
        if (blocks.Count > 0)
        {
            foreach (var block in blocks)
            {
                new DisplayService().DisplayBlock(block);
            }
        }
        else
        {
            Console.WriteLine($"No blocks found containing the text '{text}'.");
        }
    }

    private void AdjustDifficulty(bool showMessage = true)
    {
        var minedBlockCount = Chain.Count - 1;
        if (minedBlockCount == 0 || minedBlockCount % _adjustmentEveryNBlocks != 0)
        {
            return;
        }

        var recentBlock = Chain.Where(b => b.Index > 0).TakeLast(_adjustmentEveryNBlocks).ToList();
        var avgTime = recentBlock.Average(b => b.MiningDuration);
        if (avgTime < _targetBlockTime)
        {
            _difficulty++;
            if (showMessage)
            {
                Console.WriteLine($"Difficulty increased to {_difficulty}");
            }
        }
        else if (avgTime > _targetBlockTime)
        {
            _difficulty = Math.Max(1, _difficulty - 1); // Сложность не может быть меньше 1
            if (showMessage)
            {
                Console.WriteLine($"Difficulty decreased to {_difficulty}");
            }
        }
    }

    public void PrintDifficultyHistory()
    {
        Console.WriteLine("Difficulty History:");
        foreach (var block in Chain)
        {
            Console.WriteLine(
                $"Block Index: {block.Index}, " +
                $"Difficulty: {block.DifficultyAtMining}, " +
                $"Attempts: {block.Attempts}, " +
                $"Mining Duration: {block.MiningDuration:F3} seconds");
        }
    }

    public void FindFirstInvalidBlock()
    {
        for (int i = 0; i < Chain.Count; i++)
        {
            var currentBlock = Chain[i];

            if (!HasValidMerkleRoot(currentBlock))
            {
                Console.WriteLine(
                    $"Invalid block found at index {currentBlock.Index}: " +
                    "Merkle root mismatch.");
                return;
            }

            // Проверка хеша текущего блока
            if (currentBlock.Hash != _hashingService.ComputeBlockHash(currentBlock))
            {
                Console.WriteLine($"Invalid block found at index {currentBlock.Index}: Hash mismatch.");
                return;
            }

            if (i == 0)
            {
                if (currentBlock.PrevHash != "0")
                {
                    Console.WriteLine(
                        $"Invalid block found at index {currentBlock.Index}: " +
                        "Genesis previous hash mismatch.");
                    return;
                }

                continue;
            }

            var previousBlock = Chain[i - 1];

            // Проверка хеша предыдущего блока
            if (currentBlock.PrevHash != previousBlock.Hash)
            {
                Console.WriteLine($"Invalid block found at index {currentBlock.Index}: Previous hash mismatch.");
                return;
            }

            // Проверка Proof of Work
            var target = new string(
                MiningService.Target,
                currentBlock.DifficultyAtMining);
            if (!currentBlock.Hash.StartsWith(target, StringComparison.Ordinal))
            {
                Console.WriteLine(
                    $"Invalid block found at index {currentBlock.Index}: " +
                    "Proof of Work mismatch.");
                return;
            }
        }

        Console.WriteLine("No invalid blocks found in the chain.");
    }

    private bool HasValidMerkleRoot(Block block)
    {
        return block.MerkleRoot ==
            _merkleService.ComputeMerkleRoot(block.Transactions);
    }

    public void FindTransactionById(string id)
    {
        foreach (var block in Chain)
        {
            var transaction = block.Transactions.Find(t => t.Id == id);
            if (transaction != null)
            {
                Console.WriteLine($"Transaction found in Block Index: {block.Index}");
                Console.WriteLine(transaction);
                return;
            }
        }

        Console.WriteLine($"Transaction with Id {id} was not found.");
    }

    public void FindTransactionsByUser(
        string user,
        TransactionSearchMode searchMode)
    {
        var found = false;

        foreach (var block in Chain)
        {
            var transactions = block.Transactions.FindAll(transaction =>
                searchMode switch
                {
                    TransactionSearchMode.Sent => transaction.From == user,
                    TransactionSearchMode.Received => transaction.To == user,
                    _ => transaction.From == user || transaction.To == user
                });

            if (transactions.Count > 0)
            {
                found = true;
                Console.WriteLine($"Transactions found in Block Index: {block.Index}");
                foreach (var transaction in transactions)
                {
                    Console.WriteLine(transaction);
                    Console.WriteLine(new string('-', 30));
                }
            }
        }

        if (!found)
        {
            Console.WriteLine(
                $"No transactions found for user {user} with filter {searchMode}.");
        }
    }

    // get balance
    public decimal GetBalance(string address)
    {
        return _balanceService.GetBalance(address, Chain);
    }



    public async Task CreateDemoChainAsync()
    {
        var demoTransactions = new[]
        {
            _transactionService.CreateTransaction("Alice", "Bob", 10, 0, _walletService.CreateWallet("Alice")),
            _transactionService.CreateTransaction("Bob", "Charlie", 5, 0, _walletService.CreateWallet("Bob")),
            _transactionService.CreateTransaction("Charlie", "Alice", 2, 0, _walletService.CreateWallet("Charlie"))
        };

        for (var i = 0; i < demoTransactions.Length; i += 3)
        {
            await AddBlock(
                new List<Transaction>(demoTransactions[i..(i + 3)]),
                "Miner");
        }
    }

    public bool ValidateBlockTransaction(List<Transaction> transactions, List<Block> chain)
    {
        var transactionIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var transaction in transactions)
        {
            ArgumentNullException.ThrowIfNull(transaction);

            if (!transactionIds.Add(transaction.Id))
            {
                return false; // Duplicate transaction Id
            }

            var validationResult = _transactionService.ValidateTransaction(transaction);
            if (!validationResult.IsValid)
            {
                return false; // Invalid transaction
            }

            var balanceCheck = _transactionService.ValidateBalance(transaction, chain, transactions);
            if (!balanceCheck.IsValid)
            {
                return false; // Insufficient balance
            }
        }

        return true; // All transactions are valid
    }


}
