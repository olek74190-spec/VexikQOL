using System;
using System.IO;
using QoLPlugin.Abstractions;
using QoLPlugin.Comfort;
using QoLPlugin.Configuration;
using QoLPlugin.Haptics;
using QoLPlugin.Ranking;
using QoLPlugin.UI;
using QoLPlugin.Vr;

namespace QoLPlugin
{
    /// <summary>
    /// Składa wszystkie funkcje wtyczki. Zwykła klasa (nie MonoBehaviour), więc może ją napędzać
    /// zarówno <see cref="PluginBehaviour"/>, jak i zdarzenia dowolnego loadera wtyczek.
    /// </summary>
    public sealed class PluginRuntime : IDisposable
    {
        private const int MaxFailures = 5;

        private readonly IGameDataProvider _provider;
        private readonly IVrRig _rig;
        private readonly JsonFileStore<PluginConfig> _config;
        private readonly JsonFileStore<LocalStats> _stats;
        private readonly RankSystem _ranks;
        private readonly HapticsController _haptics;
        private readonly GoreFilter _goreFilter;
        private readonly ConfigMenu _menu;
        private readonly WristClock _clock;
        private readonly OrePanel _orePanel;
        private readonly Feature[] _features;
        private readonly MenuButton _button = new();

        /// <param name="dataDirectory">Katalog na config.json i progress.json.</param>
        /// <param name="sharedDirectory">Katalog wymiany z aplikacją loadera lub null.</param>
        public PluginRuntime(
            IGameDataProvider provider, IVrRig rig, string dataDirectory, string? sharedDirectory)
        {
            _provider = provider;
            _rig = rig;

            _config = new JsonFileStore<PluginConfig>(Path.Combine(dataDirectory, "config.json"));
            _config.Value.Normalize();
            if (LoaderSettingsImporter.TryImport(sharedDirectory, _config.Value.Owo))
            {
                PluginLog.Info("Wczytano ustawienia OWO z aplikacji loadera.");
                _config.MarkDirty();
            }

            _stats = new JsonFileStore<LocalStats>(Path.Combine(dataDirectory, "progress.json"));
            _ranks = new RankSystem(provider, _config.Value, _stats);
            _haptics = new HapticsController(provider, _config.Value);
            _goreFilter = new GoreFilter(_config.Value);
            _menu = new ConfigMenu(rig, provider, _config, _ranks, _haptics);
            _clock = new WristClock(rig, provider, _config.Value);
            _orePanel = new OrePanel(rig, provider, _config.Value);

            _features = new[]
            {
                new Feature("dane gry", _provider.Tick),
                new Feature("haptyka", _haptics.Tick),
                new Feature("filtr gore", _goreFilter.Tick),
                new Feature("menu", TickMenu),
                new Feature("zegar", _clock.Tick),
                new Feature("kalkulator rud", _orePanel.Tick),
                new Feature("zapis konfiguracji", _config.Tick),
                new Feature("zapis postępu", _stats.Tick)
            };

            PluginLog.Info($"Start, źródło danych: {provider.Name}, katalog: {dataDirectory}");
        }

        /// <summary>
        /// Wywoływać raz na klatkę w LateUpdate, by panele podążały za bieżącą pozycją dłoni.
        /// </summary>
        public void Tick(float deltaSeconds)
        {
            foreach (var feature in _features)
            {
                feature.Tick(deltaSeconds);
            }
        }

        /// <summary>
        /// Natychmiastowy zapis. Android może zabić aplikację w tle bez ostrzeżenia,
        /// więc trzeba go wywołać przy wstrzymaniu gry.
        /// </summary>
        public void Flush()
        {
            _config.Flush();
            _stats.Flush();
        }

        public void Dispose()
        {
            Flush();
            _ranks.Dispose();
            _haptics.Dispose();
            _goreFilter.Restore();
            _menu.Destroy();
            _clock.Destroy();
            _orePanel.Destroy();
        }

        private void TickMenu(float deltaSeconds)
        {
            if (_button.Read(_rig.IsMenuButtonPressed))
            {
                _menu.Toggle();
                PluginLog.Info(_menu.Visible ? "Y: menu otwarte" : "Y: menu zamknięte");
            }

            _menu.Tick(deltaSeconds);
        }

        /// <summary>Izoluje błędy: wadliwa funkcja jest wyłączana, zamiast psuć grę i resztę wtyczki.</summary>
        private sealed class Feature
        {
            private readonly string _name;
            private readonly Action<float> _tick;
            private int _failures;

            public Feature(string name, Action<float> tick)
            {
                _name = name;
                _tick = tick;
            }

            public void Tick(float deltaSeconds)
            {
                if (_failures >= MaxFailures)
                {
                    return;
                }

                try
                {
                    _tick(deltaSeconds);
                    _failures = 0;
                }
                catch (Exception e)
                {
                    _failures++;
                    PluginLog.Warn($"Błąd funkcji '{_name}' ({_failures}/{MaxFailures}): {e}");
                    if (_failures == MaxFailures)
                    {
                        PluginLog.Warn($"Funkcja '{_name}' została wyłączona do restartu gry.");
                    }
                }
            }
        }
    }
}
