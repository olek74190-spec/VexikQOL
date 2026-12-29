using System;
using System.Net;
using QoLPlugin.Abstractions;
using QoLPlugin.Configuration;

namespace QoLPlugin.Haptics
{
    /// <summary>Zamienia zdarzenia gry na odczucia OWO i pilnuje zgodności połączenia z konfiguracją.</summary>
    public sealed class HapticsController : IDisposable
    {
        private const float ReconnectDelaySeconds = 1f;
        private const float MinToolIntervalSeconds = 0.15f;

        private static readonly OwoMuscle[] AllMuscles = (OwoMuscle[])Enum.GetValues(typeof(OwoMuscle));

        private static readonly OwoMuscle[] Front =
        {
            OwoMuscle.PectoralRight, OwoMuscle.PectoralLeft, OwoMuscle.AbdominalRight, OwoMuscle.AbdominalLeft
        };

        private static readonly OwoMuscle[] Right =
        {
            OwoMuscle.ArmRight, OwoMuscle.PectoralRight, OwoMuscle.DorsalRight
        };

        private static readonly OwoMuscle[] Back =
        {
            OwoMuscle.DorsalRight, OwoMuscle.DorsalLeft, OwoMuscle.LumbarRight, OwoMuscle.LumbarLeft
        };

        private static readonly OwoMuscle[] Left =
        {
            OwoMuscle.ArmLeft, OwoMuscle.PectoralLeft, OwoMuscle.DorsalLeft
        };

        private readonly IGameDataProvider _provider;
        private readonly PluginConfig _config;
        private readonly OwoUdpClient _client = new();

        private (IPAddress Address, int Port)? _active;
        private (IPAddress Address, int Port)? _pending;
        private float _pendingFor;
        private double _now;
        private double _damageEndsAt;
        private double _nextToolAt;

        public HapticsController(IGameDataProvider provider, PluginConfig config)
        {
            _provider = provider;
            _config = config;
            _provider.DamageTaken += OnDamage;
            _provider.ToolUsed += OnTool;
        }

        public OwoConnectionState State => _client.State;

        public void Dispose()
        {
            _provider.DamageTaken -= OnDamage;
            _provider.ToolUsed -= OnTool;
            _client.Dispose();
        }

        public void Tick(float deltaSeconds)
        {
            _now += deltaSeconds;

            if (!_config.Features.OwoHaptics)
            {
                if (_active != null)
                {
                    _client.Stop();
                    _active = null;
                }

                _pending = null;
                return;
            }

            var desired = (_config.Owo.TargetAddress, _config.Owo.Port);
            // IPAddress.Parse tworzy obiekt przy odczycie. Porównujemy wartości adresu i portu.
            if (_active is { } active && active.Equals(desired))
            {
                _pending = null;
                return;
            }

            // Podczas przestawiania adresu w menu czekamy, aż wartość się ustabilizuje.
            if (_pending is not { } pending || !pending.Equals(desired))
            {
                _pending = desired;
                _pendingFor = 0f;
            }

            _pendingFor += deltaSeconds;
            if (_active == null || _pendingFor >= ReconnectDelaySeconds)
            {
                Connect(desired);
            }
        }

        /// <summary>Ponawia łączenie, np. po ponownym uruchomieniu aplikacji OWO.</summary>
        public void Reconnect()
        {
            if (_config.Features.OwoHaptics)
            {
                Connect((_config.Owo.TargetAddress, _config.Owo.Port));
            }
        }

        public bool SendTest() => Send("Test", 60, 0.3f, 1f, new[] { OwoMuscle.ArmRight, OwoMuscle.ArmLeft });

        public static OwoMuscle[] MusclesForDirection(float? degrees)
        {
            if (degrees is not { } value || !float.IsFinite(value))
            {
                return AllMuscles;
            }

            var angle = (value % 360f + 360f) % 360f;
            return angle switch
            {
                < 45f or >= 315f => Front,
                < 135f => Right,
                < 225f => Back,
                _ => Left
            };
        }

        private void Connect((IPAddress Address, int Port) endpoint)
        {
            _client.Start(endpoint.Address, endpoint.Port);
            _active = endpoint;
            _pending = null;
        }

        private void OnDamage(DamageEvent damage)
        {
            const float duration = 0.4f;
            // Nawet drobne obrażenia mają być wyczuwalne, stąd próg 0.3.
            var strength = 0.3f + 0.7f * Math.Clamp(damage.Fraction * 2f, 0f, 1f);
            if (Send("Damage", 80, duration, strength, MusclesForDirection(damage.DirectionDegrees)))
            {
                _damageEndsAt = _now + duration;
            }
        }

        private void OnTool(ToolEvent tool)
        {
            // Nowe odczucie przerywa trwające, więc narzędzie nie może zagłuszyć obrażeń.
            if (_now < _nextToolAt || _now < _damageEndsAt)
            {
                return;
            }

            _nextToolAt = _now + MinToolIntervalSeconds;
            var arm = tool.Hand == HandSide.Right ? OwoMuscle.ArmRight : OwoMuscle.ArmLeft;
            Send("Tool", 50, 0.1f, 0.6f * Math.Clamp(tool.Strength, 0f, 1f), new[] { arm });
        }

        private bool Send(string name, int frequency, float duration, float strength, OwoMuscle[] muscles)
        {
            if (!_config.Features.OwoHaptics || !float.IsFinite(strength))
            {
                return false;
            }

            var intensity = (int)MathF.Round(strength * _config.Owo.StrengthPercent);
            return intensity > 0
                   && _client.Send(new OwoSensation(name, frequency, duration, intensity, muscles));
        }
    }
}
