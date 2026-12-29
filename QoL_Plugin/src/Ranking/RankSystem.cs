using System;
using System.Collections.Generic;
using QoLPlugin.Abstractions;
using QoLPlugin.Configuration;

namespace QoLPlugin.Ranking
{
    /// <summary>Zlicza statystyki z gry i wylicza z nich lokalną rangę (Silver -> Sunstone).</summary>
    public sealed class RankSystem : IDisposable
    {
        private readonly IGameDataProvider _provider;
        private readonly PluginConfig _config;
        private readonly JsonFileStore<LocalStats> _store;

        public RankSystem(IGameDataProvider provider, PluginConfig config, JsonFileStore<LocalStats> store)
        {
            _provider = provider;
            _config = config;
            _store = store;
            Status = Evaluate(store.Value, config.Ranks);
            _provider.StatRecorded += OnStatRecorded;
        }

        public RankStatus Status { get; private set; }

        public void Dispose() => _provider.StatRecorded -= OnStatRecorded;

        public static RankStatus Evaluate(LocalStats stats, RankConfig config)
        {
            var w = config.Weights;
            var raw = stats.OresMined * w.OreMined
                      + stats.OreValueSold * w.OreValueSold
                      + stats.RoundsCompleted * w.RoundCompleted
                      + stats.RoundsSurvived * w.RoundSurvived;
            var points = (long)Math.Clamp(raw, 0d, 1e15);

            IReadOnlyList<RankTier> tiers = config.Tiers;
            var index = 0;
            while (index + 1 < tiers.Count && points >= tiers[index + 1].RequiredPoints)
            {
                index++;
            }

            var current = tiers[index];
            if (index + 1 == tiers.Count)
            {
                return new RankStatus(current, null, points, 1f);
            }

            var next = tiers[index + 1];
            var span = next.RequiredPoints - current.RequiredPoints;
            return new RankStatus(current, next, points, (float)(points - current.RequiredPoints) / span);
        }

        private void OnStatRecorded(StatKind kind, long amount)
        {
            if (!_config.Features.Ranks || amount <= 0)
            {
                return;
            }

            var stats = _store.Value;
            switch (kind)
            {
                case StatKind.OreMined:
                    stats.OresMined += amount;
                    break;
                case StatKind.OreValueSold:
                    stats.OreValueSold += amount;
                    break;
                case StatKind.RoundCompleted:
                    stats.RoundsCompleted += amount;
                    break;
                case StatKind.RoundSurvived:
                    stats.RoundsSurvived += amount;
                    break;
                default:
                    return;
            }

            _store.MarkDirtyWithoutDelay();

            var previous = Status.Current;
            Status = Evaluate(stats, _config.Ranks);
            if (!ReferenceEquals(previous, Status.Current))
            {
                PluginLog.Info($"Nowa ranga: {Status.Current.Name}");
            }
        }
    }
}
