namespace BlockChainITStep;

public class Block
{
    // Номер блока в ланцюжку
    public int Index { get; set; }

    // Хеш поточного блока
    public string Hash { get; set; } = string.Empty;

    public string Data { get; set; } = string.Empty;

    // Дані блока
    // Список транзакцій, які зберігатимуться в блоці
    public List<Transaction> Transactions { get; set; } = new();

    // Хеш попереднього блока
    public string PrevHash { get; set; } = string.Empty;

    public string MerkleRoot { get; set; } = string.Empty;

    public DateTime TimeStamp { get; set; }

    public string Author { get; set; } = string.Empty;

    // Число, що використовується для підтвердження виконання роботи
    public long Nonce { get; set; } 

    public decimal MiningDuration { get; set; } 
    // Час, витрачений на майнінг блока, у мілісекундах
    public int DifficultyAtMining { get; set; } 
    // Складність майнінгу на момент створення блока
    public long Attempts { get; set; } // Кількість спроб майнінгу блока

}

