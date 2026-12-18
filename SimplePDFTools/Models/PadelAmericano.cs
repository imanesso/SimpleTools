using System.Text.Json.Serialization;

namespace SimpleTools.Models;

public sealed class PadelAmericanoMatch
{
    public List<Guid> TeamA { get; set; } = [];
    public List<Guid> TeamB { get; set; } = [];

    /// <summary>Points of team A; team B gets the rest. Null while the match is being played.</summary>
    public int? PointsA { get; set; }

    public bool Contains(Guid id) => TeamA.Contains(id) || TeamB.Contains(id);
}

/// <summary>Americano on one court: partners change every match, points count per person.</summary>
public sealed class PadelAmericano
{
    /// <summary>Finished matches in order, plus the one being played (without points) at the end.</summary>
    public List<PadelAmericanoMatch> Matches { get; set; } = [];

    /// <summary>
    /// Matches a player is treated as having played when choosing who is next, so that
    /// someone who arrives late or took a break doesn't have to play non-stop to catch up.
    /// </summary>
    public Dictionary<Guid, int> Credits { get; set; } = [];

    [JsonIgnore]
    public PadelAmericanoMatch? Current => Matches is [.., { PointsA: null } open] ? open : null;

    [JsonIgnore]
    public IEnumerable<PadelAmericanoMatch> Finished => Matches.Where(m => m.PointsA is not null);

    public void Start(IReadOnlyList<PadelPlayer> players)
    {
        Matches = [];
        Credits = players.ToDictionary(p => p.Id, _ => 0);
        PlanNext(players);
    }

    /// <summary>Saves the result of the current match and plans the next one.</summary>
    public void FinishCurrent(int pointsA, IReadOnlyList<PadelPlayer> players)
    {
        if (Current is not { } match) return;
        match.PointsA = pointsA;
        PlanNext(players);
    }

    /// <summary>Applies added and pausing players; plans the open match again if one of its players left.</summary>
    public void SyncPlayers(IReadOnlyList<PadelPlayer> players)
    {
        foreach (var player in players.Where(p => !p.Paused && !Credits.ContainsKey(p.Id)).ToList()) CatchUp(player, players);

        var active = players.Where(p => !p.Paused).Select(p => p.Id).ToHashSet();
        if (Current is { } open)
        {
            if (open.TeamA.Concat(open.TeamB).All(active.Contains)) return;
            Matches.Remove(open);
        }
        PlanNext(players);
    }

    /// <summary>Puts a new or returning player level with whoever has played least.</summary>
    public void CatchUp(PadelPlayer player, IReadOnlyList<PadelPlayer> players)
    {
        var others = players.Where(p => p.Id != player.Id && !p.Paused && Credits.ContainsKey(p.Id)).ToList();
        var least = others.Count == 0 ? 0 : others.Min(p => Turns(p.Id));
        Credits[player.Id] = Math.Max(Credits.GetValueOrDefault(player.Id), least - MatchesPlayed(player.Id));
    }

    public bool HasPlayed(Guid id) => Matches.Any(m => m.Contains(id));

    public int MatchesPlayed(Guid id) => Finished.Count(m => m.Contains(id));

    /// <summary>Highest average per match first, because not everyone has played equally often.</summary>
    public IReadOnlyList<PadelAmericanoStanding> GetStandings(IReadOnlyList<PadelPlayer> players, int pointsPerMatch)
    {
        var rows = players.Select(p =>
        {
            var own = Finished.Where(m => m.Contains(p.Id)).ToList();
            var total = own.Sum(m => m.TeamA.Contains(p.Id) ? m.PointsA!.Value : pointsPerMatch - m.PointsA!.Value);
            return new PadelAmericanoStanding(p, null, own.Count == 0 ? 0 : (decimal)total / own.Count, total, own.Count);
        }).OrderByDescending(r => r.Played > 0).ThenByDescending(r => r.Average).ThenByDescending(r => r.Total).ToList();

        for (var i = 0; i < rows.Count && rows[i].Played > 0; i++)
        {
            var tied = i > 0 && rows[i - 1].Average == rows[i].Average && rows[i - 1].Total == rows[i].Total;
            rows[i] = rows[i] with { Place = tied ? rows[i - 1].Place : i + 1 };
        }
        return rows;
    }

