using System.Security.Cryptography;
using BlockChainITStep;

public class WalletService
{
    public List<Wallet> Wallets { get; set; } = new List<Wallet>();
    public string? ActiveWalletAddress { get; set; }

    public Wallet? ActiveWallet =>
        Wallets.FirstOrDefault(w => w.Address == ActiveWalletAddress)
        ?? Wallets.FirstOrDefault();

    public Wallet CreateWallet(string name)
    {
        using var ecdsa = ECDsa.Create();
        var privateKey = ecdsa.ExportECPrivateKey();
        var publicKey = ecdsa.ExportSubjectPublicKeyInfo();

        var address = GetAddress(publicKey);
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
        if (string.IsNullOrEmpty(ActiveWalletAddress))
        {
            ActiveWalletAddress = wallet.Address;
        }
    }

    public bool SetActiveWallet(int index)
    {
        var wallet = GetWallet(index);
        if (wallet == null)
        {
            return false;
        }

        ActiveWalletAddress = wallet.Address;
        return true;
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
            Console.WriteLine("Гаманців не знайдено.");
            return;
        }

        for (var i = 0; i < Wallets.Count; i++)
        {
            var wallet = Wallets[i];
            var marker = wallet.Address == ActiveWallet?.Address ? " [АКТИВНИЙ]" : "";
            Console.WriteLine($"{i + 1}. Ім'я: {wallet.Name}{marker}, адреса: {wallet.Address}");
        }
    }

    public void DisplayWalletsWithBalances(
        List<Block> chain,
        IReadOnlyList<Transaction> mempool,
        BalanceService balanceService)
    {
        if (Wallets.Count == 0)
        {
            Console.WriteLine("Гаманців не знайдено.");
            return;
        }

        for (var i = 0; i < Wallets.Count; i++)
        {
            var wallet = Wallets[i];
            var confirmed = balanceService.GetBalance(wallet.Address, chain);
            var reserved = balanceService.GetReservedBalance(wallet.Address, mempool);
            var available = confirmed - reserved;
            var marker = wallet.Address == ActiveWallet?.Address ? " [АКТИВНИЙ]" : "";

            Console.WriteLine($"{i + 1}. {wallet.Name}{marker}");
            Console.WriteLine($"   Адреса: {wallet.Address}");
            Console.WriteLine($"   Підтверджений: {confirmed} | Зарезервовано: {reserved} | Доступний: {available}");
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
        return !string.IsNullOrWhiteSpace(address)
            && address.Length == 40
            && address.All(c => Uri.IsHexDigit(c));
    }
}