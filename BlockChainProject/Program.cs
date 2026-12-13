using BlockChainITStep;

const int difficulty = 1;
var displayService = new DisplayService();
var blockChainService = new BlockChain(difficulty);
var transactionService = new TransactionService();
var walletService = new WalletService();
var balanceService = new BalanceService();

Console.Write("Введіть порт свого вузла (наприклад, 5001): ");
var port = int.Parse(Console.ReadLine()!);

var storageService = new StorageService(port);
var p2pService = new P2pService(blockChainService, port);

void SaveNodeState()
{
    storageService.SaveBlockchain(blockChainService.Chain, blockChainService.Difficulty);
    storageService.SaveMempool(blockChainService.Mempool.Pending);
    storageService.SaveWallets(walletService);
    storageService.SavePeers(p2pService.GetPeersSnapshot());
}

// Відновлення стану ноди при запуску
var loadedChain = storageService.LoadBlockchain();
if (loadedChain != null)
{
    if (blockChainService.TryLoadChain(loadedChain.Chain, loadedChain.Difficulty))
    {
        Console.WriteLine($"[Storage] Блокчейн відновлено ({blockChainService.Chain.Count} блоків).");
    }
    else
    {
        Console.WriteLine("[Storage] Збережений блокчейн невалідний. Використано початковий стан.");
    }
}

var loadedMempool = storageService.LoadMempool();
if (loadedMempool != null)
{
    var restoredTxs = blockChainService.LoadMempoolTransactions(loadedMempool);
    Console.WriteLine($"[Storage] Відновлено валідних транзакцій у Mempool: {restoredTxs}.");
}

var loadedWallets = storageService.LoadWallets();
if (loadedWallets != null && loadedWallets.Wallets.Count > 0)
{
    walletService.Wallets = loadedWallets.Wallets;
    walletService.ActiveWalletAddress = loadedWallets.ActiveWalletAddress;
    Console.WriteLine($"[Storage] Відновлено гаманців: {walletService.Wallets.Count}.");
}
else
{
    var defaultWallet = walletService.CreateWallet($"Node_{port}_Main");
    walletService.AddWallet(defaultWallet);
}

p2pService.LoadPeers(storageService.LoadPeers());
p2pService.OnStateChanged = SaveNodeState;
p2pService.StartListening();
SaveNodeState();

Console.Write("Підключитися до початкової ноди? Введіть IP:Port (або Enter щоб пропустити): ");
var seedInput = Console.ReadLine()?.Trim();
if (!string.IsNullOrWhiteSpace(seedInput))
{
    var parts = seedInput.Split(':');
    if (parts.Length == 2 && int.TryParse(parts[1], out var seedPort))
    {
        await p2pService.ConnectToSeedNodeAsync(parts[0], seedPort);
    }
}

void PrintSeparator(string title)
{
    Console.WriteLine();
    Console.WriteLine(new string('=', 50));
    Console.WriteLine(title);
    Console.WriteLine(new string('=', 50));
}

string ToUkrainianYesNo(bool value)
{
    return value ? "Так" : "Ні";
}

