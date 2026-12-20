using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

class Program
{
    static void Display(Reply reply)
    {
        Console.WriteLine("\n" + reply.Message);
        if (reply.Players == null)
        {
            Console.WriteLine("1  Создать сессию    2  Подключиться по ID    0  Выход");
            return;
        }

        Console.WriteLine($"Сессия {reply.RoomId}  |  {reply.Status}  |  Игроков: {reply.Players.Length}/{reply.Capacity}");
        for (int i = 0; i < reply.Players.Length; i++)
            Console.WriteLine($"  {i + 1}. {reply.Players[i]}" + (i == 0 ? " [Хост]" : ""));

        if (reply.IsHost && reply.Status == "Ожидание")
            Console.WriteLine("5  Начать матч");
        Console.WriteLine("3  Обновить список    4  Покинуть сессию    0  Выход");
    }

    static async Task Receive(StreamReader reader)
    {
        while (true)
        {
            string? line = await Protocol.ReadLine(reader, 8192);
            if (line == null) return;
            Reply reply = JsonSerializer.Deserialize<Reply>(line)
                          ?? throw new InvalidDataException("Сервер вернул пустой ответ.");
            Display(reply);
        }
    }

    static async Task Send(StreamWriter writer, string name)
    {
        while (true)
        {
            string? choice = Console.ReadLine()?.Trim();
            string command;
            switch (choice)
            {
                case "1": command = "CREATE|" + name; break;
                case "2":
                    Console.Write("Введите ID сессии: ");
                    string? id = Console.ReadLine()?.Trim();
                    if (id == null) return;
                    if (id.Length != 4 || !int.TryParse(id, out _) || id.Contains('|'))
                    {
                        Console.WriteLine("Введите четыре цифры. Для повторного подключения нажмите 2.");
                        continue;
                    }
                    command = $"JOIN|{id}|{name}";
                    break;
                case "3": command = "SHOW"; break;
                case "4": command = "LEAVE"; break;
                case "5": command = "START"; break;
                case "0":
                case null: return;
                default: Console.WriteLine("Выберите пункт меню цифрой от 0 до 5."); continue;
            }
            await writer.WriteLineAsync(command);
        }
    }

    static async Task Main()
    {
        Console.InputEncoding = new UTF8Encoding(false);
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("СЕТЕВОЙ ВОЕННЫЙ СИМУЛЯТОР  /  ИГРОВАЯ СЕССИЯ");
        try
        {
            Console.Write("IPv4 сервера (Enter для этого ПК): ");
            string? address = Console.ReadLine()?.Trim();
            if (address == null) return;
            if (address == "") address = "127.0.0.1";
            if (!IPAddress.TryParse(address, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
                throw new FormatException("Нужен IPv4-адрес из окна сервера.");

            string name;
            do
            {
                Console.Write("Имя игрока (1–24 символа): ");
                string? input = Console.ReadLine();
                if (input == null) return;
                name = input.Trim();
                if (!Protocol.ValidName(name))
                    Console.WriteLine("Используйте буквы, цифры, пробел, дефис или нижнее подчёркивание.");
            } while (!Protocol.ValidName(name));

            using var socket = new TcpClient();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            await socket.ConnectAsync(ip, Protocol.Port, timeout.Token);
            socket.NoDelay = true;
            var stream = socket.GetStream();
            using var reader = new StreamReader(stream, Protocol.Utf8, false, 1024, true);
            using var writer = new StreamWriter(stream, Protocol.Utf8, 1024, true) { AutoFlush = true };
            Task receive = Receive(reader);
            Task send = Task.Run(() => Send(writer, name));
            Task finished = await Task.WhenAny(receive, send);
            await finished;
            if (finished == send) return;
            Console.WriteLine("Сервер закрыл соединение. Запустите клиент заново.");
            if (!Console.IsInputRedirected)
            {
                Console.WriteLine("Окно закроется через 5 секунд.");
                await Task.Delay(5000);
            }
            return;
        }
        catch (OperationCanceledException) { Console.WriteLine("Сервер не ответил за 8 секунд. Проверьте адрес и сеть."); }
        catch (SocketException ex) { Console.WriteLine("Проверьте запуск сервера, IPv4 и порт 5000. " + ex.Message); }
        catch (Exception ex) when (ex is FormatException || ex is IOException || ex is JsonException ||
                                   ex is InvalidDataException || ex is DecoderFallbackException)
        {
            Console.WriteLine("Ошибка соединения: " + ex.Message);
        }
        if (!Console.IsInputRedirected) { Console.WriteLine("Нажмите Enter для выхода."); Console.ReadLine(); }
    }
}
