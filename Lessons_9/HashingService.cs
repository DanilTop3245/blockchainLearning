using System.Security.Cryptography;
using System.Text;

namespace BlockChainITStep;

public class HashingService
{
    public string ComputeBlockHash(Block block)
    {
        // Формуємо дані блока для обчислення хешу
        var blockData =
            $"{block.Index}{block.PrevHash}{block.TimeStamp}" +
            $"{block.MerkleRoot}{block.Data}{block.Author}" +
            $"{block.Nonce}{block.DifficultyAtMining}";
        return ComputeHash(blockData);
    }

    public string ComputeHash(string data)
    {
        // Обчислюємо криптографічний хеш SHA256
        using (var sha256 = SHA256.Create())
        {
            var bytes = Encoding.UTF8.GetBytes(data);
            var hashBytes = sha256.ComputeHash(bytes);
            return Convert.ToHexString(hashBytes);
        }
    }
}
