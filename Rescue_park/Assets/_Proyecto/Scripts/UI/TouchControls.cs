using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// Conecta los elementos de una pantalla con los botones de un mando (TouchControl): el joystick, el botón de acción, los del modo
    /// edición. Solo funcionan mientras se juega con el dedo y la pantalla se ve.
    [RequireComponent(typeof(UIDocument))]
    public sealed class TouchControls : MonoBehaviour
    {
        /// Un elemento del UXML y el control del mando que mueve.
        [Serializable]
        public struct Binding
        {
            public string element;
            public string path;
        }

        private const string PressedClass = "apretado";
        // Cuánto se aleja la perilla del centro, en px del panel.
        private const float StickReach = 36f;

        [SerializeField] private Binding[] _bindings;

        private readonly List<(TouchControl control, VisualElement element)> _controls = new List<(TouchControl, VisualElement)>();
        private VisualElement _root;

        /// El jugador apretó ese elemento.
        public event Action<string> Pressed;

        private void Start()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            foreach (var binding in _bindings)
            {
                var element = _root.Q(binding.element) ?? throw new InvalidOperationException($"Falta {binding.element} en {name}");
                var go = new GameObject(binding.element);
                go.transform.SetParent(transform, false);
                var control = go.AddComponent<TouchControl>();
                control.enabled = false;
                element.pickingMode = PickingMode.Ignore;
                control.controlPath = binding.path;
                if (binding.path.EndsWith("Stick", StringComparison.Ordinal)) WireStick(control, element);
                else WireButton(control, element, binding.element);
                _controls.Add((control, element));
            }
        }

        private void Update()
        {
            var on = ControlHints.Current == ControlScheme.Touch && _root.resolvedStyle.display != DisplayStyle.None;
            foreach (var (control, element) in _controls)
            {
                if (control.enabled == on) continue;
                control.enabled = on;
                element.pickingMode = on ? PickingMode.Position : PickingMode.Ignore;
                // Se escondió con el dedo encima: que no vuelva apretado.
                if (!on) Release(element);
            }
        }

        private static void Release(VisualElement element)
        {
            for (var pointer = 0; pointer < PointerId.maxPointers; pointer++)
                if (element.HasPointerCapture(pointer)) element.ReleasePointer(pointer);
        }

        private void WireButton(TouchControl control, VisualElement element, string id)
        {
            element.RegisterCallback<PointerDownEvent>(e =>
            {
                if (!control.enabled) return;
                element.CapturePointer(e.pointerId);
                element.AddToClassList(PressedClass);
                control.Press(true);
                Pressed?.Invoke(id);
            });
            element.RegisterCallback<PointerUpEvent>(e => element.ReleasePointer(e.pointerId));
            element.RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                element.RemoveFromClassList(PressedClass);
                control.Press(false);
            });
        }

        private static void WireStick(TouchControl control, VisualElement element)
        {
            var knob = element[0];
            void Tilt(Vector2 pointer)
            {
                var tilt = Vector2.ClampMagnitude((pointer - (Vector2)element.layout.size / 2f) / StickReach, 1f);
                knob.style.translate = new Translate(tilt.x * StickReach, tilt.y * StickReach);
                control.Tilt(new Vector2(tilt.x, -tilt.y));
            }

            element.RegisterCallback<PointerDownEvent>(e =>
            {
                if (!control.enabled) return;
                element.CapturePointer(e.pointerId);
                Tilt(e.localPosition);
            });
            element.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (element.HasPointerCapture(e.pointerId)) Tilt(e.localPosition);
            });
            element.RegisterCallback<PointerUpEvent>(e => element.ReleasePointer(e.pointerId));
            element.RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                knob.style.translate = new Translate(0f, 0f);
                control.Tilt(Vector2.zero);
            });
        }
    }
}
