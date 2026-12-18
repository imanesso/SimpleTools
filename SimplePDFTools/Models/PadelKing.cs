namespace SimpleTools.Models;

/// <summary>One match; also remembers who was waiting, so undo can go back to it.</summary>
public sealed class PadelKingMatch
{
    public List<Guid> Kings { get; set; } = [];
    public List<Guid> Challengers { get; set; } = [];
    public List<Guid> Waiting { get; set; } = [];

    /// <summary>Rallies won so far, see <see cref="PadelScore.Count"/>.</summary>
    public string Rallies { get; set; } = "";

    public List<Guid> Team(PadelSide side) => side == PadelSide.Kings ? Kings : Challengers;
    public bool Contains(Guid id) => Kings.Contains(id) || Challengers.Contains(id);
}

/// <summary>
/// King of the Court: winners stay, losers go to the back of the queue. The queue
/// is per person, so an even group keeps fixed pairs and an odd one mixes itself.
/// </summary>
public sealed class PadelKing
{
    /// <summary>All matches; the last one is being played (or just ended).</summary>
    public List<PadelKingMatch> Matches { get; set; } = [];

    public void Start(IReadOnlyList<PadelPlayer> players) =>
        Matches = [Seat([], players.Where(p => !p.Paused).Select(p => p.Id).ToList())];

    /// <summary>Counts a rally; ignored once the match is over.</summary>
    public void AddRally(PadelSide winner, PadelRules rules)
    {
        var match = Matches[^1];
        if (PadelScore.Count(match.Rallies, rules).Winner is not null) return;
        match.Rallies += winner == PadelSide.Kings ? PadelScore.KingRally : PadelScore.ChallengerRally;
    }

    /// <summary>After a match: winners become (or stay) kings, the next two players challenge.</summary>
    public void NextMatch(IReadOnlyList<PadelPlayer> players, PadelRules rules)
    {
        var match = Matches[^1];
        if (PadelScore.Count(match.Rallies, rules).Winner is not { } winner) return;

        var active = ActiveIds(players);
        var loser = winner == PadelSide.Kings ? PadelSide.Challengers : PadelSide.Kings;
        Matches.Add(Seat(
            match.Team(winner).Where(active.Contains).ToList(),
            match.Waiting.Concat(match.Team(loser)).Where(active.Contains).ToList()));
        SyncPlayers(players, rules);
    }

    public bool CanUndo => Matches.Count > 1 || Matches is [{ Rallies.Length: > 0 }];

    /// <summary>Takes back the last rally, also when that ended the previous match.</summary>
    public void Undo(IReadOnlyList<PadelPlayer> players, PadelRules rules)
    {
        if (!CanUndo) return;
        if (Matches[^1].Rallies.Length == 0) Matches.RemoveAt(Matches.Count - 1);
        Matches[^1].Rallies = Matches[^1].Rallies[..^1];
        SyncPlayers(players, rules);
    }

    /// <summary>
    /// Applies added, removed and pausing players: newcomers join the back of the
    /// queue, and the first one waiting takes over from a player who leaves mid-match.
    /// </summary>
    public void SyncPlayers(IReadOnlyList<PadelPlayer> players, PadelRules rules)
    {
        var match = Matches[^1];
        var active = ActiveIds(players);
        match.Waiting.RemoveAll(id => !active.Contains(id) || match.Contains(id));
        match.Waiting.AddRange(players.Select(p => p.Id)
            .Where(id => active.Contains(id) && !match.Contains(id) && !match.Waiting.Contains(id)).ToList());

        if (PadelScore.Count(match.Rallies, rules).Winner is not null) return;
        foreach (var team in new[] { match.Kings, match.Challengers })
        {
            for (var i = 0; i < team.Count; i++)
            {
                if (active.Contains(team[i]) || match.Waiting.Count == 0) continue;
                team[i] = match.Waiting[0];
                match.Waiting.RemoveAt(0);
            }
        }
    }

    public bool HasPlayed(Guid id) => Matches.Any(m => m.Contains(id));

    /// <summary>Most matches won first, then games won minus lost; equal results share a place.</summary>
    public IReadOnlyList<PadelKingStanding> GetStandings(IReadOnlyList<PadelPlayer> players, PadelRules rules)
    {
        var results = Matches.Select(m => (Match: m, Score: PadelScore.Count(m.Rallies, rules)))
            .Where(r => r.Score.Winner is not null).ToList();

        var rows = players.Select(p =>
        {
            int points = 0, played = 0, difference = 0;
            foreach (var (match, score) in results.Where(r => r.Match.Contains(p.Id)))
            {
                var side = match.Kings.Contains(p.Id) ? PadelSide.Kings : PadelSide.Challengers;
                var gamesUp = score.KingGames - score.ChallengerGames;
                played++;
                if (score.Winner == side) points++;
                difference += side == PadelSide.Kings ? gamesUp : -gamesUp;
            }
            return new PadelKingStanding(p, null, points, difference, played);
        }).OrderByDescending(r => r.Played > 0).ThenByDescending(r => r.Points).ThenByDescending(r => r.GameDifference).ToList();

        for (var i = 0; i < rows.Count && rows[i].Played > 0; i++)
        {
            var tied = i > 0 && rows[i - 1].Points == rows[i].Points && rows[i - 1].GameDifference == rows[i].GameDifference;
            rows[i] = rows[i] with { Place = tied ? rows[i - 1].Place : i + 1 };
        }
        return rows;
    }

    /// <summary>False if stored data is damaged.</summary>
    public bool IsValid(IReadOnlyList<PadelPlayer> players)
    {
        var known = players.Select(p => p.Id).ToHashSet();
        return Matches is { Count: > 0 } && Matches.All(m =>
            m is { Kings.Count: 2, Challengers.Count: 2, Waiting: not null, Rallies: not null }
            && m.Kings.Concat(m.Challengers).All(known.Contains));
    }

    private static PadelKingMatch Seat(List<Guid> kings, List<Guid> queue)
    {
        var missing = 2 - kings.Count;
        return new PadelKingMatch
        {
            Kings = [.. kings, .. queue.Take(missing)],
            Challengers = queue.Skip(missing).Take(2).ToList(),
            Waiting = queue.Skip(missing + 2).ToList(),
        };
    }

    private static HashSet<Guid> ActiveIds(IReadOnlyList<PadelPlayer> players) =>
        players.Where(p => !p.Paused).Select(p => p.Id).ToHashSet();
}

/// <param name="Place">Shared on equal results; null before the first finished match.</param>
public sealed record PadelKingStanding(PadelPlayer Player, int? Place, int Points, int GameDifference, int Played);
