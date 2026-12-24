using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// Lo que va encima de las imágenes de la historia: el fundido, el texto al centro, el cuadro de diálogo y el botón Saltar.
    /// Un toque en cualquier otra parte avanza.
    [RequireComponent(typeof(UIDocument))]
    public sealed class StoryDialogView : MonoBehaviour
    {
        private VisualElement _root, _box, _curtain;
        private Label _hint, _speaker, _text, _caption;
        private string _shownText;
        private int _shownLetters;

        public event Action Advanced;
        public event Action Skipped;

        private void Awake()
        {
            var root = _root = GetComponent<UIDocument>().rootVisualElement;
            Texts.Localize(root);
            _box = root.Q("cuadro");
            _curtain = root.Q("cortina");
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