while (true)
{
    PrintSeparator($"МЕНЮ (Нода :{port} | Активний: {walletService.ActiveWallet?.Name ?? "немає"})");
    Console.WriteLine("Оберіть дію:");
    Console.WriteLine("1. Змайнити блок (винагорода на активний гаманець)");
    Console.WriteLine("2. Переказати кошти з активного гаманця");
    Console.WriteLine("3. Показати ланцюжок");
    Console.WriteLine("4. Перевірити ланцюжок");
    Console.WriteLine("5. Додати 20 блоків");
    Console.WriteLine("6. Вийти");
    Console.WriteLine("7. Показати історію складності");
    Console.WriteLine("8. Знайти перший недійсний блок");
    Console.WriteLine("9. Знайти транзакцію за ідентифікатором");
    Console.WriteLine("10. Знайти транзакції користувача");
    Console.WriteLine("11. Створити демонстраційний ланцюжок (4 блоки, 12 транзакцій)");
    Console.WriteLine("12. Запустити демонстрацію подій блокчейну");
    Console.WriteLine("13. Знайти блок за індексом");
    Console.WriteLine("14. Знайти події за текстом");
    Console.WriteLine("15. Змінити дані другого блока");
    Console.WriteLine("16. Запустити аудит блокчейну");
    Console.WriteLine("17. Створити гаманець");
    Console.WriteLine("18. Показати гаманці та баланси");
    Console.WriteLine("19. Демонстрація підробленого підпису");
    Console.WriteLine("20. Перевірити баланси");
    Console.WriteLine("21. Показати історію транзакцій");
    Console.WriteLine("22. Створити 20 демонстраційних транзакцій (від Alice до Bob, 10 монет)");
    Console.WriteLine("23. Показати мемпул");
    Console.WriteLine("24. Статистика майнінгу");
    Console.WriteLine("25. Аудит економіки");
    Console.WriteLine("26. Перевірка подвійного списання коштів");
    Console.WriteLine("27. Дерево Меркла та докази транзакцій (4/2/1)");
    Console.WriteLine("28. Перевірити замовлення на концерт");
    Console.WriteLine("29. Перевірити вузли (PING)");
    Console.WriteLine("30. Обрати активний гаманець");
    Console.WriteLine("31. Підключитися до мережі (IP:Port початкової ноди)");
    Console.WriteLine("32. Синхронізувати ланцюжок та Mempool з мережею");
    Console.WriteLine("33. Blockchain Explorer (пошук транзакції + Merkle Proof)");
    Console.WriteLine("34. Запитати та перевірити Merkle Proof від іншої ноди");

    var option = Console.ReadLine();
    PrintSeparator($"РЕЗУЛЬТАТ / ПУНКТ {option}");
    switch (option)
    {
        case "1":
            var activeMiner = walletService.ActiveWallet;
            if (activeMiner == null)
            {
                Console.WriteLine("Немає активного гаманця. Спочатку створіть гаманець.");
                break;
            }

            var newBlock = await blockChainService.MineBlockAsync(activeMiner.Address);
            SaveNodeState();
            await p2pService.SendBroadcastAsync("Block", newBlock);
            break;

        case "2":
            var activeSender = walletService.ActiveWallet;
            if (activeSender == null)
            {
                Console.WriteLine("Спочатку створіть і оберіть активний гаманець.");
                break;
            }

            Console.WriteLine($"Активний гаманець: {activeSender.Name} ({activeSender.Address})");
            Console.WriteLine(
                $"Доступний баланс: {balanceService.GetAvailableBalance(activeSender.Address, blockChainService.Chain, blockChainService.Mempool.Pending)}");

            Console.Write("Адреса отримувача (40 hex-символів): ");
            var receiverAddress = Console.ReadLine()?.Trim() ?? string.Empty;
            if (!WalletService.IsValidAddress(receiverAddress))
            {
                Console.WriteLine("Невалідна адреса отримувача.");
                break;
            }

            if (receiverAddress == activeSender.Address)
            {
                Console.WriteLine("Відправник і отримувач мають бути різними.");
                break;
            }

            Console.Write("Сума: ");
            if (!decimal.TryParse(Console.ReadLine(), out var amount) || amount <= 0)
            {
                Console.WriteLine("Сума має бути додатнім числом.");
                break;
            }

            Console.Write("Комісія: ");
            if (!decimal.TryParse(Console.ReadLine(), out var fee) || fee <= 0)
            {
                Console.WriteLine("Комісія має бути більшою за нуль.");
                break;
            }

            PrintExpiredTransactionsRemoved(
                blockChainService.Mempool.RemoveExpiredTransactions());

            try
            {
                var tx = transactionService.CreateTransaction(
                    activeSender.Address,
                    receiverAddress,
                    amount,
                    fee,
                    activeSender);
                var balanceCheck = transactionService.ValidateBalance(
                    tx,
                    blockChainService.Chain,
                    blockChainService.Mempool.Pending.ToList());

                if (!balanceCheck.IsValid)
                {
                    Console.WriteLine(balanceCheck.ErrorMessage);
                    break;
                }

                var mempoolRes = blockChainService.Mempool.AddTransaction(tx);
                if (!mempoolRes.isValid)
                {
                    Console.WriteLine(mempoolRes.errorMessage);
                    break;
                }

                SaveNodeState();
                Console.WriteLine($"Транзакцію додано до Mempool. TxId: {tx.Id}");
                await p2pService.SendBroadcastAsync("Transaction", tx);
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine(ex.Message);
            }
            break;

        case "3":
            displayService.DisplayChain(blockChainService);
            displayService.DisplayMempool(blockChainService.Mempool);
            break;

        case "4":
            var isValid = blockChainService.IsChainValid();
            Console.WriteLine($"Блокчейн дійсний? {ToUkrainianYesNo(isValid)}");
            break;

        case "5":
            var batchMinerWallet = walletService.ActiveWallet;
            if (batchMinerWallet == null)
            {
                Console.WriteLine("Немає активного гаманця.");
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
            SaveNodeState();
            break;

        case "6":
            SaveNodeState();
            return;

        case "7":
            blockChainService.PrintDifficultyHistory();
            break;

        case "8":
            blockChainService.FindFirstInvalidBlock();
            break;

        case "9":
            Console.Write("Ідентифікатор транзакції: ");
            var transactionId = Console.ReadLine() ?? string.Empty;
            blockChainService.FindTransactionById(transactionId);
            break;

        case "10":
            Console.Write("Користувач: ");
            var user = Console.ReadLine() ?? string.Empty;
            Console.WriteLine("1. Усі");
            Console.WriteLine("2. Надіслані");
            Console.WriteLine("3. Отримані");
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
            SaveNodeState();
            Console.WriteLine("Демонстраційний ланцюжок створено.");
            break;

        case "12":
            var events = new[]
            {
                "Користувача Danil зареєстровано",
                "Користувач Danil придбав ноутбук",
                "Danil переказав Alice 100 монет",
                "Alice отримала переказ",
                "Замовлення доставлено"
            };

            foreach (var eventData in events)
            {
                await blockChainService.AddEventBlock(eventData);
            }

            Console.WriteLine("Створено п'ять блоків подій.");
            displayService.DisplayChain(blockChainService);
            Console.WriteLine($"Блокчейн дійсний? {ToUkrainianYesNo(blockChainService.IsValid())}");

            Console.WriteLine("Результати пошуку за словом «переказ»:");
            blockChainService.SearchEventByText("переказ");

            blockChainService.Chain[2].Data = "Danil переказав Alice 1000 монет";
            Console.WriteLine("Дані другого блока подій змінено.");
            Console.WriteLine($"Блокчейн дійсний? {ToUkrainianYesNo(blockChainService.IsValid())}");
            blockChainService.FindFirstInvalidBlock();
            break;

        case "13":
            Console.Write("Індекс блока: ");
            if (int.TryParse(Console.ReadLine(), out var blockIndex))
            {
                blockChainService.SearchBlockByIndex(blockIndex);
            }
            else
            {
                Console.WriteLine("Індекс має бути числом.");
            }
            break;

        case "14":
            Console.Write("Текст події: ");
            blockChainService.SearchEventByText(Console.ReadLine() ?? string.Empty);
            break;

        case "15":
            if (blockChainService.Chain.Count > 2)
            {
                blockChainService.Chain[2].Data = "Дані події змінено";
                Console.WriteLine("Дані другого блока змінено.");
                Console.WriteLine($"Блокчейн дійсний? {ToUkrainianYesNo(blockChainService.IsValid())}");
                blockChainService.FindFirstInvalidBlock();
            }
            else
            {
                Console.WriteLine("Спочатку створіть блоки подій.");
            }
            break;

        case "16":
            await blockChainService.CreateDemoChainAsync();
            Console.WriteLine("Демонстраційний ланцюжок транзакцій створено.");
            blockChainService.AuditBlockchain();

            if (blockChainService.Chain[1].Transactions.Count > 0)
            {
                blockChainService.Chain[1].Transactions[0].Amount += 100;
                Console.WriteLine("Суму транзакції в блоці 1 змінено.");
            }

            blockChainService.AuditBlockchain();
            break;

        case "17":
            Console.Write("Ім'я гаманця: ");
            var walletName = Console.ReadLine() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(walletName))
            {
                Console.WriteLine("Ім'я гаманця не може бути порожнім.");
                break;
            }

            var newWallet = walletService.CreateWallet(walletName);
            walletService.AddWallet(newWallet);
            SaveNodeState();
            Console.WriteLine($"Гаманець створено. Ім'я: {newWallet.Name}, адреса: {newWallet.Address}");
            break;

        case "18":
            walletService.DisplayWalletsWithBalances(
                blockChainService.Chain,
                blockChainService.Mempool.Pending,
                balanceService);
            break;

        case "19":
            var demoAlice = walletService.CreateWallet("Alice");
            var demoBob = walletService.CreateWallet("Bob");

            var validTransaction = transactionService.CreateTransaction(
                demoAlice.Address,
                demoBob.Address,
                50,
                1,
                demoAlice);
            var validTransactionResult =
                transactionService.ValidateTransaction(validTransaction);

            Console.WriteLine("Дійсна транзакція: від Alice до Bob, підписана Alice.");
            Console.WriteLine(
                $"Прийнято? {ToUkrainianYesNo(validTransactionResult.IsValid)}");

            var forgedTransaction = new Transaction(
                demoAlice.Address,
                demoBob.Address,
                50,
                demoBob.PublicKey,
                1);

            forgedTransaction.Signature =
                demoBob.Sign(forgedTransaction.GetDataToSign());

            Console.WriteLine("Недійсна транзакція: Alice -> Bob, підписана Bob.");
            var forgedValidation =
                transactionService.ValidateTransaction(forgedTransaction);

            Console.WriteLine($"Прийнято? {ToUkrainianYesNo(forgedValidation.IsValid)}");
            Console.WriteLine($"Причина: {forgedValidation.ErrorMessage}");

            try
            {
                await blockChainService.AddBlock(
                    new List<Transaction> { forgedTransaction },
                    demoAlice.Address);
                Console.WriteLine("Підроблену транзакцію додано. Цього не мало статися.");
            }
            catch (ArgumentException exception)
            {
                Console.WriteLine(
                    $"Блокчейн відхилив підроблену транзакцію: {exception.Message}");
            }

            blockChainService.AuditBlockchain();
            break;

        case "20":
            walletService.DisplayWalletsWithBalances(
                blockChainService.Chain,
                blockChainService.Mempool.Pending,
                balanceService);
            break;

        case "21":
            if (walletService.Wallets.Count == 0)
            {
                Console.WriteLine("Гаманців не знайдено.");
                break;
            }

            walletService.DisplayWallets();
            Console.Write("Номер гаманця: ");

            if (!int.TryParse(Console.ReadLine(), out var walletNumber))
            {
                Console.WriteLine("Номер гаманця має бути числом.");
                break;
            }

            var selectedWallet = walletService.GetWallet(walletNumber - 1);
            if (selectedWallet == null)
            {
                Console.WriteLine("Обраного гаманця не існує.");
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
                    1,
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
                        $"Транзакцію {i + 1} відхилено: {result.errorMessage}");
                }
            }

            SaveNodeState();
            Console.WriteLine(
                $"Створено демонстраційних транзакцій: {createdDemoTransactions} " +
                $"(Alice -> Bob, по 10 монет).");
            displayService.DisplayMempool(blockChainService.Mempool);
            break;

        case "23":
            displayService.DisplayMempool(blockChainService.Mempool);
            break;

        case "24":
            Console.WriteLine(
                $"Усього монет створено майнінгом: {blockChainService.GetTotalMinedCoins()}");
            break;

        case "25":
            if (walletService.Wallets.Count == 0)
            {
                Console.WriteLine("Гаманців не знайдено.");
                break;
            }

            RunEconomyAudit(blockChainService, walletService.Wallets);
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

            PrintDoubleSpendTransaction("Транзакція 1", 20, 1, firstExactTransaction);
            PrintDoubleSpendTransaction("Транзакція 2", 15, 2, secondExactTransaction);
            PrintDoubleSpendTransaction("Транзакція 3", 10, 2, thirdExactTransaction);
            Console.WriteLine($"Майнінг виконує {exactBalanceState.Miner.Name}...");
            await exactBalanceState.Chain.MineBlockAsync(
                exactBalanceState.Miner.Address,
                showMiningDetails: false);
            var exactBalanceBlock = exactBalanceState.Chain.Chain.Last();
            var exactBalanceConfirmed = exactBalanceBlock.Transactions
                .Count(transaction => !transaction.IsCoinbase);
            var exactBalanceAlice =
                exactBalanceState.Chain.GetBalance(exactBalanceState.Alice.Address);
            var exactBalanceBob =
                exactBalanceState.Chain.GetBalance(exactBalanceState.Bob.Address);
            var exactBalanceMiner =
                exactBalanceState.Chain.GetBalance(exactBalanceState.Miner.Address);
            Console.WriteLine(
                $"Підтверджено транзакцій у блоці #{exactBalanceBlock.Index}: {exactBalanceConfirmed}/3");
            Console.WriteLine($"Баланс Alice: {exactBalanceAlice} (очікується 0)");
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

            PrintDoubleSpendTransaction("Транзакція 1", 30, 2, firstExcessTransaction);
            PrintDoubleSpendTransaction("Транзакція 2", 28, 1, secondExcessTransaction);

            Console.WriteLine($"Майнінг виконує {excessBalanceState.Miner.Name}...");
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
                $"Підтверджено транзакцій у блоці #{excessBalanceBlock.Index}: {excessBalanceConfirmed}/1");
            Console.WriteLine($"Баланс Alice: {excessBalanceAlice} (очікується 18)");
            Console.WriteLine(
                $"Баланс Bob: {excessBalanceBob} | Баланс майнера Danil: {excessBalanceMiner}");
            var excessBalancePassed =
                firstExcessTransaction.isValid &&
                !secondExcessTransaction.isValid &&
                secondExcessTransaction.errorMessage ==
                    "Недостатньо коштів для транзакції." &&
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

            PrintDoubleSpendTransaction("Транзакція 1", 40, 2, feeTransaction);
            Console.WriteLine($"Майнінг виконує {feeBalanceState.Miner.Name}...");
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
                $"Транзакція потрапила до блоку #{feeBlock.Index}: {ToUkrainianYesNo(feeTransactionConfirmed)}");
            Console.WriteLine($"Баланс Alice: {feeBalanceAlice} (очікується 8)");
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
                await RunMerkleCapacityScenarioAsync(maxTransactions, difficulty);
            }
            break;

        case "28":
            await RunConcertOrderScenarioAsync(difficulty);
            break;

        case "29":
            await p2pService.CheckPeersAsync();
            break;

        case "30":
            walletService.DisplayWalletsWithBalances(
                blockChainService.Chain,
                blockChainService.Mempool.Pending,
                balanceService);
            Console.Write("Оберіть номер активного гаманця: ");
            if (int.TryParse(Console.ReadLine(), out var activeNum) &&
                walletService.SetActiveWallet(activeNum - 1))
            {
                SaveNodeState();
                Console.WriteLine($"Активний гаманець: {walletService.ActiveWallet?.Name}");
            }
            else
            {
                Console.WriteLine("Невірний номер гаманця.");
            }
            break;

        case "31":
            Console.Write("IP початкової ноди (наприклад, 127.0.0.1): ");
            var connectIp = Console.ReadLine()?.Trim() ?? "127.0.0.1";
            Console.Write("Порт початкової ноди: ");
            if (int.TryParse(Console.ReadLine(), out var connectPort))
            {
                await p2pService.ConnectToSeedNodeAsync(connectIp, connectPort);
                Console.WriteLine("Підключення та обмін вузлами завершено.");
            }
            else
            {
                Console.WriteLine("Невірний порт.");
            }
            break;

        case "32":
            await p2pService.SyncWithPeersAsync();
            break;

        case "33":
            Console.Write("Введіть ID транзакції: ");
            var searchTxId = Console.ReadLine()?.Trim() ?? string.Empty;
            var lookup = blockChainService.SearchTransactionExplorer(searchTxId);
            Console.WriteLine($"Статус: {lookup.Status}");
            if (lookup.Transaction != null)
            {
                Console.WriteLine(lookup.Transaction);
                if (lookup.Status == "Confirmed")
                {
                    Console.WriteLine(
                        $"Блок: #{lookup.BlockIndex} | Підтверджень: {lookup.Confirmations}");
                    var localProof = blockChainService.BuildMerkleProofResponse(searchTxId);
                    Console.WriteLine($"Merkle Proof ({localProof.Proof.Count} вузлів):");
                    foreach (var node in localProof.Proof)
                    {
                        var side = node.IsLeftSibling ? "LEFT" : "RIGHT";
                        Console.WriteLine($"  [{side}] {node.Hash}");
                    }
                }
            }
            break;

        case "34":
            Console.Write("Введіть ID транзакції для перевірки через мережу: ");
            var remoteTxId = Console.ReadLine()?.Trim() ?? string.Empty;
            var remoteProof = await p2pService.RequestMerkleProofAsync(remoteTxId);
            if (remoteProof == null)
            {
                Console.WriteLine("Не вдалося отримати відповідь від інших вузлів.");
                break;
            }
            var verifyResult = blockChainService.VerifyExternalMerkleProof(remoteProof);
            Console.WriteLine(verifyResult.Message);
            break;

        default:
            Console.WriteLine("Невідомий пункт меню.");
            break;
    }
    PrintSeparator("КІНЕЦЬ РЕЗУЛЬТАТУ");
}