    /// <summary>False if stored data is damaged.</summary>
    public bool IsValid(IReadOnlyList<PadelPlayer> players, int pointsPerMatch)
    {
        var known = players.Select(p => p.Id).ToHashSet();
        return Matches is not null && Credits is not null
            && Matches.All(m => m is { TeamA.Count: 2, TeamB.Count: 2 }
                && m.TeamA.Concat(m.TeamB).All(known.Contains)
                && (m.PointsA is null ? m == Matches[^1] : m.PointsA >= 0 && m.PointsA <= pointsPerMatch));
    }

    private int Turns(Guid id) => MatchesPlayed(id) + Credits.GetValueOrDefault(id);

    /// <summary>
    /// Whoever has played least is always in. Where several line-ups are equally fair, the one
    /// with the freshest partners wins, then fresh opponents and no long runs without a rest.
    /// </summary>
    private void PlanNext(IReadOnlyList<PadelPlayer> players)
    {
        var active = players.Where(p => !p.Paused).Select(p => (p.Id, Turns: Turns(p.Id))).OrderBy(p => p.Turns).ToList();
        if (active.Count < 4) return;

        var limit = active[3].Turns;
        var certain = active.Where(p => p.Turns < limit).Select(p => p.Id).ToList();
        var candidates = active.Where(p => p.Turns == limit).Select(p => p.Id).ToList();

        var partners = new Dictionary<(Guid, Guid), int>();
        var opponents = new Dictionary<(Guid, Guid), int>();
        foreach (var m in Finished)
        {
            Count(partners, m.TeamA[0], m.TeamA[1]);
            Count(partners, m.TeamB[0], m.TeamB[1]);
            foreach (var a in m.TeamA) foreach (var b in m.TeamB) Count(opponents, a, b);
        }
        var streaks = active.ToDictionary(p => p.Id, p => Finished.Reverse().TakeWhile(m => m.Contains(p.Id)).Count());

        PadelAmericanoMatch? best = null;
        var bestCost = int.MaxValue;
        foreach (var chosen in Choose(candidates, 4 - certain.Count))
        {
            List<Guid> four = [.. certain, .. chosen];
            foreach (var (a1, a2, b1, b2) in new[] { (0, 1, 2, 3), (0, 2, 1, 3), (0, 3, 1, 2) })
            {
                List<Guid> teamA = [four[a1], four[a2]], teamB = [four[b1], four[b2]];
                var cost = 40 * (Squared(partners, teamA[0], teamA[1]) + Squared(partners, teamB[0], teamB[1]))
                    + 4 * teamA.Sum(a => teamB.Sum(b => Squared(opponents, a, b)))
                    + 3 * four.Sum(id => streaks[id] * streaks[id]);
                if (cost >= bestCost) continue;
                bestCost = cost;
                best = new PadelAmericanoMatch { TeamA = teamA, TeamB = teamB };
            }
        }
        Matches.Add(best!);
    }

    private static (Guid, Guid) Pair(Guid a, Guid b) => a.CompareTo(b) < 0 ? (a, b) : (b, a);

    private static void Count(Dictionary<(Guid, Guid), int> counts, Guid a, Guid b) =>
        counts[Pair(a, b)] = counts.GetValueOrDefault(Pair(a, b)) + 1;

    private static int Squared(Dictionary<(Guid, Guid), int> counts, Guid a, Guid b)
    {
        var n = counts.GetValueOrDefault(Pair(a, b));
        return n * n;
    }

    private static IEnumerable<List<Guid>> Choose(List<Guid> from, int count)
    {
        if (count == 0) { yield return []; yield break; }
        for (var i = 0; i <= from.Count - count; i++)
        {
            foreach (var rest in Choose(from[(i + 1)..], count - 1)) yield return [from[i], .. rest];
        }
    }
}

/// <param name="Place">Shared on equal results; null before the first finished match.</param>
public sealed record PadelAmericanoStanding(PadelPlayer Player, int? Place, decimal Average, int Total, int Played);
