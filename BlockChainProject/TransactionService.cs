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
                return (false, "Потрібна адреса отримувача винагороди за блок.");
            }

            if (transaction.Amount <= 0)
            {
                return (false, "Сума винагороди за блок має бути більшою за нуль.");
            }

            if (transaction.Fee != 0)
            {
                return (false, "Комісія винагороди за блок має дорівнювати нулю.");
            }

            return (true, string.Empty);
        }

        if (string.IsNullOrWhiteSpace(transaction.From))
        {
            return (false, "Потрібна адреса відправника.");
        }

        if (string.IsNullOrWhiteSpace(transaction.To))
        {
            return (false, "Потрібна адреса отримувача.");
        }

        if (transaction.Amount <= 0)
        {
            return (false, "Сума транзакції має бути більшою за нуль.");
        }

        if (transaction.Fee < 0)
        {
            return (false, "Комісія транзакції не може бути від'ємною.");
        }

        if (transaction.PublicKey == null || transaction.PublicKey.Length == 0)
        {
            return (false, "Для перевірки підпису потрібен відкритий ключ.");
        }
        if (!_walletService.VerifySignature(transaction.GetDataToSign(), transaction.Signature, transaction.PublicKey))
        {
            return (false, "Недійсний підпис.");
        }
        if (!WalletService.IsValidAddress(transaction.From))
        {
            return (false, "Неправильний формат адреси відправника.");
        }
        if (!WalletService.IsValidAddress(transaction.To))
        {
            return (false, "Неправильний формат адреси отримувача.");
        }
        if(_walletService.GetAddress(transaction.PublicKey) != transaction.From)
        {
            return (false, "Відкритий ключ не відповідає адресі відправника.");
        }
        if (transaction.Fee == 0)
        {
            return (false, "Комісія транзакції має бути більшою за нуль.");
        }
        if(transaction.Amount + transaction.Fee > decimal.MaxValue)
        {
            return (false, "Сума транзакції разом із комісією перевищує допустиме значення.");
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
            return (false, "Недостатньо коштів для транзакції.");
        }


        var validationResult = ValidateTransaction(transaction);
        if (!validationResult.IsValid)
        {
            return (false, validationResult.ErrorMessage);
        }

        return (true, string.Empty);
    }

        public (bool IsValid, string ErrorMessage) ValidateTransactionBalance(Transaction transaction, List<Block> chain, List<Transaction> mempool)
    {
        var validationResult = ValidateTransaction(transaction);
        if (!validationResult.IsValid)
        {
            return (false, validationResult.ErrorMessage);
        }

        var balanceValidationResult = ValidateBalance(transaction, chain, mempool);
        if (!balanceValidationResult.IsValid)
        {
            return (false, balanceValidationResult.ErrorMessage);
        }

        if(!_balanceService.HasSufficientBalance(transaction.From, transaction.Amount, transaction.Fee, chain, mempool))
        {
            return (false, "Недостатньо коштів для транзакції.");
        }

        return (true, string.Empty);
    }
}