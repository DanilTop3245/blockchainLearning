using System.Diagnostics;
using BlockChainITStep;

public class Mempool
{
    private readonly List<Transaction> _transactions;
    private readonly Dictionary<string, long> _addedAt;
    private readonly TransactionService _transactionService;
    public static readonly TimeSpan TransactionLifetime = TimeSpan.FromSeconds(60);

    public Mempool(TransactionService transactionService)
    {
        _transactions = new List<Transaction>();
        _addedAt = new Dictionary<string, long>();
        _transactionService = transactionService;
    }

    public int Count => _transactions.Count;

    public IReadOnlyList<Transaction> Pending => _transactions.AsReadOnly();

    public (bool isValid, string errorMessage) AddTransaction(Transaction transaction)
    {
        RemoveExpiredTransactions();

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
        _addedAt[transaction.Id] = Stopwatch.GetTimestamp();
        return (true, string.Empty);
    }

    public List<Transaction> RemoveExpiredTransactions()
    {
        var expiredTransactions = _transactions
            .Where(transaction =>
                Stopwatch.GetElapsedTime(_addedAt[transaction.Id]) >=
                TransactionLifetime)
            .ToList();

        RemoveTransactions(expiredTransactions);
        return expiredTransactions;
    }

    public TimeSpan GetWaitingTime(Transaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        if (!_addedAt.TryGetValue(transaction.Id, out var addedAt))
        {
            throw new InvalidOperationException(
                "Transaction is not waiting in the mempool.");
        }

        return Stopwatch.GetElapsedTime(addedAt);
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

        foreach (var id in idsToRemove)
        {
            _addedAt.Remove(id);
        }
    }
}