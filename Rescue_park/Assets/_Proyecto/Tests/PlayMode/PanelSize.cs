using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.UI;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RescueRanch.Tests
{
    /// Dibuja los paneles de la UI en texturas de un tamaño dado, como si la pantalla midiera eso. PanelSettings es un asset: Dispose
    /// lo devuelve como estaba (y se puede llamar dos veces).
    public sealed class PanelSize : IDisposable
    {
        private readonly List<(PanelSettings settings, RenderTexture target, bool clear, Color color)> _before = new List<(PanelSettings, RenderTexture, bool, Color)>();

        private readonly ControlScheme _scheme = ControlHints.Current;

        /// Del tamaño de un teléfono se ve como en el teléfono: con los controles del dedo.
        public PanelSize(int width, int height)
        {
            if (ScreenLayout.IsMobile(width, height, false)) ControlHints.Current = ControlScheme.Touch;
            var all = Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None).Select(d => d.panelSettings).Where(s => s != null).Distinct();
            foreach (var settings in all.OrderBy(s => s.sortingOrder))
            {
                _before.Add((settings, settings.targetTexture, settings.clearColor, settings.colorClearValue));
                settings.targetTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                settings.clearColor = true;
                settings.colorClearValue = Color.clear;
            }
        }

        /// Lo que se ve de cada panel, de atrás hacia adelante.
        public IEnumerable<RenderTexture> Textures => _before.Select(b => b.settings.targetTexture);

        public void Dispose()
        {
            if (_before.Count == 0) return;
            foreach (var (settings, target, clear, color) in _before)
            {
                Object.Destroy(settings.targetTexture);
                (settings.targetTexture, settings.clearColor, settings.colorClearValue) = (target, clear, color);
            }

            _before.Clear();
            ControlHints.Current = _scheme;
        }
    }
}
