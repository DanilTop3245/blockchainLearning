namespace BlockChainITStep;

public class MerkleService
{
    private readonly HashingService _hashingService;

    public MerkleService(HashingService hashingService)
    {
        ArgumentNullException.ThrowIfNull(hashingService);
        _hashingService = hashingService;
    }

    public string ComputeMerkleRoot(List<Transaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        if (transactions.Count == 0)
        {
            return string.Empty;
        }

        var hashes = transactions
            .Select(transaction =>
            {
                ArgumentNullException.ThrowIfNull(transaction);
                return _hashingService.ComputeHash(transaction.ToRawString());
            })
            .ToList();

        while (hashes.Count > 1)
        {
            var nextLevel = new List<string>((hashes.Count + 1) / 2);

            for (var i = 0; i < hashes.Count; i += 2)
            {
                var rightHash = i + 1 < hashes.Count
                    ? hashes[i + 1]
                    : hashes[i];
                nextLevel.Add(
                    _hashingService.ComputeHash(hashes[i] + rightHash));
            }

            hashes = nextLevel;
        }

        return hashes[0];
    }
}

