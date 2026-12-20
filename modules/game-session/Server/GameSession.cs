using System.Diagnostics;
using WeaponSystemModule;
using System;
using System.Collections.Generic;
using System.Linq;

public class GameSession
{
    public const int Capacity = 4;
    public int Id { get; }
    public Player Host { get; }
    private readonly Stopwatch clock = new Stopwatch();
    private readonly Dictionary<Player, Target> targets = new Dictionary<Player, Target>();
    private readonly Dictionary<Player, WeaponSystem> guns = new Dictionary<Player, WeaponSystem>();
    private readonly Dictionary<Player, int> slots = new Dictionary<Player, int>();
    public string Status { get; private set; } = "Ожидание";
    public bool Started => Status == "Матч запущен";
    public List<Player> Players { get; } = new List<Player>();

    public GameSession(int id, Player host)
    {
        Id = id;
        Host = host;
        Add(host);
    }

    private void Add(Player player)
    {
        // Номера оставшихся игроков не меняются при выходе соседа.
        slots[player] = Enumerable.Range(1, Capacity).First(n => !slots.ContainsValue(n));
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
            if (Status == "Матч завершён")
            {
                Status = "Ожидание";
                targets.Clear();
                guns.Clear();
            }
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
            foreach (Player member in Players)
            {
                targets[member] = new Target();
                guns[member] = new WeaponSystem(2, 50);
            }
            clock.Restart();
            Status = "Матч запущен";
            Broadcast("Матч запущен");
        }
    }

    public void Fire(Player shooter, int slot)
    {
        if (!Started) { shooter.Notify("Выстрел доступен во время матча"); return; }
        if (targets[shooter].Health == 0) { shooter.Notify("Вы выбыли. Можно наблюдать за матчем."); return; }

        var opponents = Players.Where(p => p != shooter && targets[p].Health > 0).ToList();
        Player? victim = slot == 0 && opponents.Count == 1
            ? opponents[0]
            : opponents.FirstOrDefault(p => slots[p] == slot);
        if (victim == null)
        {
            shooter.Notify("Укажите живого соперника. Пример команды: 6 2");
            return;
        }

        Target target = targets[victim];
        int before = target.Health;
        string result = guns[shooter].ShootAt((float)clock.Elapsed.TotalSeconds, target);
        if (before == target.Health) { shooter.Notify(result); return; }
        Broadcast($"{shooter.Name} → {victim.Name}. {result}" + CheckWinner());
    }

    private string CheckWinner()
    {
        if (!Started) return "";
        var alive = Players.Where(p => targets[p].Health > 0).ToList();
        if (alive.Count > 1) return "";
        Status = "Матч завершён";
        clock.Stop();
        return alive.Count == 1 ? $" Победитель: {alive[0].Name}." : " Ничья.";
    }

    public void Remove(Player player)
    {
        Players.Remove(player);
        slots.Remove(player);
        targets.Remove(player);
        guns.Remove(player);
        if (player != Host) Broadcast($"Игрок {player.Name} вышел" + CheckWinner());
    }

    public void Broadcast(string message)
    {
        foreach (Player player in Players) player.Notify(message);
    }

    public Reply Snapshot(Player player, string message)
    {
        string[] names = Players.Select(p => p.Name).ToArray();
        int[]? health = targets.Count == 0 ? null
            : Players.Select(p => targets.TryGetValue(p, out var tank) ? tank.Health : 100).ToArray();
        return new Reply(message, Id, Status, names, Capacity, player == Host,
                         Players.Select(p => slots[p]).ToArray(), health, slots[player]);
    }
}
