using System;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace QoLPlugin.Configuration
{
    /// <summary>
    /// Trwały obiekt w pliku JSON. Zapis jest opóźniony (suwak nie zapisuje co klatkę)
    /// i atomowy (przerwany zapis nie niszczy poprzedniej wersji).
    /// </summary>
    public sealed class JsonFileStore<T> where T : class, new()
    {
        private const float SaveDelaySeconds = 1f;

        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private readonly string _path;
        private bool _dirty;
        private float _sinceChange;

        public JsonFileStore(string path)
        {
            _path = path;
            Value = Load();
        }

        public T Value { get; }

        /// <summary>Odkłada zapis do chwili, gdy przez sekundę nie będzie zmian.</summary>
        public void MarkDirty()
        {
            _dirty = true;
            _sinceChange = 0f;
        }

        /// <summary>Oznacza zmianę bez odkładania zapisu (dla danych zmieniających się stale).</summary>
        public void MarkDirtyWithoutDelay() => _dirty = true;

        public void Tick(float deltaSeconds)
        {
            _sinceChange += deltaSeconds;
            if (_dirty && _sinceChange >= SaveDelaySeconds)
            {
                Flush();
            }
        }

        public void Flush()
        {
            if (!_dirty)
            {
                return;
            }

            _dirty = false;
            _sinceChange = 0f;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                var temp = _path + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(Value, Options));
                File.Move(temp, _path, overwrite: true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                PluginLog.Warn($"Nie udało się zapisać {_path}: {e.Message}");
            }
        }

        private T Load()
        {
            try
            {
                if (!File.Exists(_path))
                {
                    _dirty = true;
                    return new T();
                }

                return JsonSerializer.Deserialize<T>(File.ReadAllText(_path), Options) ?? new T();
            }
            catch (JsonException e)
            {
                PluginLog.Warn($"Uszkodzony plik {_path} ({e.Message}); używam wartości domyślnych.");
                BackUpCorruptFile();
                _dirty = true;
                return new T();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                PluginLog.Warn($"Nie udało się odczytać {_path}: {e.Message}");
                return new T();
            }
        }

        private void BackUpCorruptFile()
        {
            try
            {
                File.Copy(_path, _path + ".corrupt", overwrite: true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                PluginLog.Warn($"Nie udało się zachować kopii {_path}: {e.Message}");
            }
        }
    }
}
