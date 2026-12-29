using System;
using System.Collections.Generic;
using QoLPlugin.Configuration;
using UnityEngine;
using Object = UnityEngine.Object;

namespace QoLPlugin.Comfort
{
    /// <summary>
    /// Ukrywa lokalnie cząsteczki krwi/gore, rozpoznając je po nazwie obiektu, rodzica lub materiału.
    /// Wyłącza tylko renderer, więc logika gry działa bez zmian, a efekt można przywrócić.
    /// </summary>
    internal sealed class GoreFilter
    {
        private const float ScanIntervalSeconds = 0.5f;

        private readonly PluginConfig _config;
        private readonly HashSet<ParticleSystemRenderer> _hidden = new();
        private float _untilScan;

        public GoreFilter(PluginConfig config)
        {
            _config = config;
        }

        public void Tick(float deltaSeconds)
        {
            if (!_config.Features.HideGore)
            {
                Restore();
                return;
            }

            _untilScan -= deltaSeconds;
            if (_untilScan <= 0f)
            {
                _untilScan = ScanIntervalSeconds;
                Scan();
            }
        }

        public void Restore()
        {
            foreach (var renderer in _hidden)
            {
                if (renderer != null)
                {
                    renderer.enabled = true;
                }
            }

            _hidden.Clear();
            _untilScan = 0f;
        }

        private void Scan()
        {
            _hidden.RemoveWhere(r => r == null);

            // Nieaktywne też: efekty z puli zostaną ukryte, zanim pojawią się pierwszy raz.
            foreach (var renderer in Object.FindObjectsOfType<ParticleSystemRenderer>(true))
            {
                // Gra może ponownie włączyć renderer przy kolejnym użyciu efektu z puli.
                if (renderer.enabled && (_hidden.Contains(renderer) || IsGore(renderer)))
                {
                    renderer.enabled = false;
                    _hidden.Add(renderer);
                }
            }
        }

        private bool IsGore(ParticleSystemRenderer renderer)
        {
            if (Matches(renderer.name))
            {
                return true;
            }

            var parent = renderer.transform.parent;
            if (parent != null && Matches(parent.name))
            {
                return true;
            }

            var material = renderer.sharedMaterial;
            return material != null && Matches(material.name);
        }

        private bool Matches(string name)
        {
            foreach (var keyword in _config.Comfort.GoreKeywords)
            {
                if (name.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
