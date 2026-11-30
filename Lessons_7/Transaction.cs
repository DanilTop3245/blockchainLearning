using System.Text;

namespace BlockChainITStep;

public class Transaction
{
    public string Id { get; set; } = string.Empty;

    public string From { get; set; } = string.Empty;

    public string To { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public DateTime Timestamp { get; set; }

    public byte[] Signature { get; set; } = Array.Empty<byte>();

    public byte[]? PublicKey { get; set; }

    public bool IsCoinbase {get; set;}

    public Transaction(string from, string to, decimal amount, byte[]? publicKey)
    {
        Id = Guid.NewGuid().ToString();
        From = from;
        To = to;
        Amount = amount;
        PublicKey = publicKey;
        Timestamp = DateTime.Now;
    }

    public string ToRawString()
    {
        return $"{Id}-{From}-{To}-{Amount}-{Timestamp}";
    }

    public override string ToString()
    {
        return $"Transaction ID: {Id}, From: {From}, To: {To}, Amount: {Amount}, Timestamp: {Timestamp}";
    }

    public byte[] GetDataToSign()
    {
        string dataToSign = $"{Id}-{From}-{To}-{Amount}-{Timestamp}";
        return Encoding.UTF8.GetBytes(dataToSign);
    }

    public static Transaction CreateCoinbaseTransaction(string minerAddress, decimal amount)
    {
        var tx = new Transaction("Coinbase", minerAddress, amount, null);
        tx.IsCoinbase = true;
        return tx;
    }
}


