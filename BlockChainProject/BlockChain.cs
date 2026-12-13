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
    private readonly decimal _miningReward = 10; // Винагорода за видобутий блок
    private const int HalvingInterval = 5;
    private int _maxTransactionsPerBlock = 4;
    public readonly decimal _targetBlockTime = 2; // Цільовий час створення блока в секундах
    public readonly int _adjustmentEveryNBlocks = 3; // Кількість блоків між коригуваннями складності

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
        _difficulty = difficulty; // Встановлюємо складність майнінгу (кількість початкових нулів)
        _walletService = new WalletService();
        Mempool = new Mempool(_transactionService);
        AddGenesisBlock("Початковий блок");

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

    public async Task<Block> MineBlockAsync(
        string minerAddress,
        bool showMiningDetails = true)
    {
        if (string.IsNullOrWhiteSpace(minerAddress))
        {
            throw new ArgumentException(
                "Потрібно вказати адресу майнера.",
                nameof(minerAddress));
        }

        PrintExpiredTransactionsRemoved(Mempool.RemoveExpiredTransactions());
        var transactionsToMine = Mempool.PeekTransactions(
            MaxTransactionsPerBlock - 1);
        return await AddBlockCore(
            transactionsToMine,
            minerAddress,
            showMiningDetails);
    }

    public async Task<Block> AddBlock(List<Transaction> transactions, string minerAddress)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        if (string.IsNullOrWhiteSpace(minerAddress))
        {
            throw new ArgumentException(
                "Потрібно вказати адресу майнера.",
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

        return await AddBlockCore(transactionsToMine, minerAddress);
    }

    private async Task<Block> AddBlockCore(
        List<Transaction> transactions,
        string minerAddress,
        bool showMiningDetails = true)
    {
        if (transactions.Count + 1 > MaxTransactionsPerBlock)
        {
            throw new ArgumentException(
                $"Блок може містити не більше {MaxTransactionsPerBlock} транзакцій, включно з винагородою за блок.",
                nameof(transactions));
        }

        var transactionIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var transaction in transactions)
        {
            ArgumentNullException.ThrowIfNull(transaction);

            if (!transactionIds.Add(transaction.Id))
            {
                throw new ArgumentException(
                    $"Повторний ідентифікатор транзакції: {transaction.Id}");
            }

            var validationResult = _transactionService.ValidateTransaction(transaction);
            if (!validationResult.IsValid)
            {
                throw new ArgumentException(
                    $"Недійсна транзакція: {validationResult.ErrorMessage}");
            }
            if (transaction.IsCoinbase)
            {
                throw new ArgumentException(
                    "Транзакції винагороди за блок можна створювати лише під час майнінгу.");
            }

            var balanceCheck = _transactionService.ValidateBalance(
                transaction,
                Chain,
                transactions);
            if (!balanceCheck.IsValid)
            {
                throw new ArgumentException(
                    $"Недійсна транзакція: {balanceCheck.ErrorMessage}");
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

        newBlock.DifficultyAtMining = _difficulty; // Зберігаємо поточну складність майнінгу в блоці
        await _miningService.MineBlockAsync(
            newBlock,
            _difficulty,
            showMiningDetails);
        Chain.Add(newBlock);
        Mempool.RemoveTransactions(transactionCopy
            .Where(transaction => !transaction.IsCoinbase)
            .ToList());
        AdjustDifficulty(showMiningDetails);
        return newBlock;
    }

    private static void PrintExpiredTransactionsRemoved(
        IReadOnlyCollection<Transaction> expiredTransactions)
    {
        if (expiredTransactions.Count > 0)
        {
            Console.WriteLine(
                $"Видалено прострочених транзакцій: {expiredTransactions.Count}");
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
            throw new ArgumentException("Потрібно вказати дані події.", nameof(data));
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
        if (Chain.Count == 0)
        {
            return false;
        }

        var genesisBlock = Chain[0];
        if (genesisBlock.PrevHash != "0" ||
            !HasValidMerkleRoot(genesisBlock) ||
            genesisBlock.Hash != _hashingService.ComputeBlockHash(genesisBlock))
        {
            return false;
        }

        for (var i = 1; i < Chain.Count; i++)
        {
            if (!ValidateBlock(Chain[i], Chain.Take(i).ToList()))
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
                    $"Блок {currentBlock.Index}: корінь Меркла не збігається.");
            }

            if (currentBlock.Hash != expectedHash)
            {
                errors.Add(
                    $"Блок {currentBlock.Index}: хеш не збігається.");
            }

            if (i == 0)
            {
                if (currentBlock.PrevHash != "0")
                {
                    errors.Add(
                        $"Блок {currentBlock.Index}: хеш попереднього блока має дорівнювати 0.");
                }
            }
            else
            {
                var previousBlock = Chain[i - 1];
                if (currentBlock.PrevHash != previousBlock.Hash)
                {
                    errors.Add(
                        $"Блок {currentBlock.Index}: хеш попереднього блока не збігається.");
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
                        $"Блок {currentBlock.Index}, транзакція " +
                        $"{transaction.Id}: {validationResult.ErrorMessage}");
                }

                if (transactionIds.TryGetValue(transaction.Id,
                    out var previousBlockIndex) &&
                    previousBlockIndex != currentBlock.Index)
                {
                    errors.Add(
                        $"Блок {currentBlock.Index}, транзакція " +
                        $"{transaction.Id}: повторний ідентифікатор транзакції. " +
                        $"Її вже знайдено в блоці {previousBlockIndex}.");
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
            ? "Немає користувачів"
            : userOperations
                .OrderByDescending(item => item.Value)
                .First()
                .Key;
        var mostActiveUserOperations = userOperations.Count == 0
            ? 0
            : userOperations[mostActiveUser];

        Console.WriteLine();
        Console.WriteLine("Звіт аудиту блокчейну:");
        Console.WriteLine($"Кількість блоків: {Chain.Count}");
        Console.WriteLine($"Кількість транзакцій: {totalTransactions}");
        Console.WriteLine($"Загальна сума переказів: {totalAmount}");
        Console.WriteLine(
            $"Найактивніший користувач: {mostActiveUser} " +
            $"({mostActiveUserOperations})");

        if (errors.Count == 0)
        {
            Console.WriteLine("Стан блокчейну: ДІЙСНИЙ");
        }
        else
        {
            Console.WriteLine("Стан блокчейну: НЕДІЙСНИЙ");
            Console.WriteLine("Знайдені проблеми:");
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
            Console.WriteLine($"Блок з індексом {Index} не знайдено.");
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
            Console.WriteLine($"Не знайдено блоків із текстом '{text}'.");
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
                Console.WriteLine($"Складність збільшено до {_difficulty}");
            }
        }
        else if (avgTime > _targetBlockTime)
        {
            _difficulty = Math.Max(1, _difficulty - 1); // Складність не може бути меншою за 1
            if (showMessage)
            {
                Console.WriteLine($"Складність зменшено до {_difficulty}");
            }
        }
    }

    public void PrintDifficultyHistory()
    {
        Console.WriteLine("Історія складності:");
        foreach (var block in Chain)
        {
            Console.WriteLine(
                $"Індекс блока: {block.Index}, " +
                $"Складність: {block.DifficultyAtMining}, " +
                $"Кількість спроб: {block.Attempts}, " +
                $"Тривалість майнінгу: {block.MiningDuration:F3} с");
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
                    $"Недійсний блок з індексом {currentBlock.Index}: " +
                    "корінь Меркла не збігається.");
                return;
            }

            // Перевіряємо хеш поточного блока
            if (currentBlock.Hash != _hashingService.ComputeBlockHash(currentBlock))
            {
                Console.WriteLine($"Недійсний блок з індексом {currentBlock.Index}: хеш не збігається.");
                return;
            }

            if (i == 0)
            {
                if (currentBlock.PrevHash != "0")
                {
                    Console.WriteLine(
                        $"Недійсний блок з індексом {currentBlock.Index}: " +
                        "хеш попереднього початкового блока не збігається.");
                    return;
                }

                continue;
            }

            var previousBlock = Chain[i - 1];

            // Перевіряємо хеш попереднього блока
            if (currentBlock.PrevHash != previousBlock.Hash)
            {
                Console.WriteLine($"Недійсний блок з індексом {currentBlock.Index}: хеш попереднього блока не збігається.");
                return;
            }

            // Перевіряємо доказ виконання роботи (PoW)
            var target = new string(
                MiningService.Target,
                currentBlock.DifficultyAtMining);
            if (!currentBlock.Hash.StartsWith(target, StringComparison.Ordinal))
            {
                Console.WriteLine(
                    $"Недійсний блок з індексом {currentBlock.Index}: " +
                    "доказ виконання роботи не збігається.");
                return;
            }
        }

        Console.WriteLine("У ланцюжку не знайдено недійсних блоків.");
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
                Console.WriteLine($"Транзакцію знайдено в блоці з індексом {block.Index}");
                Console.WriteLine(transaction);
                return;
            }
        }

        Console.WriteLine($"Транзакцію з ідентифікатором {id} не знайдено.");
    }

    public void FindTransactionsByUser(
        string user,
        TransactionSearchMode searchMode)
    {
        var found = false;
        var searchModeName = searchMode switch
        {
            TransactionSearchMode.Sent => "Надіслані",
            TransactionSearchMode.Received => "Отримані",
            _ => "Усі"
        };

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
                Console.WriteLine($"Транзакції знайдено в блоці з індексом {block.Index}");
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
                $"Для користувача {user} не знайдено транзакцій за фільтром «{searchModeName}».");
        }
    }

    // Отримуємо баланс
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
                "Майнер");
        }
    }

    public bool ValidateBlockTransaction(List<Transaction> transactions, List<Block> chain)
    {
        if (transactions.Count == 0 ||
            transactions.Count > MaxTransactionsPerBlock ||
            chain.Count == 0 ||
            transactions.Any(transaction => transaction == null))
        {
            return false;
        }

        var transactionIds = new HashSet<string>(StringComparer.Ordinal);
        var coinbaseTransactions = transactions
            .Where(transaction => transaction != null && transaction.IsCoinbase)
            .ToList();
        if (coinbaseTransactions.Count != 1 || !transactions[0].IsCoinbase)
        {
            return false;
        }

        var expectedReward = _miningReward;
        var minedBlockCount = Math.Max(0, chain.Count - 1);
        for (var i = 0; i < minedBlockCount / HalvingInterval; i++)
        {
            expectedReward /= 2;
        }

        var totalFees = transactions
            .Where(transaction => !transaction.IsCoinbase)
            .Sum(transaction => transaction.Fee);
        if (coinbaseTransactions[0].Amount != expectedReward + totalFees)
        {
            return false;
        }

        foreach (var transaction in transactions)
        {
            if (transaction == null)
            {
                return false;
            }

            if (!transactionIds.Add(transaction.Id))
            {
                return false; // Повторний ID транзакції
            }

            var validationResult = _transactionService.ValidateTransaction(transaction);
            if (!validationResult.IsValid)
            {
                return false; // Недійсна транзакція
            }

            var balanceCheck = _transactionService.ValidateBalance(transaction, chain, transactions);
            if (!balanceCheck.IsValid)
            {
                return false; // Недостатньо коштів
            }
        }

        return true; // Усі транзакції дійсні
    }

    private bool ValidateBlock(Block block, List<Block> chain)
    {
        if (block == null ||
            block.Transactions == null ||
            block.Transactions.Count == 0 ||
            chain.Count == 0 ||
            block.Index != chain[^1].Index + 1 ||
            block.DifficultyAtMining <= 0 ||
            block.DifficultyAtMining > 64)
        {
            return false; // Блок або транзакції відсутні
        }
        if (!ValidateBlockTransaction(block.Transactions, chain))
        {
            return false; // Недійсні транзакції
        }
        if (block.PrevHash != chain[^1].Hash)
        {
            return false; // Хеш попереднього блока не збігається
        }
        if (block.Hash != _hashingService.ComputeBlockHash(block) ||
            !block.Hash.StartsWith(
                new string(MiningService.Target, block.DifficultyAtMining),
                StringComparison.Ordinal) ||
            block.MerkleRoot != _merkleService.ComputeMerkleRoot(block.Transactions))
        {
            return false; // Хеш, складність або корінь Меркла не збігаються
        }

        return true; // Блок дійсний
    }

    public bool TryAddBlock(Block block)
    {
        lock (this)
        {
            if (block == null ||
                block.DifficultyAtMining != _difficulty ||
                !ValidateBlock(block, Chain))
            {
                return false;
            }

            Chain.Add(block);
            Mempool.RemoveTransactions(
                block.Transactions
                    .Where(transaction => !transaction.IsCoinbase)
                    .ToList());
            RevalidateMempool();
            AdjustDifficulty(showMessage: false);
            return true;
        }
    }

    private void RevalidateMempool()
    {
        var pendingTransactions = Mempool.Pending.ToList();
        var rejectedTransactions = new List<Transaction>();

        foreach (var transaction in pendingTransactions)
        {
            var otherPendingTransactions = pendingTransactions
                .Where(pendingTransaction =>
                    pendingTransaction.Id != transaction.Id)
                .ToList();
            var validationResult = _transactionService.ValidateTransactionBalance(
                transaction,
                Chain,
                otherPendingTransactions);
            if (!validationResult.IsValid)
            {
                rejectedTransactions.Add(transaction);
            }
        }
        Mempool.RemoveTransactions(rejectedTransactions);
    }


    public int Difficulty => _difficulty;

    public bool ValidateChain(List<Block> candidateChain)
    {
        if (candidateChain == null || candidateChain.Count == 0)
        {
            return false;
        }

        var genesisBlock = candidateChain[0];
        if (genesisBlock.Index != 0 ||
            genesisBlock.PrevHash != "0" ||
            !HasValidMerkleRoot(genesisBlock) ||
            genesisBlock.Hash != _hashingService.ComputeBlockHash(genesisBlock))
        {
            return false;
        }

        for (var i = 1; i < candidateChain.Count; i++)
        {
            if (!ValidateBlock(candidateChain[i], candidateChain.Take(i).ToList()))
            {
                return false;
            }
        }

        return true;
    }

    public bool TryLoadChain(List<Block> candidateChain, int difficulty)
    {
        lock (this)
        {
            if (!ValidateChain(candidateChain))
            {
                return false;
            }

            Chain = candidateChain;
            _difficulty = Math.Max(1, difficulty);
            RevalidateMempool();
            return true;
        }
    }

    public bool TryReplaceChain(List<Block> candidateChain)
    {
        lock (this)
        {
            if (candidateChain == null ||
                candidateChain.Count <= Chain.Count ||
                !ValidateChain(candidateChain))
            {
                return false;
            }

            Chain = candidateChain;
            _difficulty = Math.Max(1, candidateChain[^1].DifficultyAtMining);

            var confirmedIds = Chain
                .SelectMany(b => b.Transactions)
                .Where(t => !t.IsCoinbase)
                .Select(t => t.Id)
                .ToHashSet(StringComparer.Ordinal);

            var toRemove = Mempool.Pending
                .Where(t => confirmedIds.Contains(t.Id))
                .ToList();
            Mempool.RemoveTransactions(toRemove);

            RevalidateMempool();
            return true;
        }
    }

    public int LoadMempoolTransactions(List<Transaction> transactions)
    {
        if (transactions == null || transactions.Count == 0)
        {
            return 0;
        }

        lock (this)
        {
            var confirmedIds = Chain
                .SelectMany(b => b.Transactions)
                .Select(t => t.Id)
                .ToHashSet(StringComparer.Ordinal);

            var added = 0;
            foreach (var tx in transactions)
            {
                if (tx == null || tx.IsCoinbase || confirmedIds.Contains(tx.Id))
                {
                    continue;
                }

                var balanceCheck = _transactionService.ValidateTransactionBalance(
                    tx,
                    Chain,
                    Mempool.Pending.ToList());
                if (!balanceCheck.IsValid)
                {
                    continue;
                }

                var addResult = Mempool.AddTransaction(tx);
                if (addResult.isValid)
                {
                    added++;
                }
            }

            return added;
        }
    }

    public TransactionLookupResult SearchTransactionExplorer(string txId)
    {
        if (string.IsNullOrWhiteSpace(txId))
        {
            return new TransactionLookupResult("NotFound", null, null, null, 0);
        }

        lock (this)
        {
            foreach (var block in Chain)
            {
                var tx = block.Transactions.FirstOrDefault(t => t.Id == txId);
                if (tx != null)
                {
                    var confirmations = Chain.Count - block.Index;
                    return new TransactionLookupResult(
                        "Confirmed",
                        tx,
                        block.Index,
                        block.Hash,
                        confirmations);
                }
            }

            var pendingTx = Mempool.Pending.FirstOrDefault(t => t.Id == txId);
            if (pendingTx != null)
            {
                return new TransactionLookupResult(
                    "Pending",
                    pendingTx,
                    null,
                    null,
                    0);
            }

            return new TransactionLookupResult("NotFound", null, null, null, 0);
        }
    }

    public MerkleProofResponse BuildMerkleProofResponse(string txId)
    {
        if (string.IsNullOrWhiteSpace(txId))
        {
            return new MerkleProofResponse { Status = "NotFound" };
        }

        lock (this)
        {
            foreach (var block in Chain)
            {
                var txIndex = block.Transactions.FindIndex(t => t.Id == txId);
                if (txIndex != -1)
                {
                    var proof = _merkleService
                        .BuildProof(block.Transactions, txIndex)
                        .ToList();

                    return new MerkleProofResponse
                    {
                        Status = "Confirmed",
                        BlockIndex = block.Index,
                        BlockHash = block.Hash,
                        Transaction = block.Transactions[txIndex],
                        Proof = proof
                    };
                }
            }

            if (Mempool.Pending.Any(t => t.Id == txId))
            {
                return new MerkleProofResponse { Status = "Pending" };
            }

            return new MerkleProofResponse { Status = "NotFound" };
        }
    }

    public (bool IsValid, string Message) VerifyExternalMerkleProof(
        MerkleProofResponse response)
    {
        if (response == null)
        {
            return (false, "Отримано порожню відповідь від вузла.");
        }

        if (response.Status == "NotFound")
        {
            return (false, "Транзакцію не знайдено на віддаленому вузлі.");
        }

        if (response.Status == "Pending")
        {
            return (false, "Транзакція ще перебуває у Mempool (не підтверджена в блоці).");
        }

        if (response.Transaction == null ||
            response.BlockIndex == null ||
            response.Proof == null)
        {
            return (false, "Неповні дані Merkle Proof.");
        }

        lock (this)
        {
            var localBlock = Chain.FirstOrDefault(b => b.Index == response.BlockIndex.Value);
            if (localBlock == null)
            {
                return (false, $"Блок #{response.BlockIndex.Value} відсутній у локальному блокчейні. Спочатку синхронізуйте ланцюжок.");
            }

            if (!string.IsNullOrEmpty(response.BlockHash) &&
                localBlock.Hash != response.BlockHash)
            {
                return (false, $"Хеш локального блоку #{localBlock.Index} не збігається з блоком віддаленого вузла.");
            }

            var verified = _merkleService.VerifyProof(
                response.Transaction,
                response.Proof,
                localBlock.MerkleRoot);

            return verified
                ? (true, $"Merkle Proof ВАЛІДНИЙ! Транзакція {response.Transaction.Id} підтверджена в локальному блоці #{localBlock.Index}.")
                : (false, "Merkle Proof НЕВАЛІДНИЙ: обчислений корінь не збігається з MerkleRoot локального блоку.");
        }

    }


}

public sealed record TransactionLookupResult(
        string Status,
        Transaction? Transaction,
        int? BlockIndex,
        string? BlockHash,
        int Confirmations);

public sealed class MerkleProofResponse
{
    public string Status { get; set; } = "NotFound";
    public int? BlockIndex { get; set; }
    public string? BlockHash { get; set; }
    public Transaction? Transaction { get; set; }
    public List<MerkleProofNode> Proof { get; set; } = new();
}
