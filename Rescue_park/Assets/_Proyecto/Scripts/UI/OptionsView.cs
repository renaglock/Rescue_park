using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// Opciones (maquetas Opciones y OpcionesMovil): los cuatro volúmenes y la pantalla completa. Guarda en PlayerPrefs (no
    /// son datos personales) y avisa cada cambio de volumen; el audio lo escucha.
    [RequireComponent(typeof(UIDocument))]
    public sealed class OptionsView : MonoBehaviour
    {
        /// Los grupos de volumen: el nombre del deslizador en el UXML y la clave en PlayerPrefs.
        public static readonly IReadOnlyList<string> Volumes = new[] { "vol-general", "vol-musica", "vol-efectos", "vol-ambiente" };

        private const float DefaultVolume = 80f;

        private VisualElement _root;
        private Button _fullScreen;

        /// Un volumen cambió: su nombre y el valor de 0 a 1.
        public event Action<string, float> VolumeChanged;
        public event Action Back;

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
            _root.Q<Button>("pestana-sonido").clicked += () => Tab(true);
            _root.Q<Button>("pestana-pantalla").clicked += () => Tab(false);
            _root.Q<Button>("volver").clicked += () =>
            {
                PlayerPrefs.Save();
                Back?.Invoke();
            };
            Tab(true);
            SetVisible(false);
        }

        public void SetVisible(bool visible) => _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        private void Tab(bool sound)
        {
            _root.Q("panel-sonido").EnableInClassList("oculto", !sound);
            _root.Q("panel-pantalla").EnableInClassList("oculto", sound);
            _root.Q("pestana-sonido").EnableInClassList("boton-activo", sound);
            _root.Q("pestana-pantalla").EnableInClassList("boton-activo", !sound);
        }

        // Screen.fullScreen cambia recién en el cuadro siguiente: se muestra el valor pedido.
        private void ShowFullScreen(bool on) => _fullScreen.text = Texts.Get(on ? "si" : "no");
    }
}
