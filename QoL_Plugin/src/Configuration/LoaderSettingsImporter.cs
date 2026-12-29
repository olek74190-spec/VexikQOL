using System;
using System.IO;
using System.Text.Json;

namespace QoLPlugin.Configuration
{
    /// <summary>
    /// Wczytuje ustawienia OWO zapisane przez aplikację Quest_Loader_App.
    /// Android 11+ nie pozwala loaderowi pisać do Android/data innej aplikacji, dlatego
    /// wymiana odbywa się przez Android/media/&lt;pakiet&gt;/QoLPlugin/owo.json.
    /// </summary>
    public static class LoaderSettingsImporter
    {
        public const string FolderName = "QoLPlugin";
        private const string FileName = "owo.json";
        private const string DataMarker = "/Android/data/";

        /// <summary>Null, gdy ścieżka nie wygląda na katalog danych Androida (np. edytor na PC).</summary>
        public static string? GetSharedDirectory(string persistentDataPath)
        {
            var path = persistentDataPath.Replace('\\', '/');
            var marker = path.IndexOf(DataMarker, StringComparison.Ordinal);
            if (marker < 0)
            {
                return null;
            }

            var package = path[(marker + DataMarker.Length)..].Split('/')[0];
            return package.Length == 0
                ? null
                : $"{path[..marker]}/Android/media/{package}/{FolderName}";
        }

        /// <returns>True, gdy zaimportowano ustawienia nowsze niż poprzednio.</returns>
        public static bool TryImport(string? sharedDirectory, OwoConfig target)
        {
            if (sharedDirectory == null)
            {
                return false;
            }

            var path = Path.Combine(sharedDirectory, FileName);
            try
            {
                if (!File.Exists(path))
                {
                    return false;
                }

                using var document = JsonDocument.Parse(File.ReadAllText(path));
                var root = document.RootElement;
                var updatedAt = root.GetProperty("updatedAtUnixMs").GetInt64();

                // Bez tego stary plik loadera nadpisywałby przy każdym starcie zmiany z menu Y.
                if (updatedAt <= target.LastImportedAtUnixMs)
                {
                    return false;
                }

                var ip = root.GetProperty("ip").GetString();
                var port = root.GetProperty("port").GetInt32();
                var autoDiscover = root.GetProperty("autoDiscover").GetBoolean();
                if (!OwoConfig.IsValidIp(ip))
                {
                    PluginLog.Warn($"Pomijam {path}: niepoprawny adres '{ip}'.");
                    return false;
                }

                target.Ip = ip!;
                target.Port = port;
                target.AutoDiscover = autoDiscover;
                target.LastImportedAtUnixMs = updatedAt;
                target.Normalize();
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException
                                          or InvalidOperationException or FormatException
                                          or System.Collections.Generic.KeyNotFoundException)
            {
                PluginLog.Warn($"Nie udało się wczytać {path}: {e.Message}");
                return false;
            }
        }
    }
}
