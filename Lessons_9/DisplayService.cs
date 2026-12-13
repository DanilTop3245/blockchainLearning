using BlockChainITStep;

public class DisplayService
{
    public void DisplayChain(BlockChain blockChain)
    {
        ArgumentNullException.ThrowIfNull(blockChain);

        Console.WriteLine($"Блокчейн (блоків: {blockChain.Chain.Count}):");
        if (blockChain.Chain.Count == 0)
        {
            Console.WriteLine("Блокчейн порожній.");
            return;
        }

        foreach (var block in blockChain.Chain)
        {
            DisplayBlock(block);
        }
    }

    public void DisplayMempool(Mempool mempool)
    {
        ArgumentNullException.ThrowIfNull(mempool);

        Console.WriteLine($"Мемпул (транзакцій: {mempool.Count}):");
        if (mempool.Count == 0)
        {
            Console.WriteLine("Мемпул порожній.");
            return;
        }

        foreach (var transaction in mempool.Pending)
        {
            Console.WriteLine(transaction);
            Console.WriteLine(
                $"Час очікування: {mempool.GetWaitingTime(transaction).TotalSeconds:F1} с");
        }

        Console.WriteLine(new string('-', 30));
    }

    public void DisplayMempool(IReadOnlyCollection<Transaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        Console.WriteLine($"Мемпул (транзакцій: {transactions.Count}):");
        if (transactions.Count == 0)
        {
            Console.WriteLine("Мемпул порожній.");
            return;
        }

        foreach (var transaction in transactions)
        {
            Console.WriteLine(transaction);
        }

        Console.WriteLine(new string('-', 30));
    }

    public void DisplayBlock(Block block)
    {
        ArgumentNullException.ThrowIfNull(block);

        Console.WriteLine($"Індекс блока: {block.Index}");
        Console.WriteLine($"Дані: {block.Data}");
        Console.WriteLine($"Часова позначка: {block.TimeStamp}");
        Console.WriteLine($"Хеш попереднього блока: {block.PrevHash}");
        Console.WriteLine($"Корінь Меркла: {block.MerkleRoot}");
        Console.WriteLine($"Хеш блока: {block.Hash}");
        Console.WriteLine($"Автор: {block.Author}");
        Console.WriteLine($"Значення nonce: {block.Nonce}");
        Console.WriteLine($"Складність: {block.DifficultyAtMining}");
        Console.WriteLine($"Кількість спроб: {block.Attempts}");
        Console.WriteLine($"Тривалість майнінгу: {block.MiningDuration} с");

        var coinbaseTransaction = block.Transactions
            .FirstOrDefault(transaction => transaction.IsCoinbase);
        if (coinbaseTransaction != null)
        {
            var totalFees = block.Transactions
                .Where(transaction => !transaction.IsCoinbase)
                .Sum(transaction => transaction.Fee);
            var blockSubsidy = coinbaseTransaction.Amount - totalFees;
            Console.WriteLine(
                $"Винагорода майнера: {blockSubsidy} + комісії {totalFees} " +
                $"= {coinbaseTransaction.Amount}");
        }

        foreach (var transaction in block.Transactions)
        {
            Console.WriteLine(
                $"Ідентифікатор транзакції {transaction.Id}" +
                $"\tТранзакція: від {transaction.From} " +
                $"до {transaction.To}, сума {transaction.Amount}");
            Console.WriteLine($"Комісія: {transaction.Fee}");
        }

        Console.WriteLine(new string('-', 30));
    }

    public void PrintTransactionHistory(BlockChain blockChain, Wallet wallet)
    {
        var transactions = blockChain.Chain
            .SelectMany(b => b.Transactions)
            .Where(t => t.From == wallet.Address || t.To == wallet.Address)
            .ToList();

        if (transactions.Count == 0)
        {
            Console.WriteLine("Для цього гаманця транзакцій не знайдено.");
            return;
        }

        Console.WriteLine($"Історія транзакцій гаманця {wallet.Name}:");
        foreach (var transaction in transactions)
        {
            Console.WriteLine(
                $"Ідентифікатор транзакції: {transaction.Id}, " +
                $"Відправник: {transaction.From}, " +
                $"Отримувач: {transaction.To}, " +
                $"Сума: {transaction.Amount}, " +
                $"Комісія: {transaction.Fee}, " +
                $"Часова позначка: {transaction.Timestamp}");
        }
    }
}