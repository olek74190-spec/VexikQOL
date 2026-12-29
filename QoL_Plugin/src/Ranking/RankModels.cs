namespace QoLPlugin.Ranking
{
    public sealed class RankTier
    {
        public string Name { get; set; } = "";
        public long RequiredPoints { get; set; }
    }

    /// <summary>Punkty rankingowe przyznawane za jednostkę każdej statystyki.</summary>
    public sealed class RankWeights
    {
        public double OreMined { get; set; } = 2;
        public double OreValueSold { get; set; } = 0.05;
        public double RoundCompleted { get; set; } = 25;
        public double RoundSurvived { get; set; } = 50;
    }

    /// <summary>Zawartość progress.json. Ranga jest zawsze wyliczana, nigdy zapisywana.</summary>
    public sealed class LocalStats
    {
        public long OresMined { get; set; }
        public long OreValueSold { get; set; }
        public long RoundsCompleted { get; set; }
        public long RoundsSurvived { get; set; }
    }

    /// <param name="Next">Null na najwyższej randze.</param>
    /// <param name="Fraction">Postęp do następnej rangi, 0..1.</param>
    public readonly record struct RankStatus(RankTier Current, RankTier? Next, long Points, float Fraction)
    {
        public long PointsToNext => Next == null ? 0 : Next.RequiredPoints - Points;
    }
}
