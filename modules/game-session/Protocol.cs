using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// Одно сообщение занимает одну строку UTF-8. Команды разделяют поля символом |.
public static class Protocol
{
    public static bool ValidName(string name) =>
        name.Length >= 1 && name.Length <= 24 &&
        name.All(c => char.IsLetterOrDigit(c) || " _-".Contains(c));

    public const int Port = 5056;
    public static readonly Encoding Utf8 = new UTF8Encoding(false, true);

    // Ограничиваем длину ещё во время чтения, до разбора команды.
    public static async Task<string?> ReadLine(StreamReader reader, int limit)
    {
        var line = new StringBuilder();
        var symbol = new char[1];
        while (await reader.ReadAsync(symbol.AsMemory()) > 0)
        {
            if (symbol[0] == '\n') return line.ToString().TrimEnd('\r');
            if (line.Length >= limit) throw new InvalidDataException("Слишком длинное сообщение.");
            line.Append(symbol[0]);
        }
        return null;
    }
}

// Сервер присылает игроку актуальное состояние его комнаты после каждого события.
public record Reply(string Message, int RoomId = 0, string Status = "",
                    string[]? Players = null, int Capacity = 0, bool IsHost = false,
                    int[]? Slots = null, int[]? Health = null, int Self = 0);
