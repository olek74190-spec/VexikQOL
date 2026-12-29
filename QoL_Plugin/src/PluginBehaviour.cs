using System.IO;
using QoLPlugin.Abstractions;
using QoLPlugin.Configuration;
using QoLPlugin.Mock;
using QoLPlugin.Vr;
using UnityEngine;

namespace QoLPlugin
{
    /// <summary>Punkt wejścia dla loadera wtyczek.</summary>
    public static class PluginEntry
    {
        /// <summary>
        /// Tworzy runtime z domyślnymi ścieżkami. Loader sam wywołuje Tick, Flush i Dispose;
        /// tej drogi należy używać w grach IL2CPP bez rejestrowania własnych MonoBehaviour.
        /// </summary>
        /// <param name="provider">Adapter gry; null = MockGameProvider.</param>
        /// <param name="rig">Null = UnityXrRig.</param>
        public static PluginRuntime CreateRuntime(IGameDataProvider? provider = null, IVrRig? rig = null)
        {
            PluginLog.InfoSink ??= message => Debug.Log(message);
            PluginLog.WarnSink ??= message => Debug.LogWarning(message);

            var root = Application.persistentDataPath;
            return new PluginRuntime(
                provider ?? new MockGameProvider(),
                rig ?? new UnityXrRig(),
                Path.Combine(root, LoaderSettingsImporter.FolderName),
                LoaderSettingsImporter.GetSharedDirectory(root));
        }

        /// <summary>Wariant dla gier Mono: tworzy obiekt, który sam napędza wtyczkę.</summary>
        public static PluginBehaviour Attach(IGameDataProvider? provider = null, IVrRig? rig = null)
        {
            var host = new GameObject("QoL Plugin");
            Object.DontDestroyOnLoad(host);
            var behaviour = host.AddComponent<PluginBehaviour>();
            behaviour.Initialize(CreateRuntime(provider, rig));
            return behaviour;
        }
    }

    /// <summary>Przekazuje zdarzenia Unity do <see cref="PluginRuntime"/>.</summary>
    public sealed class PluginBehaviour : MonoBehaviour
    {
        private PluginRuntime? _runtime;

        internal void Initialize(PluginRuntime runtime) => _runtime = runtime;

        private void LateUpdate() => _runtime?.Tick(Time.unscaledDeltaTime);

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _runtime?.Flush();
            }
        }

        private void OnDestroy()
        {
            _runtime?.Dispose();
            _runtime = null;
        }
    }
}
