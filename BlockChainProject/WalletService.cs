using System.Security.Cryptography;

public class WalletService
{
    public List<Wallet> Wallets { get; set; } = new List<Wallet>();

    public Wallet CreateWallet(string name)
    {
        using var ecdsa = ECDsa.Create();
        var privateKey = ecdsa.ExportECPrivateKey();
        var publicKey = ecdsa.ExportSubjectPublicKeyInfo();

        var address = GetAddress(publicKey); // Use public key as address
        return new Wallet(name, address, publicKey, privateKey);
    }

    public string GetAddress(byte[] publicKey)
    {
        byte[] hash = SHA256.Create().ComputeHash(publicKey);
        return Convert.ToHexString(hash).ToLower()[..40];
    }

    public void AddWallet(Wallet wallet)
    {
        Wallets.Add(wallet);
    }

    public Wallet? GetWallet(int index)
    {
        if (index < 0 || index >= Wallets.Count)
        {
            return null;
        }

        return Wallets[index];
    }

    public void DisplayWallets()
    {
        if (Wallets.Count == 0)
        {
            Console.WriteLine("No wallets found.");
            return;
        }

        for (var i = 0; i < Wallets.Count; i++)
        {
            var wallet = Wallets[i];
            Console.WriteLine($"{i + 1}. Name: {wallet.Name}, Address: {wallet.Address}");
        }
    }

    public bool VerifySignature(byte[] data, byte[] signature, byte[] publicKey)
    {
        using var ecdsa = ECDsa.Create();
        ecdsa.ImportSubjectPublicKeyInfo(publicKey, out _);
        return ecdsa.VerifyData(data, signature, HashAlgorithmName.SHA256);
    }

    public static bool IsValidAddress(string address)
    {
        // Check if the address is a valid hexadecimal string of length 40
        return address.Length == 40 && address.All(c => Uri.IsHexDigit(c));
    }
}