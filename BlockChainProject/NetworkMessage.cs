using System.Text.Json;

public class NetworkMessage
{
    public string Type { get; set; } = string.Empty;
    public JsonElement Data { get; set; }
}