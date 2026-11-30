using BlockChainITStep;

public class Mempool
{
    private readonly List<Transaction> _transactions;
    private readonly TransactionService _transactionService;
    public Mempool(TransactionService transactionService)
    {
        _transactions = new List<Transaction>();
        _transactionService = transactionService;
    }
    public int Count => _transactions.Count;

    public IReadOnlyList<Transaction> Pending => _transactions.AsReadOnly();

    public (bool isValid, string errorMessage) AddTransaction(Transaction transaction)
    {
        var (isValid, errorMessage) = _transactionService.ValidateTransaction(transaction);
        if (!isValid)
        {
            return (false, errorMessage);
        }

        if (_transactions.Any(t => t.Id == transaction.Id))
        {
            return (false, "Transaction already exists in the mempool.");
        }
        _transactions.Add(transaction);
        return (true, string.Empty);
    }

    public List<Transaction> PeekTransaction(int maxTransactions)
    {
        return _transactions.Take(maxTransactions).ToList();
    }

    public List<Transaction> PeekFairTransactions(int maxTransaction)
    {
        if (maxTransaction <= 0 || _transactions.Count == 0)
        {
            return new List<Transaction>();
        }
        var result = new List<Transaction>();
        var remaining = new List<Transaction>(_transactions);

        var firstTransactionBySender = remaining
            .GroupBy(t => t.From)
            .Select(g => g.First())
            .ToList();
        foreach (var t in firstTransactionBySender)
        {
            if (result.Count == maxTransaction)
            {
                break;
            }
            result.Add(t);
            remaining.Remove(t);
        }

        if (result.Count < maxTransaction)
        {
            result.AddRange(remaining.Take(maxTransaction - result.Count));
        }

        return result;  
    }

    public void RemoveTransactions(List<Transaction> transactionsToRemove)
    {
        var idsToRemove = new HashSet<string>(transactionsToRemove.Select(t => t.Id));
        _transactions.RemoveAll(t => idsToRemove.Contains(t.Id));
    }
}