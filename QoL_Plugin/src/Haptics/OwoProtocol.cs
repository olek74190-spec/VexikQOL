using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace QoLPlugin.Haptics
{
    /// <summary>Numery mięśni zgodne z oficjalnym SDK OWO.</summary>
    public enum OwoMuscle
    {
        PectoralRight = 0,
        PectoralLeft = 1,
        AbdominalRight = 2,
        AbdominalLeft = 3,
        ArmRight = 4,
        ArmLeft = 5,
        DorsalRight = 6,
        DorsalLeft = 7,
        LumbarRight = 8,
        LumbarLeft = 9
    }

    /// <param name="FrequencyHz">1..100</param>
    /// <param name="DurationSeconds">0.1..20, rozdzielczość 0.1 s</param>
    /// <param name="IntensityPercent">0..100</param>
    public sealed record OwoSensation(
        string Name,
        int FrequencyHz,
        float DurationSeconds,
        int IntensityPercent,
        IReadOnlyList<OwoMuscle> Muscles,
        float RampUpSeconds = 0f,
        float RampDownSeconds = 0f);

    /// <summary>
    /// Tekstowy protokół aplikacji OWO (ASCII przez UDP), zgodny z SDK OWO 2.4.2 (licencja MIT):
    ///   gra -> "ping", app -> "okay", gra -> "{id}*AUTH*{odczucia}", app -> "pong",
    ///   gra -> "{id}*SENSATION*{odczucie}", gra -> "{id}*STOP", app -> "OWO_Close".
    /// </summary>
    public static class OwoProtocol
    {
        public const string Ping = "ping";
        public const string AppAvailable = "okay";
        public const string Connected = "pong";
        public const string AppClosed = "OWO_Close";

        // "0" oznacza grę bez zarejestrowanego identyfikatora i bez predefiniowanych odczuć.
        private const string GameId = "0";

        public const string Auth = GameId + "*AUTH*";
        public const string Stop = GameId + "*STOP";

        public static string Sensation(OwoSensation s) => $"{GameId}*SENSATION*{Encode(s)}";

        /// <summary>Format: Hz,czas*10,siła,narastanie_ms,opadanie_ms,przerwa*10,nazwa|mięsień%siła,...</summary>
        public static string Encode(OwoSensation s)
        {
            if (s.Muscles.Count == 0)
            {
                throw new ArgumentException("Odczucie wymaga co najmniej jednego mięśnia.", nameof(s));
            }

            var fields = string.Join(",",
                Int(Math.Clamp(s.FrequencyHz, 1, 100)),
                Int(Tenths(Math.Clamp(s.DurationSeconds, 0.1f, 20f))),
                Int(Math.Clamp(s.IntensityPercent, 0, 100)),
                Int(Tenths(Math.Clamp(s.RampUpSeconds, 0f, 2f)) * 100),
                Int(Tenths(Math.Clamp(s.RampDownSeconds, 0f, 2f)) * 100),
                "0",
                Sanitize(s.Name));
            return fields + "|" + string.Join(",", s.Muscles.Select(m => Int((int)m) + "%100"));
        }

        private static int Tenths(float seconds) => (int)MathF.Round(seconds * 10f);

        private static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);

        /// <summary>Usuwa z nazwy znaki będące separatorami protokołu.</summary>
        private static string Sanitize(string name) =>
            new(name.Where(c => c < 128 && (char.IsLetterOrDigit(c) || c is ' ' or '_' or '-')).ToArray());
    }
}
