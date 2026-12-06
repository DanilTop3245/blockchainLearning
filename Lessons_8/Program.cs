using BlockChainITStep;

// var blockChainService = new BlockChain();
// var displayService = new DisplayService();

// blockChainService.AddBlock("Alex send Bob 100");
// blockChainService.AddBlock("Bob send Dave 20");
// blockChainService.AddBlock("Dave send Ann 30");
// blockChainService.AddBlock("Ann send Vlad 50");
// blockChainService.AddBlock("Vlad send Danil 50");
// blockChainService.AddBlock("Danil send Andrey 250");

// displayService.DisplayChain(blockChainService);

// var isValid = blockChainService.IsChainValid();
// if (isValid)
// {
//     Console.WriteLine("Blockchain is valid.");
// }
// else
// {
//     Console.WriteLine("Blockchain is not valid.");
// }

// Console.ReadLine();

// blockChainService.Chain[2].Data = "Bob send Charlie 1000";
// displayService.DisplayChain(blockChainService);

// isValid = blockChainService.IsChainValid();
// if (isValid)
// {
//     Console.WriteLine("Blockchain is valid.");
// }
// else
// {
//     Console.WriteLine("Blockchain is not valid.");
// }

// const int difficulty = 4;
// var blockChainService = new BlockChain(difficulty);
// var displayService = new DisplayService();
// var stopwatch = new System.Diagnostics.Stopwatch();
// var hashingService = new HashingService();
// var miningService = new MiningService(hashingService);

// var block1 = new Block
// {
//     Index = 1,
//     Data = "Test",
//     PrevHash = "0",
//     TimeStamp = DateTime.Now,
//     Author = "Danil"
// };

// var block2 = new Block
// {
//     Index = block1.Index,
//     Data = block1.Data,
//     PrevHash = block1.PrevHash,
//     TimeStamp = block1.TimeStamp,
//     Author = block1.Author
// };

// // Сравнение производительности майнинга
// // Обычный майнинг
// stopwatch.Restart();

// miningService.MineBlock(block1, difficulty);

// stopwatch.Stop();
// Console.WriteLine($"Обычный майнинг: {stopwatch.ElapsedMilliseconds} мс");

// // Асинхронный майнинг
// stopwatch.Restart();

// await miningService.MineBlockAsync(block2, difficulty);

// stopwatch.Stop();
// Console.WriteLine($"Многопоточный майнинг: {stopwatch.ElapsedMilliseconds} мс");



const int difficulty = 1;
var displayService = new DisplayService();
var blockChainService = new BlockChain(difficulty);
var transactionService = new TransactionService();
var walletService = new WalletService();
var balanceService = new BalanceService();

var bobWallet = walletService.CreateWallet("Bob");
var aliceWallet = walletService.CreateWallet("Alice");
walletService.AddWallet(bobWallet);
walletService.AddWallet(aliceWallet);

Wallet? SelectMinerWallet()
{
    Console.WriteLine("Select miner wallet:");
    walletService.DisplayWallets();
    Console.Write("Miner number: ");

    if (!int.TryParse(Console.ReadLine(), out var minerNumber))
    {
        Console.WriteLine("Miner number must be a number.");
        return null;
    }

    var minerWallet = walletService.GetWallet(minerNumber - 1);
    if (minerWallet == null)
    {
        Console.WriteLine("Selected miner wallet does not exist.");
    }

    return minerWallet;
}

void PrintSeparator(string title)
{
    Console.WriteLine();
    Console.WriteLine(new string('=', 50));
    Console.WriteLine(title);
    Console.WriteLine(new string('=', 50));
}

