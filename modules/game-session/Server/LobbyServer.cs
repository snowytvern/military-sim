using System;
using System.Collections.Generic;
using System.Globalization;

public class LobbyServer
{
    private readonly Dictionary<int, GameSession> rooms = new Dictionary<int, GameSession>();
    private readonly Random random = new Random();

    // Сервер вызывает эти методы по очереди, даже если игроки пришли одновременно.
    public void Handle(Player player, string command)
    {
        string[] parts = command.Split('|');
        GameSession? room = player.Room;
        if (room != null)
        {
            if (parts[0] == "FIRE")
            {
                if (parts.Length == 1) room.Fire(player, 0);
                else if (parts.Length == 2 && int.TryParse(parts[1], out int slot) && slot > 0)
                    room.Fire(player, slot);
                else player.Notify("Неверный номер цели");
                return;
            }
            switch (command)
            {
                case "START": room.Start(player); break;
                case "SHOW": player.Notify("Состав комнаты"); break;
                case "LEAVE": Leave(player); break;
                default: player.Notify("Вы уже в комнате. Для смены комнаты сначала выйдите."); break;
            }
            return;
        }

        bool create = parts.Length == 2 && parts[0] == "CREATE";
        bool join = parts.Length == 3 && parts[0] == "JOIN";
        if (!create && !join)
        {
            player.Notify("Сначала создайте сессию или подключитесь по ID");
            return;
        }

        string name = parts[^1].Trim();
        if (!Protocol.ValidName(name))
        {
            player.Notify("Имя должно содержать от 1 до 24 символов. Допустимы буквы, цифры, пробел, _ и -.");
            return;
        }
        player.Name = name;
        if (create)
        {
            Create(player);
            return;
        }

        if (parts[1].Length != 4 ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int id) ||
            !rooms.TryGetValue(id, out GameSession? existing))
        {
            player.Notify("Сессия не найдена");
            return;
        }
        existing.Join(player);
    }

    private void Create(Player host)
    {
        int id = random.Next(1000, 10000);
        while (rooms.ContainsKey(id)) id = id == 9999 ? 1000 : id + 1;
        rooms.Add(id, new GameSession(id, host));
        host.Notify("Сессия создана");
    }

    public void Leave(Player player)
    {
        GameSession? room = player.Room;
        if (room == null) return;

        room.Remove(player);
        player.Room = null;
        player.Notify("Вы вышли из сессии");

        if (player == room.Host)
        {
            rooms.Remove(room.Id);
            foreach (Player other in room.Players)
            {
                other.Room = null;
                other.Notify("Хост вышел. Сессия закрыта.");
            }
            room.Players.Clear();
        }
    }
}
