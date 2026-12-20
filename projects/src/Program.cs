using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using WeaponSystemModule;

class Program
{
    static async Task Main()
    {
        Console.InputEncoding = new UTF8Encoding(false);
        Console.OutputEncoding = Encoding.UTF8;
        while (true)
        {
            Console.WriteLine("\nСетевой симулятор | Лобби и бой");
            Console.WriteLine("1  Создать сетевую игру");
            Console.WriteLine("2  Подключиться к серверу");
            Console.WriteLine("3  Тренировка стрельбы");
            Console.WriteLine("4  Запустить отдельный сервер");
            Console.WriteLine("5  Проверить перезарядку и урон");
            Console.WriteLine("0  Выход");
            try
            {
                switch (Console.ReadLine()?.Trim())
                {
                    case "1":
                        await Host();
                        break;
                    case "2":
                        await GameClient.Run();
                        break;
                    case "3":
                        Training.Run();
                        break;
                    case "4":
                        await DedicatedServer();
                        break;
                    case "5":
                        CheckShots();
                        break;
                    case "0":
                    case null: return;
                    default: Console.WriteLine("Выберите пункт меню."); break;
                }
            }
            catch (SocketException ex)
            {
                Console.WriteLine($"Проверьте порт {Protocol.Port}. {ex.Message}");
            }
        }
    }

    static async Task DedicatedServer()
    {
        using var stop = new CancellationTokenSource();
        Task server = new GameServer().Run(stop.Token);
        if (server.IsCompleted) { await server; return; }
        Console.WriteLine("Enter останавливает отдельный сервер и возвращает в меню.");
        Console.ReadLine();
        stop.Cancel();
        await server;
    }

    static async Task Host()
    {
        using var stop = new CancellationTokenSource();
        Task server = new GameServer().Run(stop.Token);
        if (server.IsCompleted) { await server; return; }
        try { await GameClient.Run(createLocal: true); }
        finally
        {
            stop.Cancel();
            await server;
        }
    }

    static void CheckShots()
    {
        var gun = new WeaponSystem(2, 50);
        Console.WriteLine("Проверка по игровому времени. Прочность цели 100.");
        Console.WriteLine("0 с  " + gun.TryShoot(0, true));
        Console.WriteLine("1 с  " + gun.TryShoot(1, true));
        Console.WriteLine("2 с  " + gun.TryShoot(2, false));
        Console.WriteLine("4 с  " + gun.TryShoot(4, true, true));
        Console.WriteLine("6 с  " + gun.TryShoot(6, true));
    }
}