void PrintExpiredTransactionsRemoved(
    IReadOnlyCollection<Transaction> expiredTransactions)
{
    if (expiredTransactions.Count > 0)
    {
        Console.WriteLine(
            $"Видалено прострочених транзакцій: {expiredTransactions.Count}");
    }
}

async Task<(BlockChain Chain, Wallet Alice, Wallet Bob, Wallet Miner)>
    CreateFundedDoubleSpendStateAsync(int chainDifficulty)
{
    var chain = new BlockChain(chainDifficulty);
    var demoWalletService = new WalletService();
    var alice = demoWalletService.CreateWallet("Alice");
    var bob = demoWalletService.CreateWallet("Bob");
    var miner = demoWalletService.CreateWallet("Danil");

    for (var i = 0; i < 5; i++)
    {
        await chain.MineBlockAsync(alice.Address, showMiningDetails: false);
    }

    var initialBalance = chain.GetBalance(alice.Address);
    if (initialBalance != 50m)
    {
        throw new InvalidOperationException(
            $"Очікувався початковий баланс Alice у 50 монет, отримано {initialBalance}.");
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
        $"{label} ({amount} + комісія {fee} = {amount + fee}): {status}");
}

void RunEconomyAudit(
    BlockChain chain,
    IReadOnlyCollection<Wallet> wallets)
{
    decimal totalWalletBalances = 0m;

    foreach (var wallet in wallets)
    {
        var walletBalance = chain.GetBalance(wallet.Address);
        totalWalletBalances += walletBalance;
        Console.WriteLine($"{wallet.Name} ({wallet.Address}): {walletBalance}");
    }

    var totalFees = chain.Chain
        .SelectMany(block => block.Transactions)
        .Where(transaction => !transaction.IsCoinbase)
        .Sum(transaction => transaction.Fee);
    var totalMinedCoins = chain.GetTotalMinedCoins();

    Console.WriteLine($"Сума балансів усіх гаманців: {totalWalletBalances}");
    Console.WriteLine($"Усього сплачено комісій: {totalFees}");
    Console.WriteLine(
        $"Монет створено майнінгом (без комісій): {totalMinedCoins}");
}