while (true)
{
    PrintSeparator("MENU");
    Console.WriteLine("Select an option:");
    Console.WriteLine("1. Mine Block");
    Console.WriteLine("2. Add Transaction");
    Console.WriteLine("3. Display Chain");
    Console.WriteLine("4. Validate Chain");
    Console.WriteLine("5. Add 20 Blocks");
    Console.WriteLine("6. Exit");
    Console.WriteLine("7. Print Difficulty History");
    Console.WriteLine("8. Find First Invalid Block");
    Console.WriteLine("9. Find Transaction by Id");
    Console.WriteLine("10. Find Transactions by User");
    Console.WriteLine("11. Create Demo Chain (4 Blocks, 12 Transactions)");
    Console.WriteLine("12. Run Blockchain Events Demo");
    Console.WriteLine("13. Search Block by Index");
    Console.WriteLine("14. Search Events by Text");
    Console.WriteLine("15. Change Second Block Data");
    Console.WriteLine("16. Run Blockchain Audit Demo");
    Console.WriteLine("17. Create wallet");
    Console.WriteLine("18. Display Wallets");
    Console.WriteLine("19. Forged Signature Demo");
    Console.WriteLine("20. Check Balance");
    Console.WriteLine("21. Print Transaction History");
    Console.WriteLine("22. Create 20 Demo Transactions (Alice -> Bob, 10 coins)");
    Console.WriteLine("23. Display Mempool");
    Console.WriteLine("24. Mining Statistics");
    Console.WriteLine("25. Economy Audit");
    Console.WriteLine("26. Перевірка подвійного списання коштів");
    Console.WriteLine("27. Merkle tree and transaction proofs (4/2/1)");

    var option = Console.ReadLine();
    PrintSeparator($"RESULT / OPTION {option}");
    switch (option)
    {
        case "1":
            var minerWallet = SelectMinerWallet();
            if (minerWallet == null)
            {
                break;
            }

            await blockChainService.MineBlockAsync(minerWallet.Address);
            break;
        case "2":
            if (walletService.Wallets.Count < 2)
            {
                Console.WriteLine("Create at least two wallets first.");
                break;
            }

            Console.WriteLine("Available wallets:");
            walletService.DisplayWallets();

            Console.Write("Sender number: ");
            if (!int.TryParse(Console.ReadLine(), out var senderNumber))
            {
                Console.WriteLine("Sender number must be a number.");
                break;
            }

            Console.Write("Recipient number: ");
            if (!int.TryParse(Console.ReadLine(), out var receiverNumber))
            {
                Console.WriteLine("Recipient number must be a number.");
                break;
            }

            var senderWallet = walletService.GetWallet(senderNumber - 1);
            var receiverWallet = walletService.GetWallet(receiverNumber - 1);

            if (senderWallet == null || receiverWallet == null)
            {
                Console.WriteLine("Selected wallet does not exist.");
                break;
            }

            if (senderWallet.Address == receiverWallet.Address)
            {
                Console.WriteLine("Sender and recipient must be different.");
                break;
            }

            Console.Write("Amount: ");
            if (!decimal.TryParse(Console.ReadLine(), out var amount))
            {
                Console.WriteLine("Amount must be a number.");
                break;
            }

            if (amount <= 0)
            {
                Console.WriteLine("Amount must be greater than zero.");
                break;
            }

            Console.Write("Fee: ");
            if (!decimal.TryParse(Console.ReadLine(), out var fee))
            {
                Console.WriteLine("Fee must be a number.");
                break;
            }

            if (fee < 0)
            {
                Console.WriteLine("Fee cannot be negative.");
                break;
            }

            PrintExpiredTransactionsRemoved(
                blockChainService.Mempool.RemoveExpiredTransactions());

            try
            {
                var transaction = transactionService.CreateTransaction(
                    senderWallet.Address,
                    receiverWallet.Address,
                    amount,
                    fee,
                    senderWallet);
                var balanceCheck = transactionService.ValidateBalance(
                    transaction,
                    blockChainService.Chain,
                    blockChainService.Mempool.Pending.ToList());

                if (!balanceCheck.IsValid)
                {
                    Console.WriteLine(balanceCheck.ErrorMessage);
                    break;
                }

                var mempoolResult =
                    blockChainService.Mempool.AddTransaction(transaction);
                if (!mempoolResult.isValid)
                {
                    Console.WriteLine(mempoolResult.errorMessage);
                    break;
                }

                Console.WriteLine("Transaction added.");
            }
            catch (ArgumentException exception)
            {
                Console.WriteLine(exception.Message);
            }
            break;
        case "3":
            displayService.DisplayChain(blockChainService);
            displayService.DisplayMempool(blockChainService.Mempool);
            break;
        case "4":
            var isValid = blockChainService.IsChainValid();
            Console.WriteLine($"Is blockchain valid? {isValid}");
            break;
        case "5":
            var batchMinerWallet = SelectMinerWallet();
            if (batchMinerWallet == null)
            {
                break;
            }

            for (var i = 0; i < 20; i++)
            {
                var transactionsToMine =
                    blockChainService.Mempool.PeekTransactions(
                        blockChainService.MaxTransactionsPerBlock - 1);

                if (transactionsToMine.Count == 0)
                {
                    break;
                }

                await blockChainService.AddBlock(
                    transactionsToMine,
                    batchMinerWallet.Address);
            }
            break;
        case "6":
            return;
        case "7":
            blockChainService.PrintDifficultyHistory();
            break;
        case "8":
            blockChainService.FindFirstInvalidBlock();
            break;
        case "9":
            Console.Write("Transaction Id: ");
            var transactionId = Console.ReadLine() ?? string.Empty;
            blockChainService.FindTransactionById(transactionId);
            break;
        case "10":
            Console.Write("User: ");
            var user = Console.ReadLine() ?? string.Empty;
            Console.WriteLine("1. All");
            Console.WriteLine("2. Sent");
            Console.WriteLine("3. Received");
            var filter = Console.ReadLine();
            var searchMode = filter switch
            {
                "2" => TransactionSearchMode.Sent,
                "3" => TransactionSearchMode.Received,
                _ => TransactionSearchMode.All
            };
            blockChainService.FindTransactionsByUser(user, searchMode);
            break;
        case "11":
            await blockChainService.CreateDemoChainAsync();
            Console.WriteLine("Demo chain created.");
            break;
        case "12":
            var events = new[]
            {
                "User Danil registered",
                "User Danil purchased a laptop",
                "Danil transferred 100 coins to Alice",
                "Alice received the transfer",
                "Order was delivered"
            };

            foreach (var eventData in events)
            {
                await blockChainService.AddEventBlock(eventData);
            }

            Console.WriteLine("Five event blocks created.");
            displayService.DisplayChain(blockChainService);
            Console.WriteLine($"Blockchain is valid? {blockChainService.IsValid()}");

            Console.WriteLine("Search result for 'transfer':");
            blockChainService.SearchEventByText("transfer");

            blockChainService.Chain[2].Data = "Danil transferred 1000 coins to Alice";
            Console.WriteLine("Second event block data was changed.");
            Console.WriteLine($"Blockchain is valid? {blockChainService.IsValid()}");
            blockChainService.FindFirstInvalidBlock();
            break;
        case "13":
            Console.Write("Block Index: ");
            if (int.TryParse(Console.ReadLine(), out var blockIndex))
            {
                blockChainService.SearchBlockByIndex(blockIndex);
            }
            else
            {
                Console.WriteLine("Index must be a number.");
            }
            break;
        case "14":
            Console.Write("Event text: ");
            blockChainService.SearchEventByText(Console.ReadLine() ?? string.Empty);
            break;
        case "15":
            if (blockChainService.Chain.Count > 2)
            {
                blockChainService.Chain[2].Data = "Changed event data";
                Console.WriteLine("Second block data changed.");
                Console.WriteLine($"Blockchain is valid? {blockChainService.IsValid()}");
                blockChainService.FindFirstInvalidBlock();
            }
            else
            {
                Console.WriteLine("Create event blocks first.");
            }
            break;
        case "16":
            await blockChainService.CreateDemoChainAsync();
            Console.WriteLine("Demo transaction chain created.");
            blockChainService.AuditBlockchain();

            if (blockChainService.Chain[1].Transactions.Count > 0)
            {
                blockChainService.Chain[1].Transactions[0].Amount += 100;
                Console.WriteLine(
                    "Transaction amount in block 1 was changed.");
            }

            blockChainService.AuditBlockchain();
            break;
        case "17":
            Console.Write("Wallet Name: ");
            var walletName = Console.ReadLine() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(walletName))
            {
                Console.WriteLine("Wallet name cannot be empty.");
                break;
            }

            var newWallet = walletService.CreateWallet(walletName);
            walletService.AddWallet(newWallet);
            Console.WriteLine($"Wallet created. Name: {newWallet.Name}, Address: {newWallet.Address}");
            break;
        case "18":
            walletService.DisplayWallets();
            break;
        case "19":
            var validTransaction = transactionService.CreateTransaction(
                aliceWallet.Address,
                bobWallet.Address,
                50,
                0,
                aliceWallet);
            var validTransactionResult =
                transactionService.ValidateTransaction(validTransaction);

            Console.WriteLine("Valid transaction: Alice -> Bob, signed by Alice.");
            Console.WriteLine(
                $"Accepted? {validTransactionResult.IsValid}");

            var forgedTransaction = new Transaction(
                aliceWallet.Address,
                bobWallet.Address,
                50,
                bobWallet.PublicKey,
                0);

            forgedTransaction.Signature =
                bobWallet.Sign(forgedTransaction.GetDataToSign());

            Console.WriteLine(
                "Invalid transaction: Alice -> Bob, signed by Bob.");
            var forgedValidation =
                transactionService.ValidateTransaction(forgedTransaction);

            Console.WriteLine($"Accepted? {forgedValidation.IsValid}");
            Console.WriteLine($"Reason: {forgedValidation.ErrorMessage}");

            try
            {
                await blockChainService.AddBlock(
                    new List<Transaction> { forgedTransaction },
                    aliceWallet.Address);
                Console.WriteLine(
                    "The forged transaction was added. This should not happen.");
            }
            catch (ArgumentException exception)
            {
                Console.WriteLine(
                    $"Blockchain rejected forged transaction: {exception.Message}");
            }

            blockChainService.AuditBlockchain();
            break;
        case "20":
            foreach (var wallet in walletService.Wallets)
            {
                Console.WriteLine(
                    $"{wallet.Name}: {blockChainService.GetBalance(wallet.Address)}");
            }
            break;
        case "21":
            if (walletService.Wallets.Count == 0)
            {
                Console.WriteLine("No wallets found.");
                break;
            }

            walletService.DisplayWallets();
            Console.Write("Wallet number: ");

            if (!int.TryParse(Console.ReadLine(), out var walletNumber))
            {
                Console.WriteLine("Wallet number must be a number.");
                break;
            }

            var selectedWallet = walletService.GetWallet(walletNumber - 1);
            if (selectedWallet == null)
            {
                Console.WriteLine("Selected wallet does not exist.");
                break;
            }

            displayService.PrintTransactionHistory(
                blockChainService,
                selectedWallet);
            break;
        case "22":
            PrintExpiredTransactionsRemoved(
                blockChainService.Mempool.RemoveExpiredTransactions());

            var demoAliceWallet = walletService.Wallets.FirstOrDefault(
                wallet => wallet.Name == "Alice");
            var demoBobWallet = walletService.Wallets.FirstOrDefault(
                wallet => wallet.Name == "Bob");

            if (demoAliceWallet == null)
            {
                demoAliceWallet = walletService.CreateWallet("Alice");
                walletService.AddWallet(demoAliceWallet);
            }

            if (demoBobWallet == null)
            {
                demoBobWallet = walletService.CreateWallet("Bob");
                walletService.AddWallet(demoBobWallet);
            }

            var createdDemoTransactions = 0;

            for (var i = 0; i < 20; i++)
            {
                var demoTransaction = transactionService.CreateTransaction(
                    demoAliceWallet.Address,
                    demoBobWallet.Address,
                    10,
                    0,
                    demoAliceWallet);

                var result =
                    blockChainService.Mempool.AddTransaction(demoTransaction);

                if (result.isValid)
                {
                    createdDemoTransactions++;
                }
                else
                {
                    Console.WriteLine(
                        $"Transaction {i + 1} was rejected: {result.errorMessage}");
                }
            }

            Console.WriteLine(
                $"Created {createdDemoTransactions} demo transactions " +
                $"from Alice to Bob (10 coins each).");
            displayService.DisplayMempool(blockChainService.Mempool);
            break;
        case "23":
            displayService.DisplayMempool(blockChainService.Mempool);
            break;
        case "24":
            Console.WriteLine(
                $"Total coins created: {blockChainService.GetTotalMinedCoins()}");
            break;
        case "25":
            decimal totalWalletBalances = 0m;

            if (walletService.Wallets.Count == 0)
            {
                Console.WriteLine("No wallets found.");
            }

            foreach (var wallet in walletService.Wallets)
            {
                var walletBalance = blockChainService.GetBalance(wallet.Address);
                totalWalletBalances += walletBalance;
                Console.WriteLine($"{wallet.Name} ({wallet.Address}): {walletBalance}");
            }

            var totalFees = blockChainService.Chain
                .SelectMany(block => block.Transactions)
                .Where(transaction => !transaction.IsCoinbase)
                .Sum(transaction => transaction.Fee);
            var totalMinedCoins = blockChainService.GetTotalMinedCoins();

            Console.WriteLine($"Sum of all wallet balances: {totalWalletBalances}");
            Console.WriteLine($"Total fees paid: {totalFees}");
            Console.WriteLine($"Coins created by mining (excluding fees): {totalMinedCoins}");
            break;
        case "26":
            PrintSeparator("СЦЕНАРІЙ 1: витрата всього балансу кількома транзакціями");
            var exactBalanceState =
                await CreateFundedDoubleSpendStateAsync(difficulty);
            var firstExactTransaction = AddDoubleSpendTestTransaction(
                transactionService,
                exactBalanceState.Chain,
                exactBalanceState.Alice,
                exactBalanceState.Bob,
                20,
                1);
            var secondExactTransaction = AddDoubleSpendTestTransaction(
                transactionService,
                exactBalanceState.Chain,
                exactBalanceState.Alice,
                exactBalanceState.Bob,
                15,
                2);
            var thirdExactTransaction = AddDoubleSpendTestTransaction(
                transactionService,
                exactBalanceState.Chain,
                exactBalanceState.Alice,
                exactBalanceState.Bob,
                10,
                2);

            PrintDoubleSpendTransaction("Tx1", 20, 1, firstExactTransaction);
            PrintDoubleSpendTransaction("Tx2", 15, 2, secondExactTransaction);
            PrintDoubleSpendTransaction("Tx3", 10, 2, thirdExactTransaction);
            Console.WriteLine(
                $"Майнінг виконує {exactBalanceState.Miner.Name}...");
            await exactBalanceState.Chain.MineBlockAsync(
                exactBalanceState.Miner.Address,
                showMiningDetails: false);
            var exactBalanceBlock =
                exactBalanceState.Chain.Chain.Last();
            var exactBalanceConfirmed = exactBalanceBlock.Transactions
                .Count(transaction => !transaction.IsCoinbase);
            var exactBalanceAlice =
                exactBalanceState.Chain.GetBalance(exactBalanceState.Alice.Address);
            var exactBalanceBob =
                exactBalanceState.Chain.GetBalance(exactBalanceState.Bob.Address);
            var exactBalanceMiner =
                exactBalanceState.Chain.GetBalance(exactBalanceState.Miner.Address);
            Console.WriteLine(
                $"Підтверджено транзакцій у блоці #{exactBalanceBlock.Index}: " +
                $"{exactBalanceConfirmed}/3");
            Console.WriteLine(
                $"Баланс Alice: {exactBalanceAlice} (очікується 0)");
            Console.WriteLine(
                $"Баланс Bob: {exactBalanceBob} | Баланс майнера Danil: {exactBalanceMiner}");
            var exactBalancePassed =
                firstExactTransaction.isValid &&
                secondExactTransaction.isValid &&
                thirdExactTransaction.isValid &&
                exactBalanceConfirmed == 3 &&
                exactBalanceAlice == 0;
            Console.WriteLine(
                exactBalancePassed
                    ? "РЕЗУЛЬТАТ: УСПІХ — усі транзакції підтверджені."
                    : "РЕЗУЛЬТАТ: ПОМИЛКА — очікуваний результат не отримано.");

            PrintSeparator("СЦЕНАРІЙ 2: подвійне списання понад баланс");
            var excessBalanceState =
                await CreateFundedDoubleSpendStateAsync(difficulty);
            var firstExcessTransaction = AddDoubleSpendTestTransaction(
                transactionService,
                excessBalanceState.Chain,
                excessBalanceState.Alice,
                excessBalanceState.Bob,
                30,
                2);
            var secondExcessTransaction = AddDoubleSpendTestTransaction(
                transactionService,
                excessBalanceState.Chain,
                excessBalanceState.Alice,
                excessBalanceState.Bob,
                28,
                1);

            PrintDoubleSpendTransaction("Tx1", 30, 2, firstExcessTransaction);
            PrintDoubleSpendTransaction("Tx2", 28, 1, secondExcessTransaction);

            Console.WriteLine(
                $"Майнінг виконує {excessBalanceState.Miner.Name}...");
            await excessBalanceState.Chain.MineBlockAsync(
                excessBalanceState.Miner.Address,
                showMiningDetails: false);
            var excessBalanceBlock = excessBalanceState.Chain.Chain.Last();
            var excessBalanceConfirmed = excessBalanceBlock.Transactions
                .Count(transaction => !transaction.IsCoinbase);
            var excessBalanceAlice =
                excessBalanceState.Chain.GetBalance(excessBalanceState.Alice.Address);
            var excessBalanceBob =
                excessBalanceState.Chain.GetBalance(excessBalanceState.Bob.Address);
            var excessBalanceMiner =
                excessBalanceState.Chain.GetBalance(excessBalanceState.Miner.Address);
            Console.WriteLine(
                $"Підтверджено транзакцій у блоці #{excessBalanceBlock.Index}: " +
                $"{excessBalanceConfirmed}/1");
            Console.WriteLine(
                $"Баланс Alice: {excessBalanceAlice} (очікується 18)");
            Console.WriteLine(
                $"Баланс Bob: {excessBalanceBob} | Баланс майнера Danil: {excessBalanceMiner}");
            var excessBalancePassed =
                firstExcessTransaction.isValid &&
                !secondExcessTransaction.isValid &&
                secondExcessTransaction.errorMessage ==
                    "Insufficient balance for the transaction." &&
                excessBalanceConfirmed == 1 &&
                excessBalanceAlice == 18;
            Console.WriteLine(
                excessBalancePassed
                    ? "РЕЗУЛЬТАТ: УСПІХ — друга транзакція відхилена."
                    : "РЕЗУЛЬТАТ: ПОМИЛКА — очікуваний результат не отримано.");

            PrintSeparator("СЦЕНАРІЙ 3: Alice надсилає 40 монет і сплачує комісію 2");
            var feeBalanceState =
                await CreateFundedDoubleSpendStateAsync(difficulty);
            var feeTransaction = AddDoubleSpendTestTransaction(
                transactionService,
                feeBalanceState.Chain,
                feeBalanceState.Alice,
                feeBalanceState.Bob,
                40,
                2);

            PrintDoubleSpendTransaction("Tx1", 40, 2, feeTransaction);
            Console.WriteLine(
                $"Майнінг виконує {feeBalanceState.Miner.Name}...");
            await feeBalanceState.Chain.MineBlockAsync(
                feeBalanceState.Miner.Address,
                showMiningDetails: false);
            var feeBlock = feeBalanceState.Chain.Chain.Last();
            var feeTransactionConfirmed = feeBlock.Transactions.Any(
                transaction =>
                    !transaction.IsCoinbase &&
                    transaction.From == feeBalanceState.Alice.Address &&
                    transaction.Amount == 40 &&
                    transaction.Fee == 2);
            var feeBalanceAlice =
                feeBalanceState.Chain.GetBalance(feeBalanceState.Alice.Address);
            var feeBalanceBob =
                feeBalanceState.Chain.GetBalance(feeBalanceState.Bob.Address);
            var feeBalanceMiner =
                feeBalanceState.Chain.GetBalance(feeBalanceState.Miner.Address);
            Console.WriteLine(
                $"Транзакція потрапила до блоку #{feeBlock.Index}: {feeTransactionConfirmed}");
            Console.WriteLine(
                $"Баланс Alice: {feeBalanceAlice} (очікується 8)");
            Console.WriteLine(
                $"Баланс Bob: {feeBalanceBob} | Баланс майнера Danil: {feeBalanceMiner}");
            var feeBalancePassed =
                feeTransaction.isValid &&
                feeTransactionConfirmed &&
                feeBalanceAlice == 8;
            Console.WriteLine(
                feeBalancePassed
                    ? "РЕЗУЛЬТАТ: УСПІХ — транзакцію підтверджено."
                    : "РЕЗУЛЬТАТ: ПОМИЛКА — очікуваний результат не отримано.");
            break;
        case "27":
            foreach (var maxTransactions in new[] { 4, 2, 1 })
            {
                await RunMerkleCapacityScenarioAsync(
                    maxTransactions,
                    difficulty);
            }
            break;
        default:
            Console.WriteLine("Invalid option.");
            break;
    }
    PrintSeparator("END OF RESULT");
}

