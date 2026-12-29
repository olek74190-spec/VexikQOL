using System;

namespace QoLPlugin
{
    /// <summary>Log niezależny od Unity; PluginRuntime podpina tu Debug.Log.</summary>
    public static class PluginLog
    {
        public static Action<string>? InfoSink { get; set; }
        public static Action<string>? WarnSink { get; set; }

        public static void Info(string message) => InfoSink?.Invoke("[QoL] " + message);

        public static void Warn(string message) => WarnSink?.Invoke("[QoL] " + message);
    }
}