async Task RunConcertOrderScenarioAsync(int chainDifficulty)
{
    const decimal ticketPrice = 20m;
    const decimal transactionFee = 1m;

    var chain = new BlockChain(chainDifficulty);
    var demoWalletService = new WalletService();
    var buyer = demoWalletService.CreateWallet("Alice");
    var concertCashier = demoWalletService.CreateWallet("Каса концерту");
    var miner = demoWalletService.CreateWallet("Danil");
    var wallets = new[] { buyer, concertCashier, miner };

    for (var i = 0; i < 5; i++)
    {
        await chain.MineBlockAsync(buyer.Address, showMiningDetails: false);
    }

    Console.WriteLine(
        $"Початковий баланс покупця: {chain.GetBalance(buyer.Address)} монет.");

    var localTxService = new TransactionService();
    var firstPayment = localTxService.CreateTransaction(
        buyer.Address,
        concertCashier.Address,
        ticketPrice,
        transactionFee,
        buyer);
    var firstPaymentResult = AddConcertPayment(chain, localTxService, firstPayment);
    if (!firstPaymentResult.isValid)
    {
        throw new InvalidOperationException(
            $"Не вдалося створити перший платіж: {firstPaymentResult.errorMessage}");
    }

    var firstOrderId = "ЗАМОВЛЕННЯ-001";
    var firstPaymentId = firstPayment.Id;
    var firstTicketNumber = (int?)null;
    var nextTicketNumber = 1;

    Console.WriteLine(
        $"Створено замовлення {firstOrderId} на {ticketPrice} монет. " +
        $"Ідентифікатор платежу: {firstPaymentId}");
    PrintConcertOrderStatus(
        chain,
        firstOrderId,
        firstPaymentId,
        ref firstTicketNumber,
        ref nextTicketNumber);

    Console.WriteLine("Підтверджую перший платіж блоком...");
    await chain.MineBlockAsync(miner.Address, showMiningDetails: false);

    var secondPayment = localTxService.CreateTransaction(
        buyer.Address,
        concertCashier.Address,
        ticketPrice,
        transactionFee,
        buyer);
    var secondPaymentResult = AddConcertPayment(chain, localTxService, secondPayment);
    if (!secondPaymentResult.isValid)
    {
        throw new InvalidOperationException(
            $"Не вдалося створити другий платіж: {secondPaymentResult.errorMessage}");
    }

    var secondOrderId = "ЗАМОВЛЕННЯ-002";
    var secondPaymentId = secondPayment.Id;
    var secondTicketNumber = (int?)null;

    Console.WriteLine(
        $"Створено замовлення {secondOrderId} на {ticketPrice} монет. " +
        $"Ідентифікатор платежу: {secondPaymentId}");

    PrintSeparator("Замовлення до підтвердження другого платежу");
    PrintConcertOrderStatus(
        chain,
        firstOrderId,
        firstPaymentId,
        ref firstTicketNumber,
        ref nextTicketNumber);
    PrintConcertOrderStatus(
        chain,
        secondOrderId,
        secondPaymentId,
        ref secondTicketNumber,
        ref nextTicketNumber);

    var firstTicketBeforeRepeat = firstTicketNumber;
    Console.WriteLine("Повторна перевірка першого замовлення:");
    PrintConcertOrderStatus(
        chain,
        firstOrderId,
        firstPaymentId,
        ref firstTicketNumber,
        ref nextTicketNumber);
    if (firstTicketNumber != firstTicketBeforeRepeat)
    {
        throw new InvalidOperationException(
            "Номер квитка змінився під час повторної перевірки.");
    }

    Console.WriteLine("Підтверджую другий платіж блоком...");
    await chain.MineBlockAsync(miner.Address, showMiningDetails: false);

    PrintSeparator("Замовлення після підтвердження другого платежу");
    PrintConcertOrderStatus(
        chain,
        firstOrderId,
        firstPaymentId,
        ref firstTicketNumber,
        ref nextTicketNumber);
    PrintConcertOrderStatus(
        chain,
        secondOrderId,
        secondPaymentId,
        ref secondTicketNumber,
        ref nextTicketNumber);

    if (firstTicketNumber == null ||
        secondTicketNumber == null ||
        firstTicketNumber == secondTicketNumber)
    {
        throw new InvalidOperationException(
            "Квитки не були видані з унікальними стабільними номерами.");
    }

    PrintSeparator("Аудит економіки");
    RunEconomyAudit(chain, wallets);
    Console.WriteLine(
        $"Комісії ({transactionFee * 2}) сплатив покупець; вони додані " +
        "до винагороди Danil за майнінг і не є новоствореними монетами.");
}

