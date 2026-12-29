namespace QoLPlugin.Abstractions
{
    public enum HandSide
    {
        Left,
        Right
    }

    /// <summary>Ruda trzymana w dłoni.</summary>
    /// <param name="Price">Cena sprzedaży jednej sztuki.</param>
    /// <param name="XpValue">
    /// Ile jedna sztuka wnosi do awansu. Jeśli gra awansuje za walutę, adapter podaje tu cenę.
    /// </param>
    public readonly record struct HeldOre(string Name, long Price, long XpValue, HandSide Hand);

    /// <param name="XpIntoLevel">Punkty zdobyte już w ramach bieżącego poziomu.</param>
    public readonly record struct LevelProgress(int Level, int MaxLevel, long XpIntoLevel);

    /// <param name="Fraction">Utracona część maksymalnego zdrowia, 0..1.</param>
    /// <param name="DirectionDegrees">
    /// Kierunek źródła względem gracza: 0 = przód, 90 = prawo, 180 = tył, 270 = lewo.
    /// Null, gdy nieznany.
    /// </param>
    public readonly record struct DamageEvent(float Fraction, float? DirectionDegrees);

    /// <param name="Strength">Siła interakcji 0..1 (np. mocne uderzenie kilofem = 1).</param>
    public readonly record struct ToolEvent(HandSide Hand, float Strength);

    public enum StatKind
    {
        OreMined,
        OreValueSold,
        RoundCompleted,
        RoundSurvived
    }
}
