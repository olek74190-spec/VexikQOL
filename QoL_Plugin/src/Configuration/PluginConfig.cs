using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using QoLPlugin.Ranking;

namespace QoLPlugin.Configuration
{
    /// <summary>Zawartość config.json.</summary>
    public sealed class PluginConfig
    {
        public FeatureConfig Features { get; set; } = new();
        public LayoutConfig Layout { get; set; } = new();
        public OwoConfig Owo { get; set; } = new();
        public ComfortConfig Comfort { get; set; } = new();
        public RankConfig Ranks { get; set; } = new();

        /// <summary>Naprawia wartości spoza zakresu; plik może być edytowany ręcznie.</summary>
        public void Normalize()
        {
            // JSON może zawierać jawne null, mimo że typy są nienullowalne.
            Features ??= new FeatureConfig();
            Layout ??= new LayoutConfig();
            Owo ??= new OwoConfig();
            Comfort ??= new ComfortConfig();
            Ranks ??= new RankConfig();

            Layout.Normalize();
            Owo.Normalize();
            Comfort.Normalize();
            Ranks.Normalize();
        }
    }

    public sealed class FeatureConfig
    {
        public bool WristClock { get; set; } = true;
        public bool OreCalculator { get; set; } = true;
        public bool Ranks { get; set; } = true;

        /// <summary>Domyślnie wyłączone: OWO to elektrostymulacja, gracz włącza ją świadomie.</summary>
        public bool OwoHaptics { get; set; }

        public bool HideGore { get; set; }
    }

    public sealed class LayoutConfig
    {
        public const float MinScale = 0.5f;
        public const float MaxScale = 2f;
        public const float MaxOffset = 0.3f;

        public float UiScale { get; set; } = 1f;

        /// <summary>Przesunięcie menu względem lewego kontrolera, w metrach.</summary>
        public float OffsetX { get; set; }
        public float OffsetY { get; set; }
        public float OffsetZ { get; set; }

        public void Reset()
        {
            UiScale = 1f;
            OffsetX = OffsetY = OffsetZ = 0f;
        }

        internal void Normalize()
        {
            UiScale = Math.Clamp(UiScale, MinScale, MaxScale);
            OffsetX = Math.Clamp(OffsetX, -MaxOffset, MaxOffset);
            OffsetY = Math.Clamp(OffsetY, -MaxOffset, MaxOffset);
            OffsetZ = Math.Clamp(OffsetZ, -MaxOffset, MaxOffset);
        }
    }

    public sealed class OwoConfig
    {
        public const string DefaultIp = "192.168.1.100";
        public const int DefaultPort = 54020;

        /// <summary>True = szukaj aplikacji OWO rozgłoszeniowo, ignorując <see cref="Ip"/>.</summary>
        public bool AutoDiscover { get; set; }

        public string Ip { get; set; } = DefaultIp;
        public int Port { get; set; } = DefaultPort;

        /// <summary>Globalny limit siły 0..100.</summary>
        public int StrengthPercent { get; set; } = 30;

        /// <summary>Znacznik ostatnio wczytanych ustawień z aplikacji loadera.</summary>
        public long LastImportedAtUnixMs { get; set; }

        // Adres jest wyliczany z Ip i AutoDiscover. IPv4 nie udostępnia właściwości ScopeId.
        [System.Text.Json.Serialization.JsonIgnore]
        public IPAddress TargetAddress => AutoDiscover ? IPAddress.Broadcast : IPAddress.Parse(Ip);

        public int GetOctet(int index) => IPAddress.Parse(Ip).GetAddressBytes()[index];

        public void SetOctet(int index, int value)
        {
            var bytes = IPAddress.Parse(Ip).GetAddressBytes();
            bytes[index] = (byte)Math.Clamp(value, 0, 255);
            Ip = new IPAddress(bytes).ToString();
        }

        /// <summary>Tylko pełny zapis a.b.c.d (IPAddress.TryParse przyjmuje też np. "1").</summary>
        public static bool IsValidIp(string? text) =>
            text != null
            && text.Split('.').Length == 4
            && IPAddress.TryParse(text, out var address)
            && address.AddressFamily == AddressFamily.InterNetwork;

        internal void Normalize()
        {
            Ip = Ip?.Trim() ?? DefaultIp;
            if (!IsValidIp(Ip))
            {
                PluginLog.Warn($"Niepoprawny adres OWO '{Ip}', przywracam {DefaultIp}.");
                Ip = DefaultIp;
            }

            if (Port is < 1 or > 65535)
            {
                Port = DefaultPort;
            }

            StrengthPercent = Math.Clamp(StrengthPercent, 0, 100);
        }
    }

    public sealed class ComfortConfig
    {
        /// <summary>Fragmenty nazw obiektów/materiałów uznawanych za gore (bez rozróżniania wielkości liter).</summary>
        public List<string> GoreKeywords { get; set; } = DefaultKeywords();

        internal void Normalize()
        {
            // Pusty fragment pasowałby do każdej nazwy i ukrył wszystkie cząsteczki w grze.
            GoreKeywords = (GoreKeywords ?? DefaultKeywords())
                .Where(k => !string.IsNullOrWhiteSpace(k))
                .Select(k => k.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static List<string> DefaultKeywords() =>
            new() { "blood", "gore", "gib", "splatter", "bleed" };
    }

    public sealed class RankConfig
    {
        public List<RankTier> Tiers { get; set; } = DefaultTiers();
        public RankWeights Weights { get; set; } = new();

        internal void Normalize()
        {
            Weights ??= new RankWeights();

            var valid = Tiers is { Count: > 0 }
                && Tiers.All(t => t != null && !string.IsNullOrWhiteSpace(t.Name))
                && Tiers[0].RequiredPoints == 0
                && Tiers.Zip(Tiers.Skip(1), (a, b) => a.RequiredPoints < b.RequiredPoints).All(ok => ok);
            if (!valid)
            {
                PluginLog.Warn("Niepoprawna lista rang (wymagane rosnące progi od 0), przywracam domyślną.");
                Tiers = DefaultTiers();
            }
        }

        private static List<RankTier> DefaultTiers() => new()
        {
            new RankTier { Name = "Silver", RequiredPoints = 0 },
            new RankTier { Name = "Gold", RequiredPoints = 1_000 },
            new RankTier { Name = "Platinum", RequiredPoints = 3_500 },
            new RankTier { Name = "Emerald", RequiredPoints = 8_000 },
            new RankTier { Name = "Ruby", RequiredPoints = 16_000 },
            new RankTier { Name = "Diamond", RequiredPoints = 30_000 },
            new RankTier { Name = "Sunstone", RequiredPoints = 60_000 }
        };
    }
}
