using System;
using System.IO;
using MelonLoader;
using MelonLoader.Utils;
using QoLPlugin.Abstractions;
using QoLPlugin.Configuration;
using QoLPlugin.Vr;
using UnityEngine;

[assembly: MelonInfo(typeof(QoLPlugin.QoLMod), "VexikQOL", "0.2.0", "olek74190-spec")]

namespace QoLPlugin;

public sealed class QoLMod : MelonMod
{
    private PluginRuntime? _runtime;
    private bool _canStart;
    public static GameEvents? Events { get; private set; }

    public override void OnInitializeMelon()
    {
        PluginLog.InfoSink = message => LoggerInstance.Msg(message);
        PluginLog.WarnSink = message => LoggerInstance.Warning(message);
        Events = new GameEvents();
        _canStart = true;
        PluginLog.Info("MelonMod 0.2.0 załadowany. Oczekiwanie na pierwszą klatkę Unity.");
    }

    public override void OnUpdate()
    {
        if (_canStart)
        {
            _canStart = false;
            try
            {
                var folder = Path.Combine(MelonEnvironment.UserDataDirectory, LoaderSettingsImporter.FolderName);
                Directory.CreateDirectory(folder);
                _runtime = new PluginRuntime(Events!, new UnityXrRig(), folder, folder);
                PluginLog.Info("Gotowy interfejs XR. Do statystyk i zdarzeń potrzebny jest adapter gry.");
            }
            catch (Exception ex)
            {
                PluginLog.Warn($"Błąd inicjalizacji HUD: {ex}");
                return;
            }
        }
        _runtime?.Tick(Time.unscaledDeltaTime);
    }

    public override void OnApplicationQuit() => _runtime?.Flush();

    public override void OnDeinitializeMelon()
    {
        _canStart = false;
        _runtime?.Dispose();
        _runtime = null;
        Events = null;
        PluginLog.InfoSink = null;
        PluginLog.WarnSink = null;
    }
}
