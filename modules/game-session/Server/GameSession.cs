using System;
using System.Collections.Generic;
using System.Linq;

public class GameSession
{
    public const int Capacity = 4;
    public int Id { get; }
    public Player Host { get; }
    public bool Started { get; private set; }
    public List<Player> Players { get; } = new List<Player>();

    public GameSession(int id, Player host)
    {
        Id = id;
        Host = host;
        Add(host);
    }

    private void Add(Player player)
    {
        Players.Add(player);
        player.Room = this;
    }

    public void Join(Player player)
    {
        if (Started) player.Notify("Матч уже запущен");
        else if (Players.Count >= Capacity) player.Notify("Сессия заполнена");
        else if (Players.Any(p => string.Equals(p.Name, player.Name, StringComparison.OrdinalIgnoreCase)))
            player.Notify("Это имя уже занято в комнате. Откройте клиент заново и введите другое имя.");
        else
        {
            Add(player);
            Broadcast($"Игрок {player.Name} подключился");
        }
    }

    public void Start(Player player)
    {
        if (player != Host) player.Notify("Только хост может начать матч");
        else if (Started) player.Notify("Матч уже запущен");
        else if (Players.Count < 2) player.Notify("Дождитесь ещё одного игрока");
        else
        {
            Started = true;
            Broadcast("Матч запущен");
        }
    }

    public void Broadcast(string message)
    {
        foreach (Player player in Players) player.Notify(message);
    }

    public Reply Snapshot(Player player, string message)
    {
        string[] names = Players.Select(p => p.Name).ToArray();
        return new Reply(message, Id, Started ? "Матч запущен" : "Ожидание",
                         names, Capacity, player == Host);
    }
}
