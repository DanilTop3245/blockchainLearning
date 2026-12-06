using BlockChainITStep;

public class DisplayService
{
    public void DisplayChain(BlockChain blockChain)
    {
        ArgumentNullException.ThrowIfNull(blockChain);

        Console.WriteLine($"Blockchain ({blockChain.Chain.Count} blocks):");
        if (blockChain.Chain.Count == 0)
        {
            Console.WriteLine("The blockchain is empty.");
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

        Console.WriteLine($"Mempool ({mempool.Count} transactions):");
        if (mempool.Count == 0)
        {
            Console.WriteLine("The mempool is empty.");
            return;
        }

        foreach (var transaction in mempool.Pending)
        {
            Console.WriteLine(transaction);
            Console.WriteLine(
                $"Waiting time: {mempool.GetWaitingTime(transaction).TotalSeconds:F1} seconds");
        }

        Console.WriteLine(new string('-', 30));
    }

    public void DisplayMempool(IReadOnlyCollection<Transaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        Console.WriteLine($"Mempool ({transactions.Count} transactions):");
        if (transactions.Count == 0)
        {
            Console.WriteLine("The mempool is empty.");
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

        Console.WriteLine($"Block Index: {block.Index}");
        Console.WriteLine($"Data: {block.Data}");
        Console.WriteLine($"Timestamp: {block.TimeStamp}");
        Console.WriteLine($"Previous Hash: {block.PrevHash}");
        Console.WriteLine($"Merkle Root: {block.MerkleRoot}");
        Console.WriteLine($"Block Hash: {block.Hash}");
        Console.WriteLine($"Author: {block.Author}");
        Console.WriteLine($"Nonce: {block.Nonce}");
        Console.WriteLine($"Difficulty: {block.DifficultyAtMining}");
        Console.WriteLine($"Attempts: {block.Attempts}");
        Console.WriteLine($"Mining Duration: {block.MiningDuration} seconds");

        var coinbaseTransaction = block.Transactions
            .FirstOrDefault(transaction => transaction.IsCoinbase);
        if (coinbaseTransaction != null)
        {
            var totalFees = block.Transactions
                .Where(transaction => !transaction.IsCoinbase)
                .Sum(transaction => transaction.Fee);
            var blockSubsidy = coinbaseTransaction.Amount - totalFees;
            Console.WriteLine(
                $"Miner reward: {blockSubsidy} + fees {totalFees} " +
                $"= {coinbaseTransaction.Amount}");
        }

        foreach (var transaction in block.Transactions)
        {
            Console.WriteLine(
                $"Transaction ID {transaction.Id}" +
                $"\tTransaction: From {transaction.From} " +
                $"To {transaction.To} Amount {transaction.Amount}");
            Console.WriteLine($"Fee: {transaction.Fee}");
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
            Console.WriteLine("No transactions found for this wallet.");
            return;
        }

        Console.WriteLine($"Transaction history for wallet {wallet.Name}:");
        foreach (var transaction in transactions)
        {
            Console.WriteLine(
                $"Transaction ID: {transaction.Id}, " +
                $"From: {transaction.From}, " +
                $"To: {transaction.To}, " +
                $"Amount: {transaction.Amount}, " +
                $"Fee: {transaction.Fee}, " +
                $"Timestamp: {transaction.Timestamp}");
        }
    }
}