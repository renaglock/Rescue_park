using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// Opciones (maquetas Opciones y OpcionesMovil): los cuatro volúmenes, la pantalla completa y el lado del joystick. Guarda en PlayerPrefs (no
    /// son datos personales) y avisa cada cambio de volumen; el audio lo escucha.
    [RequireComponent(typeof(UIDocument))]
    public sealed class OptionsView : MonoBehaviour
    {
        /// Los grupos de volumen: el nombre del deslizador en el UXML y la clave en PlayerPrefs.
        public static readonly IReadOnlyList<string> Volumes = new[] { "vol-general", "vol-musica", "vol-efectos", "vol-ambiente" };

        private const float DefaultVolume = 80f;
        private const string StickKey = "joystick-derecha";
        private static readonly string[] Tabs = { "sonido", "pantalla", "controles" };

        private VisualElement _root;
        private Button _fullScreen;

        /// Un volumen cambió: su nombre y el valor de 0 a 1.
        public event Action<string, float> VolumeChanged;
        public event Action Back;

        /// De qué lado va el joystick de la pantalla (RNF-08); si nadie eligió, a la izquierda.
        public static bool StickOnTheRight => PlayerPrefs.GetInt(StickKey, 0) != 0;

        public static float Volume(string name) => PlayerPrefs.GetFloat(name, DefaultVolume) / 100f;

        private void Awake()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            Texts.Localize(_root);
            foreach (var name in Volumes)
            {
                var slider = _root.Q<Slider>(name);
                var value = _root.Q<Label>(name + "-valor");
                slider.SetValueWithoutNotify(Volume(name) * 100f);
                value.text = $"{Mathf.RoundToInt(slider.value)} %";
                slider.RegisterValueChangedCallback(e =>
                {
                    value.text = $"{Mathf.RoundToInt(e.newValue)} %";
                    PlayerPrefs.SetFloat(name, e.newValue);
                    VolumeChanged?.Invoke(name, e.newValue / 100f);
                });
            }

            _fullScreen = _root.Q<Button>("pantalla-completa");
            _fullScreen.clicked += () =>
            {
                Screen.fullScreen = !Screen.fullScreen;
                ShowFullScreen(!Screen.fullScreen);
            };
            ShowFullScreen(Screen.fullScreen);
            foreach (var tab in Tabs) _root.Q<Button>("pestana-" + tab).clicked += () => Tab(tab);
            _root.Q<Button>("joystick-izquierda").clicked += () => SetStick(false);
            _root.Q<Button>("joystick-derecha").clicked += () => SetStick(true);
            SetStick(StickOnTheRight);
            _root.Q<Button>("volver").clicked += () =>
            {
                PlayerPrefs.Save();
                Back?.Invoke();
            };
            Tab(Tabs[0]);
            SetVisible(false);
        }

        public void SetVisible(bool visible) => _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        private void Tab(string shown)
        {
            foreach (var tab in Tabs)
            {
                _root.Q("panel-" + tab).EnableInClassList("oculto", tab != shown);
                _root.Q("pestana-" + tab).EnableInClassList("boton-activo", tab == shown);
            }
        }

        private void SetStick(bool right)
        {
            if (right != StickOnTheRight) PlayerPrefs.SetInt(StickKey, right ? 1 : 0);
            _root.Q("joystick-izquierda").EnableInClassList("boton-activo", !right);
            _root.Q("joystick-derecha").EnableInClassList("boton-activo", right);
        }

        // Screen.fullScreen cambia recién en el cuadro siguiente: se muestra el valor pedido.
        private void ShowFullScreen(bool on) => _fullScreen.text = Texts.Get(on ? "si" : "no");
    }
}
