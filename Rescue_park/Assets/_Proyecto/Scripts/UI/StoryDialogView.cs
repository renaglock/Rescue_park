using System;
using RescueRanch.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// Lo que va encima de las imágenes de la historia: el fundido, el texto al centro, el cuadro de diálogo con el retrato de quien habla y el botón Saltar.
    /// Un toque en cualquier otra parte avanza.
    [RequireComponent(typeof(UIDocument))]
    public sealed class StoryDialogView : MonoBehaviour
    {
        // Desde dónde entra el retrato, en píxeles del juego.
        private const float EntranceFrom = 10f;

        private UIDocument _document;
        private VisualElement _root, _box, _curtain, _portrait;
        private Label _hint, _speaker, _text, _caption;
        private string _shownText;
        private int _shownLetters;

        public event Action Advanced;
        public event Action Skipped;

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
            var root = _root = _document.rootVisualElement;
            Texts.Localize(root);
            _box = root.Q("cuadro");
            _curtain = root.Q("cortina");
            _portrait = root.Q("retrato");
            _hint = root.Q<Label>("seguir");
            _speaker = root.Q<Label>("quien");
            _text = root.Q<Label>("texto");
            _caption = root.Q<Label>("titulo");
            var skip = root.Q<Button>("saltar");
            skip.clicked += () => Skipped?.Invoke();
            root.Q("raiz").RegisterCallback<ClickEvent>(e =>
            {
                if (e.target is VisualElement target && target != skip && !skip.Contains(target)) Advanced?.Invoke();
            });
        }

        /// Escondido no tapa nada ni recibe toques.
        public void SetVisible(bool visible) => _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        /// Cuánto tapa el negro a la imagen, de 0 a 1. El título y el cuadro de diálogo se apagan con ella.
        public void SetDarkness(float darkness)
        {
            _curtain.style.opacity = darkness;
            _caption.style.opacity = _box.style.opacity = 1f - darkness;
        }

        /// El texto grande al centro; vacío = ninguno.
        public void SetCaption(string text) => _caption.text = text;

        /// El retrato de quien habla, apoyado en la base del cuadro; null = ninguno. entrance: de 0 a 1, cuánto avanzó hasta su lugar.
        public void SetPortrait(Sprite face, float entrance)
        {
            _box.EnableInClassList("con-retrato", face != null);
            if (face == null) return;
            // Un píxel del retrato mide lo mismo que uno del mundo.
            var target = _document.panelSettings.targetTexture;
            var (width, height) = target != null ? (target.width, target.height) : (Screen.width, Screen.height);
            // Con la ventana minimizada o la Game view oculta puede ser 0.
            if (width < 1 || height < 1) return;
            var zoom = PixelFit.For(width, height).zoom / _root.scaledPixelsPerPoint;
            _portrait.style.backgroundImage = new StyleBackground(face);
            _portrait.style.width = face.rect.width * zoom;
            _portrait.style.height = face.rect.height * zoom;
            _portrait.style.translate = new Translate((entrance - 1f) * EntranceFrom * zoom, 0f);
            _portrait.style.opacity = entrance;
        }

        /// Muestra el globo con sus primeras letters letras; text null esconde el cuadro.
        public void SetLine(string speaker, string text, int letters)
        {
            if (text == _shownText && letters == _shownLetters) return;
            (_shownText, _shownLetters) = (text, letters);
            _box.EnableInClassList("oculto", text == null);
            if (text == null) return;
            _speaker.text = speaker;
            _hint.text = Texts.Get("historia_seguir");
            // Lo que falta va transparente: así las palabras no saltan de línea mientras se escriben.
            _text.text = letters < text.Length ? text.Substring(0, letters) + "<alpha=#00>" + text.Substring(letters) : text;
            _hint.style.visibility = letters < text.Length ? Visibility.Hidden : Visibility.Visible;
        }
    }
}
