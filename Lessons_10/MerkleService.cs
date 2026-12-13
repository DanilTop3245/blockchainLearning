namespace BlockChainITStep;

public sealed record MerkleProofNode(string Hash, bool IsLeftSibling);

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

    public IReadOnlyList<MerkleProofNode> BuildProof(
        IReadOnlyList<Transaction> transactions,
        int transactionIndex)
    {
        ArgumentNullException.ThrowIfNull(transactions);
        ArgumentOutOfRangeException.ThrowIfNegative(transactionIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(
            transactionIndex,
            transactions.Count);

        var level = transactions
            .Select(transaction =>
            {
                ArgumentNullException.ThrowIfNull(transaction);
                return _hashingService.ComputeHash(transaction.ToRawString());
            })
            .ToList();
        var proof = new List<MerkleProofNode>();
        var index = transactionIndex;

        while (level.Count > 1)
        {
            var isRightChild = index % 2 == 1;
            var siblingIndex = isRightChild ? index - 1 : index + 1;
            var siblingHash = siblingIndex < level.Count
                ? level[siblingIndex]
                : level[index];

            proof.Add(new MerkleProofNode(siblingHash, isRightChild));

            var nextLevel = new List<string>((level.Count + 1) / 2);
            for (var i = 0; i < level.Count; i += 2)
            {
                var rightHash = i + 1 < level.Count
                    ? level[i + 1]
                    : level[i];
                nextLevel.Add(_hashingService.ComputeHash(level[i] + rightHash));
            }

            index /= 2;
            level = nextLevel;
        }

        return proof;
    }

    public bool VerifyProof(
        Transaction transaction,
        IReadOnlyList<MerkleProofNode> proof,
        string merkleRoot)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentNullException.ThrowIfNull(proof);
        ArgumentNullException.ThrowIfNull(merkleRoot);

        var currentHash =
            _hashingService.ComputeHash(transaction.ToRawString());
        foreach (var proofNode in proof)
        {
            currentHash = proofNode.IsLeftSibling
                ? _hashingService.ComputeHash(proofNode.Hash + currentHash)
                : _hashingService.ComputeHash(currentHash + proofNode.Hash);
        }

        return currentHash == merkleRoot;
    }
}

