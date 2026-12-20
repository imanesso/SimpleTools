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

    /// <summary>After a match: winners become (or stay) kings and the next two players challenge, or all teams are mixed.</summary>
    public void NextMatch(IReadOnlyList<PadelPlayer> players, PadelRules rules)
    {
        var match = Matches[^1];
        if (PadelScore.Count(match.Rallies, rules).Winner is not { } winner) return;

        var active = ActiveIds(players);
        var loser = winner == PadelSide.Kings ? PadelSide.Challengers : PadelSide.Kings;
        Matches.Add(IsMixDue(rules) ? Mix(active) : Seat(
            match.Team(winner).Where(active.Contains).ToList(),
            match.Waiting.Concat(match.Team(loser)).Where(active.Contains).ToList()));
        SyncPlayers(players, rules);
    }

    /// <summary>How often the kings of the latest match have won as kings in a row.</summary>
    public int KingStays(PadelRules rules)
    {
        var kings = Matches[^1].Kings.ToHashSet();
        var stays = 0;
        for (var i = Matches.Count - 1; i >= 0; i--)
        {
            var winner = PadelScore.Count(Matches[i].Rallies, rules).Winner;
            if (winner is null && i == Matches.Count - 1) continue; // still being played
            if (winner != PadelSide.Kings || !kings.SetEquals(Matches[i].Kings)) break;
            stays++;
        }
        return stays;
    }

    /// <summary>True when the match just ended and the kings have now stayed as often as allowed.</summary>
    public bool IsMixDue(PadelRules rules) =>
        rules.MixAfterStays > 0
        && PadelScore.Count(Matches[^1].Rallies, rules).Winner == PadelSide.Kings
        && KingStays(rules) >= rules.MixAfterStays;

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

    /// <summary>
    /// New teams for everyone. Whoever has waited longest plays first and the kings go last;
    /// nobody keeps their partner, and partners you've had least are preferred.
    /// </summary>
    private PadelKingMatch Mix(HashSet<Guid> active)
    {
        var last = Matches[^1];
        var order = last.Waiting.Concat(last.Challengers).Concat(last.Kings).Where(active.Contains).ToList();

        // With an odd number of players the one at the very back has no partner yet.
        List<Guid> single = order.Count % 2 == 1 ? [order[^1]] : [];
        var people = order.SkipLast(single.Count).ToList();

        var together = new Dictionary<(Guid, Guid), int>();
        foreach (var team in Matches.SelectMany(m => new[] { m.Kings, m.Challengers }))
        {
            together[Pair(team[0], team[1])] = together.GetValueOrDefault(Pair(team[0], team[1])) + 1;
        }

        var current = new HashSet<(Guid, Guid)> { Pair(last.Kings[0], last.Kings[1]), Pair(last.Challengers[0], last.Challengers[1]) };
        if (last.Waiting.Count % 2 == 0) current.UnionWith(last.Waiting.Chunk(2).Select(p => Pair(p[0], p[1])));

        List<Guid> best = [];
        var bestCost = int.MaxValue;
        Search([], Enumerable.Range(0, people.Count).ToList(), 0);
        return Seat([], [.. best, .. single]);

        // Pairs up the first person left with everyone else in turn and keeps the cheapest result.
        void Search(List<Guid> seated, List<int> left, int cost)
        {
            if (cost >= bestCost) return;
            if (left.Count == 0) { best = seated; bestCost = cost; return; }

            var match = MatchesToWait(seated.Count);
            foreach (var other in left.Skip(1))
            {
                var pair = Pair(people[left[0]], people[other]);
                if (current.Contains(pair)) continue;
                var late = Late(left[0], match) + Late(other, match);
                var times = together.GetValueOrDefault(pair);
                Search([.. seated, people[left[0]], people[other]],
                    left.Where(i => i != left[0] && i != other).ToList(), cost + 10_000 * late + times * times);
            }
        }

        // The first four play now, every further pair one match later.
        static int MatchesToWait(int position) => position < 4 ? 0 : position / 2 - 1;

        static int Late(int turn, int match)
        {
            var late = Math.Max(0, match - MatchesToWait(turn));
            return turn < 4 ? 10 * late : late * late; // being passed over for the next match counts most
        }
    }

    private static (Guid, Guid) Pair(Guid a, Guid b) => a.CompareTo(b) < 0 ? (a, b) : (b, a);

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
