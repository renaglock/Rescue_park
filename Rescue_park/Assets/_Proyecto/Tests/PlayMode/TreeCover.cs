using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.View;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RescueRanch.Tests
{
    /// Cuánto de un dibujo queda detrás de los árboles, contando píxel por píxel los que de verdad se pintan.
    public sealed class TreeCover : IDisposable
    {
        private const float Solid = 0.5f;
        private readonly Dictionary<Texture, Texture2D> _readable = new Dictionary<Texture, Texture2D>();

        /// La parte (0 a 1) de ese sprite, puesto en position, que tapan los árboles sólidos de adelante.
        public float Hidden(Sprite sprite, Vector2 position)
        {
            var front = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(r => r.name is "Árbol" or "Araucaria" or "Bambú" or "Invernadero")
                .Where(r => r.color.a > Solid && r.sortingOrder > SpriteSort.ForY(position.y) && Mathf.Abs(r.transform.position.x - position.x) < 4f && position.y - r.transform.position.y < 5f).ToList();
            if (front.Count == 0) return 0f;
            var (total, hidden) = (0, 0);
            var min = position - sprite.pivot / 16f;
            for (var x = 0; x < sprite.rect.width; x++)
                for (var y = 0; y < sprite.rect.height; y++)
                {
                    var point = min + new Vector2(x + 0.5f, y + 0.5f) / 16f;
                    if (!IsPainted(sprite, position, point)) continue;
                    total++;
                    if (front.Any(r => IsPainted(r.sprite, r.transform.position, point))) hidden++;
                }

            return total == 0 ? 0f : (float)hidden / total;
        }

        public void Dispose()
        {
            foreach (var texture in _readable.Values) Object.Destroy(texture);
        }

        private bool IsPainted(Sprite sprite, Vector2 position, Vector2 point)
        {
            var pixel = Vector2Int.FloorToInt((point - position) * 16f + sprite.pivot);
            if (pixel.x < 0 || pixel.y < 0 || pixel.x >= sprite.rect.width || pixel.y >= sprite.rect.height) return false;
            return Readable(sprite.texture).GetPixel((int)sprite.rect.x + pixel.x, (int)sprite.rect.y + pixel.y).a > Solid;
        }

        // Los sprites se importan sin lectura: se copian por la GPU.
        private Texture2D Readable(Texture2D source)
        {
            if (_readable.TryGetValue(source, out var copy)) return copy;
            var target = RenderTexture.GetTemporary(source.width, source.height);
            Graphics.Blit(source, target);
            var active = RenderTexture.active;
            RenderTexture.active = target;
            copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            copy.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            return _readable[source] = copy;
        }
    }
}
