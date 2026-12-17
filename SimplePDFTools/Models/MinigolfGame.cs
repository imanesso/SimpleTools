namespace SimpleTools.Models;

/// <summary>A minigolf round: players, their strokes per hole, and the rules.</summary>
public sealed class MinigolfGame
{
    public const int MinHoles = 1;
    public const int MaxHoles = 36;
    public const int DefaultHoles = 18;
    public const int MinStrokeLimit = 3;
    public const int MaxStrokeLimit = 12;
    public const int DefaultStrokeLimit = 7;
    public const int MaxPlayers = 12;
    public const int MaxNameLength = 30;

    public List<MinigolfPlayer> Players { get; set; } = [];

    public int Holes { get; set; } = DefaultHoles;

    /// <summary>Most strokes a player can score on one hole.</summary>
    public int StrokeLimit { get; set; } = DefaultStrokeLimit;

    /// <summary>The hole shown for score entry (1-based).</summary>
    public int CurrentHole { get; set; } = 1;

    public bool CanAddPlayer => Players.Count < MaxPlayers;

    /// <summary>Adds a player; returns an error message, or null on success.</summary>
    public string? AddPlayer(string? name)
    {
        var clean = CleanName(name);
        if (clean.Length == 0) return "Please enter a name.";
        if (!CanAddPlayer) return $"A game can have at most {MaxPlayers} players.";
        if (IsNameTaken(clean, except: null)) return $"There is already a player called \"{clean}\".";

        Players.Add(new MinigolfPlayer { Name = clean });
        return null;
    }

    /// <summary>Renames a player; returns an error message, or null on success.</summary>
    public string? RenamePlayer(MinigolfPlayer player, string? name)
    {
        var clean = CleanName(name);
        if (clean.Length == 0) return "A player needs a name.";
        if (IsNameTaken(clean, except: player)) return $"There is already a player called \"{clean}\".";

        player.Name = clean;
        return null;
    }

    public void RemovePlayer(MinigolfPlayer player) => Players.Remove(player);

    public void MovePlayer(MinigolfPlayer player, int delta)
    {
        var index = Players.IndexOf(player);
        var target = index + delta;
        if (index < 0 || target < 0 || target >= Players.Count) return;
        (Players[index], Players[target]) = (Players[target], Players[index]);
    }

    public int? GetScore(MinigolfPlayer player, int hole) =>
        player.Scores.TryGetValue(hole, out var strokes) ? strokes : null;

    /// <summary>Sets the strokes for a hole, capped to the stroke limit; null or 0 clears it.</summary>
    public void SetScore(MinigolfPlayer player, int hole, int? strokes)
    {
        if (hole < 1 || hole > Holes) return;
        if (strokes is null or <= 0)
        {
            player.Scores.Remove(hole);
        }
        else
        {
            player.Scores[hole] = Math.Min(strokes.Value, StrokeLimit);
        }
    }

    /// <summary>+1 stroke; an unplayed hole starts at 1. Stops at the stroke limit.</summary>
    public void AddStroke(MinigolfPlayer player, int hole) =>
        SetScore(player, hole, (GetScore(player, hole) ?? 0) + 1);

    /// <summary>−1 stroke; going below 1 marks the hole as not played.</summary>
    public void RemoveStroke(MinigolfPlayer player, int hole)
    {
        if (GetScore(player, hole) is int strokes) SetScore(player, hole, strokes - 1);
    }

    /// <summary>Number of scores that changing the hole count to <paramref name="holes"/> would delete.</summary>
    public int ScoresLostBySettingHoles(int holes) =>
        Players.Sum(p => p.Scores.Keys.Count(h => h > holes));

    public void SetHoles(int holes)
    {
        Holes = Math.Clamp(holes, MinHoles, MaxHoles);
        foreach (var player in Players)
        {
            foreach (var hole in player.Scores.Keys.Where(h => h > Holes).ToList())
            {
                player.Scores.Remove(hole);
            }
        }
        CurrentHole = Math.Min(CurrentHole, Holes);
    }

