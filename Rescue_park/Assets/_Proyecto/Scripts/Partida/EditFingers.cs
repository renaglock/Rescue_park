using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Game
{
    /// Los dedos sobre el parque en el modo edición: uno apunta, dos recorren y alejan. C# puro: recibe dónde está cada dedo.
    public sealed class EditFingers
    {
        // Cuánto se abren o se cierran los dedos para cambiar un paso de zoom.
        private const float ZoomRatio = 1.35f;

        // Los que empezaron sobre un panel o un botón: no apuntan.
        private readonly HashSet<int> _onUi = new HashSet<int>();
        private readonly HashSet<int> _down = new HashSet<int>();
        private readonly List<Vector2> _free = new List<Vector2>();
        // Van guardados para no crearlos en cada cuadro.
        private readonly Predicate<int> _lifted, _notDown;
        private IReadOnlyList<(int id, Vector2 position)> _touches;
        private Vector2 _middle;
        private float _distance;
        // Después de pellizcar, el dedo que queda no apunta hasta levantarse.
        private bool _pinching;
        private int _lastCount;

        public EditFingers()
        {
            _lifted = id => !IsTouching(id);
            _notDown = id => !_down.Contains(id);
        }

        /// Dónde apunta el dedo, en píxeles de la pantalla, o null.
        public Vector2? Point { get; private set; }
        /// Cuánto arrastraron dos dedos desde la vez anterior, en píxeles.
        public Vector2 Pan { get; private set; }
        /// 1 para alejarse, −1 para acercarse y 0 si no cambió.
        public int ZoomOut { get; private set; }

        /// Pone al día lo que hacen los dedos que tocan la pantalla ahora. overUi: si ese punto cae sobre un panel.
        public void Read(IReadOnlyList<(int id, Vector2 position)> touches, Func<Vector2, bool> overUi)
        {
            _touches = touches ?? throw new ArgumentNullException(nameof(touches));
            _free.Clear();
            (Point, Pan, ZoomOut) = (null, Vector2.zero, 0);
            for (var i = 0; i < touches.Count; i++)
            {
                var (id, position) = touches[i];
                if (_down.Add(id) && overUi != null && overUi(position)) _onUi.Add(id);
                if (!_onUi.Contains(id)) _free.Add(position);
            }

            _down.RemoveWhere(_lifted);
            _onUi.RemoveWhere(_notDown);
            if (_free.Count == 0) _pinching = false;
            else if (_free.Count == 1 && !_pinching) Point = _free[0];
            else if (_free.Count >= 2) Pinch(_free[0], _free[1]);
            _lastCount = _free.Count;
        }

        private void Pinch(Vector2 a, Vector2 b)
        {
            var (middle, distance) = ((a + b) / 2f, Mathf.Max(1f, Vector2.Distance(a, b)));
            _pinching = true;
            if (_lastCount < 2) (_middle, _distance) = (middle, distance);
            Pan = middle - _middle;
            _middle = middle;
            if (distance < _distance * ZoomRatio && distance > _distance / ZoomRatio) return;
            ZoomOut = distance < _distance ? 1 : -1;
            _distance = distance;
        }

        private bool IsTouching(int id)
        {
            for (var i = 0; i < _touches.Count; i++)
                if (_touches[i].id == id) return true;
            return false;
        }
    }
}
