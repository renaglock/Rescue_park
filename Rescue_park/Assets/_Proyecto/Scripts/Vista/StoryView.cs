using System;
using System.Collections.Generic;
using RescueRanch.Story;
using UnityEngine;

namespace RescueRanch.View
{
    /// Dibuja las capas de la imagen que lleva StoryPlayer y mueve la cámara. Todo cae en píxeles enteros del juego.
    public sealed class StoryView : MonoBehaviour
    {
        private const float PixelsPerUnit = 16f;

        [SerializeField] private ArtLibrary _art;
        [SerializeField] private Transform _camera;

        private readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();
        private readonly List<Sprite[]> _frames = new List<Sprite[]>();
        private StoryPanel _panel;

        /// Muestra la imagen como se ve a los seconds de haber empezado.
        public void Show(StoryPanel panel, float seconds)
        {
            if (panel == null) throw new ArgumentNullException(nameof(panel));
            if (panel != _panel) Load(panel);
            var camera = panel.CameraAt(seconds);
            _camera.position = new Vector3(camera.x / PixelsPerUnit, camera.y / PixelsPerUnit, _camera.position.z);
            for (var i = 0; i < panel.layers.Length; i++)
            {
                var layer = panel.layers[i];
                _renderers[i].sprite = _frames[i][layer.FrameAt(seconds, _frames[i].Length)];
                var position = layer.PositionAt(seconds, camera);
                _renderers[i].transform.localPosition = new Vector3(position.x / PixelsPerUnit, position.y / PixelsPerUnit);
            }
        }

        private void Load(StoryPanel panel)
        {
            _panel = panel;
            _frames.Clear();
            foreach (var layer in panel.layers)
                _frames.Add(layer.fps > 0f ? _art.Sequence(layer.sheet, layer.frame) : new[] { _art.Get(layer.sheet, layer.frame) });
            while (_renderers.Count < panel.layers.Length)
            {
                var renderer = new GameObject($"Capa {_renderers.Count}").AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(transform, false);
                renderer.sortingOrder = _renderers.Count;
                _renderers.Add(renderer);
            }

            for (var i = 0; i < _renderers.Count; i++) _renderers[i].enabled = i < panel.layers.Length;
        }
    }
}
