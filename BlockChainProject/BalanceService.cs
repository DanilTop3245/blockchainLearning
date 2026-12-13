using BlockChainITStep;

public class BalanceService
{
    public decimal GetBalance(string address, List<Block> chain)
    {
        decimal balance = 0;

        foreach (var block in chain)
        {
            foreach (var transaction in block.Transactions)
            {
                if (transaction.From == address)
                {
                    balance -= transaction.Amount + transaction.Fee;
                }

                if (transaction.To == address)
                {
                    balance += transaction.Amount;
                }
            }
        }
        return balance;
    }

    public decimal GetReservedBalance(
        string address,
        IReadOnlyList<Transaction> mempool)
    {
        decimal reserved = 0;

        foreach (var transaction in mempool)
        {
            if (transaction.From == address)
            {
                reserved += transaction.Amount + transaction.Fee;
            }
        }

        return reserved;
    }

    public decimal GetAvailableBalance(
        string address,
        List<Block> chain,
        IReadOnlyList<Transaction> mempool)
    {
        return GetBalance(address, chain) - GetReservedBalance(address, mempool);
    }

    public bool HasSufficientBalance(
        string address,
        decimal amount,
        decimal fee,
        List<Block> chain,
        List<Transaction> mempool)
    {
        return GetAvailableBalance(address, chain, mempool) >= amount + fee;
    }
}