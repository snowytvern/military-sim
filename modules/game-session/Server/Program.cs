using System;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

public class Player
{
    public string Name { get; set; } = "";
    public GameSession? Room { get; set; }
    private readonly TcpClient socket;
    // У каждого клиента своя очередь. Медленный клиент не задерживает остальных.
    private readonly Channel<Reply> outgoing = Channel.CreateBounded<Reply>(64);

    public Player(TcpClient socket) => this.socket = socket;

    public void Notify(string message)
    {
        Reply reply = Room?.Snapshot(this, message) ?? new Reply(message);
        if (!outgoing.Writer.TryWrite(reply)) socket.Dispose();
    }

    public async Task SendReplies(NetworkStream stream)
    {
        try
        {
            using var writer = new StreamWriter(stream, Protocol.Utf8, 1024, true) { AutoFlush = true };
            await foreach (Reply reply in outgoing.Reader.ReadAllAsync())
                await writer.WriteLineAsync(JsonSerializer.Serialize(reply));
        }
        catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException)
        {
            socket.Dispose();
        }
    }

    public void Close() => outgoing.Writer.TryComplete();
}

class GameServer
{
    private readonly LobbyServer lobby = new LobbyServer();
    private readonly object gate = new object();
    private readonly SemaphoreSlim connections = new SemaphoreSlim(100);

    async Task Serve(TcpClient socket, CancellationToken stop)
    {
        var player = new Player(socket);
        Task sender = Task.CompletedTask;
        try
        {
            using var registration = stop.Register(socket.Dispose);
            socket.NoDelay = true;
            // TCP проверяет, доступен ли игрок при обрыве сети без команды выхода.
            socket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
            NetworkStream stream = socket.GetStream();
            using var reader = new StreamReader(stream, Protocol.Utf8, false, 1024, true);
            sender = player.SendReplies(stream);
            player.Notify("Подключение установлено");
            while (true)
            {
                string? command = await Protocol.ReadLine(reader, 128);
                if (command == null || command == "QUIT") break;
                lock (gate) lobby.Handle(player, command);
            }
        }
        catch (Exception ex) when (ex is IOException || ex is SocketException ||
                                   ex is ObjectDisposedException || ex is InvalidDataException ||
                                   ex is DecoderFallbackException)
        {
            if (!stop.IsCancellationRequested) Console.WriteLine("Соединение прервано: " + ex.Message);
        }
        finally
        {
            lock (gate) lobby.Leave(player);
            player.Close();
            socket.Dispose();
            connections.Release();
            await sender;
        }
    }

    static async Task Main()
    {
        try { await new GameServer().Run(CancellationToken.None); }
        catch (SocketException ex) { Console.WriteLine("Порт недоступен. " + ex.Message); }
    }

    public async Task Run(CancellationToken stop)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var listener = new TcpListener(IPAddress.Any, Protocol.Port);
        try
        {
            listener.Start();
            Console.WriteLine($"Сервер запущен. TCP-порт {Protocol.Port}.");
            Console.WriteLine("На этом ПК используйте 127.0.0.1. Другу передайте адрес вашей общей сети, например Wi-Fi.");
            foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up ||
                    adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (var ip in adapter.GetIPProperties().UnicastAddresses)
                    if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                        Console.WriteLine($"Для другого ПК в той же сети ({adapter.Name}): {ip.Address}");
            }
            Console.WriteLine("Ожидание подключений. Оставьте это окно открытым. Остановка: Ctrl+C.");
            while (true)
            {
                await connections.WaitAsync(stop);
                TcpClient socket = await listener.AcceptTcpClientAsync(stop);
                _ = Serve(socket, stop);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        finally { listener.Stop(); }
    }
}
