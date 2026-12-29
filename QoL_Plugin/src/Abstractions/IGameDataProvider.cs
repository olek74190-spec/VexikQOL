using System;

namespace QoLPlugin.Abstractions
{
    /// <summary>
    /// Jedyny punkt styku wtyczki z konkretną grą. Reszta kodu nie wie, skąd pochodzą dane.
    /// Podłączenie gry = nowa klasa implementująca ten interfejs zamiast MockGameProvider.
    /// Wszystkie składowe są odczytywane, a zdarzenia zgłaszane, na głównym wątku Unity.
    /// </summary>
    public interface IGameDataProvider
    {
        string Name { get; }

        LevelProgress Level { get; }

        /// <summary>Sekundy do końca rundy; null poza rundą.</summary>
        float? RoundSecondsRemaining { get; }

        /// <summary>Ruda w dłoni; null, gdy gracz żadnej nie trzyma.</summary>
        HeldOre? HeldOre { get; }

        /// <summary>Koszt przejścia z poziomu <paramref name="level"/> na następny.</summary>
        long GetXpToNextLevel(int level);

        event Action<DamageEvent>? DamageTaken;
        event Action<ToolEvent>? ToolUsed;
        event Action<StatKind, long>? StatRecorded;

        /// <summary>Wywoływane raz na klatkę przed funkcjami wtyczki.</summary>
        void Tick(float deltaSeconds);
    }
}
