namespace SimpleTools.Models;

public enum PadelMode { Americano, King }

public sealed class PadelPlayer : IGamePlayer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";

    /// <summary>Taking a break or gone home: keeps the results, but isn't put on court.</summary>
    public bool Paused { get; set; }
}

/// <summary>A padel session on one court: players, settings and the running game.</summary>
public sealed class PadelSession
{
    public const int MaxPlayers = 12;
    public const int PlayersOnCourt = 4;
    public const int MinMatchPoints = 4;
    public const int MaxMatchPoints = 99;

    public List<PadelPlayer> Players { get; set; } = [];
    public PadelMode Mode { get; set; } = PadelMode.Americano;

    /// <summary>Americano: points shared out in each match.</summary>
    public int MatchPoints { get; set; } = 24;

    /// <summary>King of the Court: how matches are counted.</summary>
    public PadelRules Rules { get; set; } = new();

    /// <summary>False while players and settings are being chosen.</summary>
    public bool Started { get; set; }

    public PadelAmericano Americano { get; set; } = new();
    public PadelKing King { get; set; } = new();

    public int MinPlayers => Mode == PadelMode.King ? 5 : PlayersOnCourt;

    public void Start()
    {
        if (Players.Count < MinPlayers) return;
        foreach (var player in Players) player.Paused = false;
        if (Mode == PadelMode.King) King.Start(Players); else Americano.Start(Players);
        Started = true;
    }

    /// <summary>Back to the setup: deletes the results, keeps players and settings.</summary>
    public void Reset()
    {
        Started = false;
        Americano = new();
        King = new();
        foreach (var player in Players) player.Paused = false;
    }

    /// <summary>Call after players were added, removed or paused during the session.</summary>
    public void SyncPlayers()
    {
        if (!Started) return;
        if (Mode == PadelMode.King) King.SyncPlayers(Players, Rules); else Americano.SyncPlayers(Players);
    }

    /// <summary>Pauses or brings back a player; returns an error message, or null on success.</summary>
    public string? TogglePause(PadelPlayer player)
    {
        if (!player.Paused && Players.Count(p => !p.Paused) <= PlayersOnCourt)
        {
            return $"{player.Name} can't pause: at least {PlayersOnCourt} players are needed.";
        }
        player.Paused = !player.Paused;
        if (!player.Paused && Mode == PadelMode.Americano) Americano.CatchUp(player, Players);
        SyncPlayers();
        return null;
    }

    /// <summary>Players with matches can only pause, so that results stay complete.</summary>
    public bool CanRemove(PadelPlayer player) =>
        !Started || !(Mode == PadelMode.King ? King.HasPlayed(player.Id) : Americano.HasPlayed(player.Id));

    public bool HasResults => Started && (Mode == PadelMode.King
        ? King.CanUndo
        : Americano.Finished.Any());

    public string TeamName(IEnumerable<Guid> team) =>
        string.Join(" & ", team.Select(id => Players.FirstOrDefault(p => p.Id == id)?.Name ?? "?"));

    /// <summary>Repairs values from storage that are out of range.</summary>
    public void Normalize()
    {
        Players ??= [];
        Players.RemoveAll(p => p is null);
        foreach (var player in Players) player.Name = PlayerRoster.CleanName(player.Name);
        Rules ??= new();
        if (!Enum.IsDefined(Mode)) Mode = PadelMode.Americano;
        MatchPoints = Math.Clamp(MatchPoints, MinMatchPoints, MaxMatchPoints);
        Rules.PointsPerGame = Math.Clamp(Rules.PointsPerGame, PadelRules.MinPointsPerGame, PadelRules.MaxPointsPerGame);
        Rules.MixAfterStays = Rules.MixAfterStays < PadelRules.MinKingStays ? 0 : Math.Min(Rules.MixAfterStays, PadelRules.MaxKingStays);

        var valid = Mode == PadelMode.King
            ? King?.IsValid(Players) == true
            : Americano?.IsValid(Players, MatchPoints) == true;
        if (!Started || !valid) Reset();
    }
}
