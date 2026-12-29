using System;
using QoLPlugin.Abstractions;

namespace QoLPlugin.Mock
{
    /// <summary>
    /// Zaślepka gry: symuluje rundy, rudy, obrażenia i użycie narzędzi.
    /// Przy tym samym ziarnie generuje zawsze tę samą sekwencję zdarzeń.
    /// </summary>
    public sealed class MockGameProvider : IGameDataProvider
    {
        private const float RoundSeconds = 300f;
        private const float BreakSeconds = 10f;
        private const float OreHoldSeconds = 6f;
        private const float OreGapSeconds = 2f;
        private const float ToolIntervalSeconds = 1.5f;
        private const float DamageIntervalSeconds = 12f;
        private const int MaxLevel = 50;

        private static readonly (string Name, long Price, long Xp)[] Ores =
        {
            ("Miedź", 12, 5),
            ("Żelazo", 25, 11),
            ("Srebro", 60, 24),
            ("Złoto", 140, 55),
            ("Diament", 520, 190)
        };

        private readonly Random _random;
        private float _roundLeft = RoundSeconds;
        private float _breakLeft;
        private float _oreTimer;
        private float _toolTimer;
        private float _damageTimer;
        private HeldOre? _heldOre;
        private int _level = 1;
        private long _xp;

        public MockGameProvider(int seed = 1234)
        {
            _random = new Random(seed);
        }

        public event Action<DamageEvent>? DamageTaken;
        public event Action<ToolEvent>? ToolUsed;
        public event Action<StatKind, long>? StatRecorded;

        public string Name => "Mock";

        public LevelProgress Level => new LevelProgress(_level, MaxLevel, _xp);

        public float? RoundSecondsRemaining => _breakLeft > 0f ? null : _roundLeft;

        public HeldOre? HeldOre => _heldOre;

        public long GetXpToNextLevel(int level) => 100L + 25L * level;

        public void Tick(float deltaSeconds)
        {
            if (_breakLeft > 0f)
            {
                _breakLeft -= deltaSeconds;
                if (_breakLeft <= 0f)
                {
                    _roundLeft = RoundSeconds;
                }

                return;
            }

            _roundLeft -= deltaSeconds;
            if (_roundLeft <= 0f)
            {
                EndRound();
                return;
            }

            TickOre(deltaSeconds);
            TickTool(deltaSeconds);
            TickDamage(deltaSeconds);
        }

        private void EndRound()
        {
            _roundLeft = 0f;
            _breakLeft = BreakSeconds;
            _heldOre = null;
            _oreTimer = 0f;
            StatRecorded?.Invoke(StatKind.RoundCompleted, 1);
            if (_random.NextDouble() < 0.6)
            {
                StatRecorded?.Invoke(StatKind.RoundSurvived, 1);
            }
        }

        private void TickOre(float dt)
        {
            _oreTimer += dt;
            if (_heldOre is null)
            {
                if (_oreTimer >= OreGapSeconds)
                {
                    _oreTimer = 0f;
                    var ore = Ores[_random.Next(Ores.Length)];
                    _heldOre = new HeldOre(ore.Name, ore.Price, ore.Xp, RandomHand());
                    StatRecorded?.Invoke(StatKind.OreMined, 1);
                }
            }
            else if (_oreTimer >= OreHoldSeconds)
            {
                _oreTimer = 0f;
                var sold = _heldOre.Value;
                _heldOre = null;
                StatRecorded?.Invoke(StatKind.OreValueSold, sold.Price);
                AddXp(sold.XpValue);
            }
        }

        private void TickTool(float dt)
        {
            _toolTimer += dt;
            if (_toolTimer >= ToolIntervalSeconds)
            {
                _toolTimer = 0f;
                ToolUsed?.Invoke(new ToolEvent(HandSide.Right, 0.4f + 0.6f * (float)_random.NextDouble()));
            }
        }

        private void TickDamage(float dt)
        {
            _damageTimer += dt;
            if (_damageTimer >= DamageIntervalSeconds)
            {
                _damageTimer = 0f;
                DamageTaken?.Invoke(new DamageEvent(
                    0.1f + 0.4f * (float)_random.NextDouble(),
                    360f * (float)_random.NextDouble()));
            }
        }

        private void AddXp(long amount)
        {
            _xp += amount;
            while (_level < MaxLevel && _xp >= GetXpToNextLevel(_level))
            {
                _xp -= GetXpToNextLevel(_level);
                _level++;
            }
        }

        private HandSide RandomHand() => _random.Next(2) == 0 ? HandSide.Left : HandSide.Right;
    }
}