void PrintExpiredTransactionsRemoved(
    IReadOnlyCollection<Transaction> expiredTransactions)
{
    if (expiredTransactions.Count > 0)
    {
        Console.WriteLine(
            $"Expired transactions removed: {expiredTransactions.Count}");
    }
}

async Task<(BlockChain Chain, Wallet Alice, Wallet Bob, Wallet Miner)>
    CreateFundedDoubleSpendStateAsync(int chainDifficulty)
{
    var chain = new BlockChain(chainDifficulty);
    var walletService = new WalletService();
    var alice = walletService.CreateWallet("Alice");
    var bob = walletService.CreateWallet("Bob");
    var miner = walletService.CreateWallet("Danil");

    for (var i = 0; i < 5; i++)
    {
        await chain.MineBlockAsync(
            alice.Address,
            showMiningDetails: false);
    }

    var initialBalance = chain.GetBalance(alice.Address);
    if (initialBalance != 50m)
    {
        throw new InvalidOperationException(
            $"Expected Alice to start with 50 coins, got {initialBalance}.");
    }

    Console.WriteLine(
        $"Початковий баланс Alice: {initialBalance} монет | " +
        $"Отримувач: {bob.Name} | Майнер: {miner.Name}");

    return (chain, alice, bob, miner);
}

