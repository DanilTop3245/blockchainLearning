using System.Text;

namespace BlockChainITStep;

public class Transaction
{
    public string Id { get; set; } = string.Empty;

    public string From { get; set; } = string.Empty;

    public string To { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public decimal Fee { get; set; }

    public DateTime Timestamp { get; set; }

    public byte[] Signature { get; set; } = Array.Empty<byte>();

    public byte[]? PublicKey { get; set; }

    public bool IsCoinbase {get; set;}

    public Transaction(
        string from,
        string to,
        decimal amount,
        byte[]? publicKey,
        decimal fee)
    {
        Id = Guid.NewGuid().ToString();
        From = from;
        To = to;
        Amount = amount;
        Fee = fee;
        PublicKey = publicKey;
        Timestamp = DateTime.Now;
    }

    public Transaction() { }
    
    public string ToRawString()
    {
        return $"{Id}-{From}-{To}-{Amount}-{Fee}-{Timestamp}";
    }

    public override string ToString()
    {
        return $"Ідентифікатор транзакції: {Id}, відправник: {From}, отримувач: {To}, " +
            $"сума: {Amount}, комісія: {Fee}, часова позначка: {Timestamp}";
    }

    public byte[] GetDataToSign()
    {
        string dataToSign = $"{Id}-{From}-{To}-{Amount}-{Fee}-{Timestamp}";
        return Encoding.UTF8.GetBytes(dataToSign);
    }

    public static Transaction CreateCoinbaseTransaction(string minerAddress, decimal amount)
    {
        var tx = new Transaction("Винагорода за блок", minerAddress, amount, null, 0);
        tx.IsCoinbase = true;
        return tx;
    }
}


