using System.Security.Cryptography;

public class Wallet
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    public byte[] PublicKey { get; set; }
    public byte[] PrivateKey { get; set; }

    public Wallet(string name, string address, byte[] publicKey, byte[] privateKey)
    {
        Name = name;
        Address = address;
        PublicKey = publicKey;
        PrivateKey = privateKey;
    }
    public Wallet()
    {
        PublicKey = Array.Empty<byte>();
        PrivateKey = Array.Empty<byte>();
    }

    public byte[] Sign(byte[] data)
    {
        using var ecdsa = ECDsa.Create();
        ecdsa.ImportECPrivateKey(PrivateKey, out _);
        return ecdsa.SignData(data, HashAlgorithmName.SHA256);
    }
}