(bool isValid, string errorMessage) AddDoubleSpendTestTransaction(
    TransactionService service,
    BlockChain chain,
    Wallet sender,
    Wallet recipient,
    decimal amount,
    decimal fee)
{
    var transaction = service.CreateTransaction(
        sender.Address,
        recipient.Address,
        amount,
        fee,
        sender);
    var balanceResult = service.ValidateBalance(
        transaction,
        chain.Chain,
        chain.Mempool.Pending.ToList());
    if (!balanceResult.IsValid)
    {
        return balanceResult;
    }

    return chain.Mempool.AddTransaction(transaction);
}

void PrintDoubleSpendTransaction(
    string label,
    decimal amount,
    decimal fee,
    (bool isValid, string errorMessage) result)
{
    var status = result.isValid
        ? "додано до мемпулу"
        : $"відхилено: {result.errorMessage}";
    Console.WriteLine(
        $"{label} ({amount} + Fee {fee} = {amount + fee}): {status}");
}

async Task RunMerkleCapacityScenarioAsync(
    int maxTransactionsPerBlock,
    int chainDifficulty)
{
    PrintSeparator(
        $"MERKLE DEMO: maxTransactionsPerBlock = {maxTransactionsPerBlock}");

    var chain = new BlockChain(chainDifficulty)
    {
        MaxTransactionsPerBlock = maxTransactionsPerBlock
    };
    var demoWalletService = new WalletService();
    var sender = demoWalletService.CreateWallet("Alice");
    var recipient = demoWalletService.CreateWallet("Bob");
    var miner = demoWalletService.CreateWallet("Danil");

    for (var i = 0; i < 5; i++)
    {
        await chain.MineBlockAsync(sender.Address, showMiningDetails: false);
    }

    var transactionService = new TransactionService();
    for (var i = 0; i < maxTransactionsPerBlock - 1; i++)
    {
        var transaction = transactionService.CreateTransaction(
            sender.Address,
            recipient.Address,
            1,
            1,
            sender);
        var result = chain.Mempool.AddTransaction(transaction);
        if (!result.isValid)
        {
            throw new InvalidOperationException(
                $"Could not add Merkle demo transaction: {result.errorMessage}");
        }
    }

    await chain.MineBlockAsync(miner.Address, showMiningDetails: false);
    var block = chain.Chain.Last();
    var merkleService = new MerkleService(new HashingService());

    Console.WriteLine(
        $"Транзакцій у блоці (включно з coinbase): {block.Transactions.Count}");
    Console.WriteLine($"MerkleRoot: {block.MerkleRoot}");

    for (var i = 0; i < block.Transactions.Count; i++)
    {
        var transaction = block.Transactions[i];
        var proof = merkleService.BuildProof(block.Transactions, i);
        var verified = chain.VerifyTransactionInChain(transaction.Id);
        Console.WriteLine(
            $"Tx #{i + 1} ({(transaction.IsCoinbase ? "coinbase" : transaction.Id)}): " +
            $"довжина доказу = {proof.Count}, перевірка = {verified}");

        if (proof.Count == 0)
        {
            Console.WriteLine("  Доказ порожній: транзакція є єдиним листком дерева.");
            continue;
        }

        foreach (var proofNode in proof)
        {
            var siblingSide = proofNode.IsLeftSibling ? "ліворуч" : "праворуч";
            Console.WriteLine(
                $"  Сусід {siblingSide}: {proofNode.Hash}");
        }
    }
}


