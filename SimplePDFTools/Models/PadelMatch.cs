namespace SimpleTools.Models;

public enum PadelTeam { A, B }

/// <summary>A normal match: two fixed teams of one or two players, counted in sets.</summary>
public sealed class PadelMatch
{
    public const char RallyA = 'A';
    public const char RallyB = 'B';

    public List<Guid> TeamA { get; set; } = [];
    public List<Guid> TeamB { get; set; } = [];

    /// <summary>One letter per rally: A or B, the team that won it.</summary>
    public string Rallies { get; set; } = "";

    public List<Guid> Team(PadelTeam team) => team == PadelTeam.A ? TeamA : TeamB;
    public bool Contains(Guid id) => TeamA.Contains(id) || TeamB.Contains(id);

    /// <summary>The first one or two players against the next ones; anyone after them sits out.</summary>
    public void Start(IReadOnlyList<PadelPlayer> players, PadelRules rules)
    {
        var size = rules.TeamSize;
        TeamA = players.Take(size).Select(p => p.Id).ToList();
        TeamB = players.Skip(size).Take(size).Select(p => p.Id).ToList();
        Rallies = "";
    }

    /// <summary>Counts a rally; ignored once the match is over.</summary>
    public void AddRally(PadelTeam winner, PadelRules rules)
    {
        if (PadelMatchScore.Count(Rallies, rules).Winner is not null) return;
        Rallies += winner == PadelTeam.A ? RallyA : RallyB;
    }

    public bool CanUndo => Rallies.Length > 0;

    public void Undo()
    {
        if (CanUndo) Rallies = Rallies[..^1];
    }

    /// <summary>Same teams, new score.</summary>
    public void PlayAgain() => Rallies = "";

    /// <summary>False if stored data is damaged.</summary>
    public bool IsValid(IReadOnlyList<PadelPlayer> players, PadelRules rules)
    {
        var known = players.Select(p => p.Id).ToHashSet();
        return TeamA is not null && TeamB is not null && Rallies is not null
            && TeamA.Count == rules.TeamSize && TeamB.Count == rules.TeamSize
            && TeamA.Concat(TeamB).Distinct().Count() == 2 * rules.TeamSize
            && TeamA.Concat(TeamB).All(known.Contains)
            && Rallies.All(c => c is RallyA or RallyB);
    }
}

/// <param name="A">Games of team A, or its points in a super tiebreak.</param>
public sealed record PadelSetResult(int A, int B, bool SuperTiebreak)
{
    public int Of(PadelTeam team) => team == PadelTeam.A ? A : B;
}

/// <summary>The score of a normal match, worked out from the list of rallies won.</summary>
/// <param name="Sets">Finished sets.</param>
/// <param name="Tiebreak">The current game is a tiebreak (at 6-6) or the super tiebreak.</param>
public sealed record PadelMatchScore(
    IReadOnlyList<PadelSetResult> Sets, int GamesA, int GamesB, int PointsA, int PointsB,
    bool Tiebreak, bool SuperTiebreak, PadelTeam? Winner)
{
    public const int GamesPerSet = 6;
    public const int TiebreakPoints = 7;
    public const int SuperTiebreakPoints = 10;

    public static PadelMatchScore Count(string rallies, PadelRules rules)
    {
        var sets = new List<PadelSetResult>();
        int gamesA = 0, gamesB = 0, a = 0, b = 0;
        var setsToWin = rules.BestOfThreeSets ? 2 : 1;

        foreach (var rally in rallies)
        {
            if (rally == PadelMatch.RallyA) a++; else b++;
            var (high, low) = (Math.Max(a, b), Math.Min(a, b));

            if (IsSuperTiebreak(sets, rules))
            {
                if (high < SuperTiebreakPoints || high - low < 2) continue;
                sets.Add(new(a, b, true));
            }
            else
            {
                var tiebreak = gamesA == GamesPerSet && gamesB == GamesPerSet;
                var gameWon = tiebreak
                    ? high >= TiebreakPoints && high - low >= 2
                    : high >= 4 && (!rules.Advantage || high - low >= 2);
                if (!gameWon) continue;

                if (a > b) gamesA++; else gamesB++;
                a = b = 0;

                var (most, least) = (Math.Max(gamesA, gamesB), Math.Min(gamesA, gamesB));
                if (!tiebreak && (most < GamesPerSet || most - least < 2)) continue;
                sets.Add(new(gamesA, gamesB, false));
                gamesA = gamesB = 0;
            }

            a = b = 0;
            var setsA = sets.Count(s => s.A > s.B);
            if (setsA == setsToWin) return new(sets, 0, 0, 0, 0, false, false, PadelTeam.A);
            if (sets.Count - setsA == setsToWin) return new(sets, 0, 0, 0, 0, false, false, PadelTeam.B);
        }

        var super = IsSuperTiebreak(sets, rules);
        return new(sets, gamesA, gamesB, a, b, super || (gamesA == GamesPerSet && gamesB == GamesPerSet), super, null);
    }

    public int Points(PadelTeam team) => team == PadelTeam.A ? PointsA : PointsB;
    public int Games(PadelTeam team) => team == PadelTeam.A ? GamesA : GamesB;
    public int SetsWon(PadelTeam team) => Sets.Count(s => team == PadelTeam.A ? s.A > s.B : s.B > s.A);

    /// <summary>What to show for a team: 0, 15, 30, 40, AD, or the plain number in a tiebreak.</summary>
    public string PointsLabel(PadelTeam team)
    {
        var (own, other) = team == PadelTeam.A ? (PointsA, PointsB) : (PointsB, PointsA);
        if (Tiebreak) return own.ToString();
        if (own >= 4 && own > other) return "AD";
        return own switch { 0 => "0", 1 => "15", 2 => "30", _ => "40" };
    }

    public bool IsDeuce => !Tiebreak && PointsA >= 3 && PointsA == PointsB;

    /// <summary>The third set is played as a super tiebreak once the sets stand at 1-1.</summary>
    private static bool IsSuperTiebreak(List<PadelSetResult> sets, PadelRules rules) =>
        rules.BestOfThreeSets && rules.SuperTiebreak && sets.Count == 2;
}
