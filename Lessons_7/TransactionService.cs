using BlockChainITStep;

namespace BlockChainITStep;

public class TransactionService
{
    private readonly WalletService _walletService = new WalletService();
    private readonly BalanceService _balanceService = new BalanceService();
    public Transaction CreateTransaction(
        string sender,
        string receiver,
        decimal amount,
        decimal fee,
        Wallet wallet)
    {
        var transaction = new Transaction(
            sender,
            receiver,
            amount,
            wallet.PublicKey,
            fee);
        transaction.Signature = wallet.Sign(transaction.GetDataToSign());
        var validationResult = ValidateTransaction(transaction);
        if (!validationResult.IsValid)
        {
            throw new ArgumentException(validationResult.ErrorMessage);
        }

        return transaction;
    }

    public (bool IsValid, string ErrorMessage) ValidateTransaction(
        Transaction transaction)
    {
        if (transaction.IsCoinbase)
        {
            if (string.IsNullOrWhiteSpace(transaction.To))
            {
                return (false, "Coinbase recipient address is required.");
            }

            if (transaction.Amount <= 0)
            {
                return (false, "Coinbase transaction amount must be greater than zero.");
            }

            if (transaction.Fee != 0)
            {
                return (false, "Coinbase transaction fee must be zero.");
            }

            return (true, string.Empty);
        }

        if (string.IsNullOrWhiteSpace(transaction.From))
        {
            return (false, "Sender address is required.");
        }

        if (string.IsNullOrWhiteSpace(transaction.To))
        {
            return (false, "Recipient address is required.");
        }

        if (transaction.Amount <= 0)
        {
            return (false, "Transaction amount must be greater than zero.");
        }

        if (transaction.Fee < 0)
        {
            return (false, "Transaction fee cannot be negative.");
        }

        if (transaction.PublicKey == null || transaction.PublicKey.Length == 0)
        {
            return (false, "Public key is required for signature verification.");
        }
        if (!_walletService.VerifySignature(transaction.GetDataToSign(), transaction.Signature, transaction.PublicKey))
        {
            return (false, "Invalid signature.");
        }

        return (true, string.Empty);
    }

    public (bool IsValid, string ErrorMessage) ValidateBalance(Transaction transaction, List<Block> chain)
    {
        return ValidateBalance(transaction, chain, new List<Transaction>());
    }

    public (bool IsValid, string ErrorMessage) ValidateBalance(
        Transaction transaction,
        List<Block> chain,
        List<Transaction> mempool)
    {
        if (transaction.IsCoinbase)
        {
            return (true, string.Empty);
        }

        var otherPendingTransactions = mempool
            .Where(pendingTransaction => pendingTransaction.Id != transaction.Id)
            .ToList();

        if (!_balanceService.HasSufficientBalance(
                transaction.From,
                transaction.Amount,
                transaction.Fee,
                chain,
                otherPendingTransactions))
        {
            return (false, "Insufficient balance for the transaction.");
        }

        var validationResult = ValidateTransaction(transaction);
        if (!validationResult.IsValid)
        {
            return (false, validationResult.ErrorMessage);
        }

        return (true, string.Empty);
    }
}