(bool isValid, string errorMessage) AddConcertPayment(
    BlockChain chain,
    TransactionService service,
    Transaction transaction)
{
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

void PrintConcertOrderStatus(
    BlockChain chain,
    string orderId,
    string paymentId,
    ref int? ticketNumber,
    ref int nextTicketNumber)
{
    if (chain.VerifyTransactionInChain(paymentId))
    {
        if (ticketNumber == null)
        {
            ticketNumber = nextTicketNumber;
            nextTicketNumber++;
        }

        Console.WriteLine(
            $"{orderId}: Оплачено. Квиток №{ticketNumber} " +
            $"(платіж {paymentId}).");
    }
    else if (chain.Mempool.Pending.Any(
                 transaction => transaction.Id == paymentId))
    {
        Console.WriteLine(
            $"{orderId}: Очікує підтвердження (платіж {paymentId}).");
    }
    else
    {
        Console.WriteLine(
            $"{orderId}: Платіж не знайдено (ідентифікатор {paymentId}).");
    }
}

async Task RunMerkleCapacityScenarioAsync(
    int maxTransactionsPerBlock,
    int chainDifficulty)
{
    PrintSeparator(
        $"ДЕМОНСТРАЦІЯ ДЕРЕВА МЕРКЛА: максимум транзакцій у блоці = {maxTransactionsPerBlock}");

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

    var localTxService = new TransactionService();
    for (var i = 0; i < maxTransactionsPerBlock - 1; i++)
    {
        var transaction = localTxService.CreateTransaction(
            sender.Address,
            recipient.Address,
            1,
            1,
            sender);
        var result = chain.Mempool.AddTransaction(transaction);
        if (!result.isValid)
        {
            throw new InvalidOperationException(
                $"Не вдалося додати демонстраційну транзакцію дерева Меркла: {result.errorMessage}");
        }
    }

    await chain.MineBlockAsync(miner.Address, showMiningDetails: false);
    var block = chain.Chain.Last();
    var merkleService = new MerkleService(new HashingService());

    Console.WriteLine(
        $"Транзакцій у блоці (включно з винагородою): {block.Transactions.Count}");
    Console.WriteLine($"Корінь Меркла: {block.MerkleRoot}");

    for (var i = 0; i < block.Transactions.Count; i++)
    {
        var transaction = block.Transactions[i];
        var proof = merkleService.BuildProof(block.Transactions, i);
        var verified = chain.VerifyTransactionInChain(transaction.Id);
        Console.WriteLine(
            $"Транзакція №{i + 1} ({(transaction.IsCoinbase ? "винагорода" : transaction.Id)}): " +
            $"довжина доказу = {proof.Count}, результат перевірки = {ToUkrainianYesNo(verified)}");

        if (proof.Count == 0)
        {
            Console.WriteLine("  Доказ порожній: транзакція є єдиним листком дерева.");
            continue;
        }

        foreach (var proofNode in proof)
        {
            var siblingSide = proofNode.IsLeftSibling ? "ліворуч" : "праворуч";
            Console.WriteLine($"  Сусід {siblingSide}: {proofNode.Hash}");
        }
    }
}