    /// <summary>Number of scores that a new stroke limit would lower.</summary>
    public int ScoresCappedByStrokeLimit(int limit) =>
        Players.Sum(p => p.Scores.Values.Count(s => s > limit));

    public void SetStrokeLimit(int limit)
    {
        StrokeLimit = Math.Clamp(limit, MinStrokeLimit, MaxStrokeLimit);
        foreach (var player in Players)
        {
            foreach (var (hole, strokes) in player.Scores.Where(s => s.Value > StrokeLimit).ToList())
            {
                player.Scores[hole] = StrokeLimit;
            }
        }
    }

    public void GoToHole(int hole) => CurrentHole = Math.Clamp(hole, 1, Holes);

    public int Total(MinigolfPlayer player) =>
        player.Scores.Where(s => s.Key >= 1 && s.Key <= Holes).Sum(s => s.Value);

    public int HolesPlayed(MinigolfPlayer player) =>
        player.Scores.Keys.Count(h => h >= 1 && h <= Holes);

    public bool HasAnyScores => Players.Any(p => HolesPlayed(p) > 0);

    /// <summary>True when every player has a score on every hole.</summary>
    public bool IsFinished => Players.Count > 0 && Players.All(p => HolesPlayed(p) == Holes);

    /// <summary>
    /// Players ordered by total strokes, lowest first. Equal totals share a place
    /// (1, 1, 3, …). Players who haven't played a hole yet come last, without a place.
    /// </summary>
    public IReadOnlyList<MinigolfStanding> GetStandings()
    {
        var playing = Players
            .Where(p => HolesPlayed(p) > 0)
            .OrderBy(Total)
            .ToList();

        var standings = new List<MinigolfStanding>();
        for (var i = 0; i < playing.Count; i++)
        {
            var total = Total(playing[i]);
            var place = i > 0 && standings[i - 1].Total == total ? standings[i - 1].Place : i + 1;
            standings.Add(new MinigolfStanding(playing[i], place, total, HolesPlayed(playing[i])));
        }

        standings.AddRange(Players
            .Where(p => HolesPlayed(p) == 0)
            .Select(p => new MinigolfStanding(p, null, 0, 0)));

        return standings;
    }

    /// <summary>Clears all scores and goes back to hole 1; players and rules stay.</summary>
    public void ResetScores()
    {
        foreach (var player in Players) player.Scores.Clear();
        CurrentHole = 1;
    }

    /// <summary>Repairs values from storage that are out of range.</summary>
    public void Normalize()
    {
        Players ??= [];
        Players.RemoveAll(p => p is null);
        foreach (var player in Players)
        {
            player.Name = CleanName(player.Name);
            player.Scores ??= [];
            foreach (var hole in player.Scores.Keys.Where(h => h < 1).ToList()) player.Scores.Remove(hole);
            foreach (var (hole, strokes) in player.Scores.Where(s => s.Value <= 0).ToList()) player.Scores.Remove(hole);
        }
        SetHoles(Holes);
        SetStrokeLimit(StrokeLimit);
        GoToHole(CurrentHole);
    }

    private bool IsNameTaken(string name, MinigolfPlayer? except) =>
        Players.Any(p => p != except && string.Equals(p.Name, name, StringComparison.CurrentCultureIgnoreCase));

    private static string CleanName(string? name)
    {
        var clean = string.Join(' ', (name ?? "").Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));
        return clean.Length > MaxNameLength ? clean[..MaxNameLength].TrimEnd() : clean;
    }
}

public sealed class MinigolfPlayer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";

    /// <summary>Strokes per hole number (1-based). A missing hole means "not played yet".</summary>
    public Dictionary<int, int> Scores { get; set; } = [];
}

/// <param name="Place">1-based place, shared on equal totals; null if the player hasn't played yet.</param>
public sealed record MinigolfStanding(MinigolfPlayer Player, int? Place, int Total, int HolesPlayed);
