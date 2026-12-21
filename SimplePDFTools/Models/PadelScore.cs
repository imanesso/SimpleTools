namespace SimpleTools.Models;

public enum PadelSide { Kings, Challengers }

/// <summary>How a King of the Court or normal match is counted.</summary>
public sealed class PadelRules
{
    public const int MinPointsPerGame = 1;
    public const int MaxPointsPerGame = 50;

    /// <summary>True: 15-30-40. False: simple points up to <see cref="PointsPerGame"/>.</summary>
    public bool TennisCounting { get; set; } = true;

    /// <summary>At 40-40: true = two points in a row are needed (AD), false = the next point decides.</summary>
    public bool Advantage { get; set; }

    /// <summary>Points that win a game with simple counting.</summary>
    public int PointsPerGame { get; set; } = 11;

    /// <summary>True: first to two games. False: a single game.</summary>
    public bool BestOfThree { get; set; } = true;

    public const int MinKingStays = 1;
    public const int MaxKingStays = 5;

    /// <summary>All teams are mixed after the kings stayed this many times in a row; 0 = never.</summary>
    public int MixAfterStays { get; set; }

    /// <summary>Normal match: true = 1 vs 1, false = 2 vs 2.</summary>
    public bool Singles { get; set; }

    /// <summary>Normal match: true = first to two sets, false = a single set.</summary>
    public bool BestOfThreeSets { get; set; } = true;

    /// <summary>Normal match, best of 3 sets: the third set is a tiebreak to 10.</summary>
    public bool SuperTiebreak { get; set; }

    public int TeamSize => Singles ? 1 : 2;

    public static string Times(int count) => count == 1 ? "1 time" : $"{count} times";

    public string DescribeMatch() =>
        (Singles ? "1 vs 1" : "2 vs 2") + " · " +
        (BestOfThreeSets ? "Best of 3 sets" + (SuperTiebreak ? ", super tiebreak as third set" : "") : "1 set") + " · " +
        (Advantage ? "with AD" : "without AD");

    public string Describe() =>
        (BestOfThree ? "Best of 3 games" : "1 game") + " · " +
        (TennisCounting ? "15-30-40, " + (Advantage ? "with AD" : "without AD") : $"first to {PointsPerGame} points") +
        (MixAfterStays > 0 ? $" · new teams after the kings stay {Times(MixAfterStays)}" : "");
}

/// <summary>The score of a match, worked out from the list of rallies won.</summary>
public sealed record PadelScore(int KingGames, int ChallengerGames, int KingPoints, int ChallengerPoints, PadelSide? Winner)
{
    public const char KingRally = 'K';
    public const char ChallengerRally = 'C';

    /// <param name="rallies">One letter per rally: K (kings won it) or C (challengers won it).</param>
    public static PadelScore Count(string rallies, PadelRules rules)
    {
        int kingGames = 0, challengerGames = 0, king = 0, challenger = 0;
        var gamesToWin = rules.BestOfThree ? 2 : 1;

        foreach (var rally in rallies)
        {
            if (rally == KingRally) king++; else challenger++;

            if (!IsGameWon(Math.Max(king, challenger), Math.Min(king, challenger), rules)) continue;

            if (king > challenger) kingGames++; else challengerGames++;
            king = challenger = 0;

            if (kingGames == gamesToWin) return new(kingGames, challengerGames, 0, 0, PadelSide.Kings);
            if (challengerGames == gamesToWin) return new(kingGames, challengerGames, 0, 0, PadelSide.Challengers);
        }
        return new(kingGames, challengerGames, king, challenger, null);
    }

    public int Games(PadelSide side) => side == PadelSide.Kings ? KingGames : ChallengerGames;

    /// <summary>What to show for a side: 0, 15, 30, 40, AD, or the plain number.</summary>
    public string PointsLabel(PadelSide side, PadelRules rules)
    {
        var (own, other) = side == PadelSide.Kings ? (KingPoints, ChallengerPoints) : (ChallengerPoints, KingPoints);
        if (!rules.TennisCounting) return own.ToString();
        if (own >= 4 && own > other) return "AD";
        return own switch { 0 => "0", 1 => "15", 2 => "30", _ => "40" };
    }

    public bool IsDeuce(PadelRules rules) =>
        rules.TennisCounting && KingPoints >= 3 && KingPoints == ChallengerPoints;

    private static bool IsGameWon(int high, int low, PadelRules rules) =>
        rules.TennisCounting
            ? high >= 4 && (!rules.Advantage || high - low >= 2)
            : high >= rules.PointsPerGame;
}
