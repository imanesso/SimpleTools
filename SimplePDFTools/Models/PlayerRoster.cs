namespace SimpleTools.Models;

/// <summary>A player in any of the games.</summary>
public interface IGamePlayer
{
    Guid Id { get; }
    string Name { get; set; }
}

/// <summary>Adding, renaming and ordering players; shared by all games.</summary>
public static class PlayerRoster
{
    public const int MaxNameLength = 30;

    /// <summary>Adds a player; returns an error message, or null on success.</summary>
    public static string? Add<T>(List<T> players, string? name, int maxPlayers) where T : IGamePlayer, new()
    {
        var clean = CleanName(name);
        if (clean.Length == 0) return "Please enter a name.";
        if (players.Count >= maxPlayers) return $"A game can have at most {maxPlayers} players.";
        if (IsNameTaken(players, clean, except: null)) return $"There is already a player called \"{clean}\".";

        players.Add(new T { Name = clean });
        return null;
    }

    /// <summary>Renames a player; returns an error message, or null on success.</summary>
    public static string? Rename<T>(List<T> players, T player, string? name) where T : IGamePlayer
    {
        var clean = CleanName(name);
        if (clean.Length == 0) return "A player needs a name.";
        if (IsNameTaken(players, clean, except: player.Id)) return $"There is already a player called \"{clean}\".";

        player.Name = clean;
        return null;
    }

    public static void Move<T>(List<T> players, T player, int delta) where T : IGamePlayer
    {
        var index = players.IndexOf(player);
        var target = index + delta;
        if (index < 0 || target < 0 || target >= players.Count) return;
        (players[index], players[target]) = (players[target], players[index]);
    }

    public static string CleanName(string? name)
    {
        var clean = string.Join(' ', (name ?? "").Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));
        return clean.Length > MaxNameLength ? clean[..MaxNameLength].TrimEnd() : clean;
    }

    private static bool IsNameTaken<T>(List<T> players, string name, Guid? except) where T : IGamePlayer =>
        players.Any(p => p.Id != except && string.Equals(p.Name, name, StringComparison.CurrentCultureIgnoreCase));
}
