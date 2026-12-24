using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.View
{
    /// Vuelve transparente lo que crece o se levanta (árboles, matorrales, bambú, ruinas) mientras tapa al jugador o a algo que se usa y está detrás.
    public sealed class SeeThrough : MonoBehaviour
    {
        // Lo que sobra por lado en el cuadro de un árbol y en el de lo que tapa: las esquinas vacías no tapan nada.
        private const float TallInset = 2f / 16f, ThingInset = 3f / 16f;
        private const float PlayerWidth = 0.75f, PlayerHeight = 1.2f;

        private sealed class Tall
        {
            public SpriteRenderer Renderer;
            public Rect Area;
            // Los árboles no se mueven: se guardan para no preguntarle a cada renderer en cada cuadro.
            public float Base, Alpha;
            public bool CoversThing;
        }

        private readonly List<Tall> _tall = new List<Tall>();
        private readonly List<SpriteRenderer> _things = new List<SpriteRenderer>();
        private bool _dirty;

        /// Los tiempos y la transparencia.
        public FeelSettings Feel { get; set; }
        /// Quién camina por detrás.
        public Transform Player { get; set; }

        /// Si tall, dibujado delante, tapa a thing. Las bases son dónde toca el suelo cada uno.
        public static bool Covers(Rect tall, float tallBase, Rect thing, float thingBase) => tallBase < thingBase && tall.Overlaps(thing);

        /// Algo que puede tapar; height: cuánto mide el dibujo desde el suelo, en casillas (su cuadro suele tener aire arriba).
        public void Add(SpriteRenderer tall, float height)
        {
            var bounds = tall.bounds;
            _tall.Add(new Tall { Renderer = tall, Base = tall.transform.position.y, Alpha = tall.color.a, Area = new Rect(bounds.min.x + TallInset, bounds.min.y, bounds.size.x - 2f * TallInset, height) });
            _dirty = true;
        }

        /// Algo quieto que siempre se tiene que ver, hasta que se apague o se destruya.
        public void Watch(SpriteRenderer thing)
        {
            if (!_things.Contains(thing)) _things.Add(thing);
            _dirty = true;
        }

        /// Olvida todo: el mapa se dibuja otra vez.
        public void Clear()
        {
            _tall.Clear();
            _things.Clear();
        }

        /// Pone cada árbol como debe quedar, sin esperar la transición.
        public void Settle() => Step(float.MaxValue);

        private void LateUpdate() => Step(Feel.treeFadeSeconds > 0f ? Time.deltaTime * (1f - Feel.treeFadeAlpha) / Feel.treeFadeSeconds : float.MaxValue);

        private void Step(float change)
        {
            if (_things.RemoveAll(IsGone) > 0) _dirty = true;
            if (_dirty) FindCovered();
            Vector2 feet = Player.position;
            var player = new Rect(feet.x - PlayerWidth / 2f, feet.y, PlayerWidth, PlayerHeight);
            foreach (var tall in _tall)
            {
                var target = tall.CoversThing || Covers(tall.Area, tall.Base, player, feet.y) ? Feel.treeFadeAlpha : 1f;
                if (Mathf.Approximately(tall.Alpha, target)) continue;
                tall.Alpha = Mathf.MoveTowards(tall.Alpha, target, change);
                tall.Renderer.color = new Color(1f, 1f, 1f, tall.Alpha);
            }
        }

        private static bool IsGone(SpriteRenderer thing) => thing == null || !thing.gameObject.activeInHierarchy;

        private void FindCovered()
        {
            _dirty = false;
            foreach (var tall in _tall)
            {
                tall.CoversThing = false;
                foreach (var thing in _things)
                    if (Covers(tall.Area, tall.Base, Inset(thing.bounds, ThingInset), thing.transform.position.y)) tall.CoversThing = true;
            }
        }

        private static Rect Inset(Bounds bounds, float inset) =>
            new Rect(bounds.min.x + inset, bounds.min.y + inset, bounds.size.x - 2f * inset, bounds.size.y - 2f * inset);
    }
}
