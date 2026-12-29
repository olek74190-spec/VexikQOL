using System;
namespace QoLPlugin.Abstractions;

/// <summary>Na głównym wątku przyjmuje dane z adaptera. Brak danych nie uruchamia symulacji.</summary>
public sealed class GameEvents : IGameDataProvider
{
    private Func<int, long>? _levelCost;
    public string Name { get; private set; } = "XR • brak adaptera gry";
    public LevelProgress Level { get; private set; }
    public float? RoundSecondsRemaining { get; private set; }
    public HeldOre? HeldOre { get; private set; }
    public event Action<DamageEvent>? DamageTaken;
    public event Action<ToolEvent>? ToolUsed;
    public event Action<StatKind, long>? StatRecorded;

    public void Bind(string name, Func<int, long> levelCost)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException(nameof(name));
        _levelCost = levelCost ?? throw new ArgumentNullException(nameof(levelCost));
        Name = name;
    }

    public void UpdateSnapshot(LevelProgress level, float? remainingSeconds, HeldOre? ore)
    {
        if (_levelCost == null) throw new InvalidOperationException("Brak adaptera gry");
        Level = level;
        HeldOre = ore;
        RoundSecondsRemaining = remainingSeconds;
    }

    public long GetXpToNextLevel(int level) =>
        (_levelCost ?? throw new InvalidOperationException("Brak krzywej XP"))(level);
    public void Damage(DamageEvent damage) => DamageTaken?.Invoke(damage);
    public void Tool(ToolEvent tool) => ToolUsed?.Invoke(tool);
    public void Record(StatKind kind, long amount) => StatRecorded?.Invoke(kind, amount);
    public void Tick(float deltaSeconds) { }
}
