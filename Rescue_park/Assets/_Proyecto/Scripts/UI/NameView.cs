using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// La ventana del nombre (maqueta Ficha, "Cambiar nombre"): lo que se escribe, las ideas y por qué no sirve.
    [RequireComponent(typeof(UIDocument))]
    public sealed class NameView : MonoBehaviour
    {
        private VisualElement _root, _ideas;
        private TextField _field;
        private Label _message, _count;
        private int _maxLength;

        /// Aceptó lo escrito.
        public event Action<string> Accepted;
        /// Pidió otras ideas.
        public event Action MoreIdeas;
        public event Action Cancelled;

        public bool IsOpen { get; private set; }

        /// Lo que hay escrito.
        public string Text
        {
            get => _field.value;
            set => _field.value = value;
        }

        private void Awake()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            Texts.Localize(_root);
            _field = _root.Q<TextField>("nombre");
            _ideas = _root.Q("ideas");
            _message = _root.Q<Label>("mensaje");
            _count = _root.Q<Label>("cuenta");
            _field.RegisterValueChangedCallback(_ => ShowCount());
            _field.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode is KeyCode.Return or KeyCode.KeypadEnter) Accept();
            }, TrickleDown.TrickleDown);
            _root.Q<Button>("guardar").clicked += Accept;
            _root.Q<Button>("otras").clicked += () => MoreIdeas?.Invoke();
            _root.Q<Button>("cancelar").clicked += () => Cancelled?.Invoke();
            Hide();
        }

        /// Abre la ventana con el nombre de ahora escrito: se deja con un toque o se cambia. isNew: recién llega.
        public void Show(string name, bool isNew, Sprite portrait, int maxLength)
        {
            _maxLength = _field.maxLength = maxLength;
            _field.SetValueWithoutNotify(name);
            _root.Q<Label>("titulo").text = Texts.Get(isNew ? "nombre_titulo_nuevo" : "nombre_titulo");
            _root.Q("cancelar").EnableInClassList("oculto", isNew);
            _root.Q("retrato").style.backgroundImage = new StyleBackground(portrait);
            ShowMessage("");
            ShowCount();
            _root.style.display = DisplayStyle.Flex;
            IsOpen = true;
            // Un cuadro después: el botón que cerró la conversación no puede apretar también este.
            var save = _root.Q<Button>("guardar");
            save.schedule.Execute(() => save.Focus());
        }

        public void ShowIdeas(IEnumerable<string> ideas)
        {
            _ideas.Clear();
            foreach (var idea in ideas)
            {
                var button = new Button { text = idea };
                button.AddToClassList("boton");
                button.AddToClassList("idea");
                button.clicked += () => Text = idea;
                _ideas.Add(button);
            }
        }

        /// Por qué no sirve; vacío si no hay nada que decir.
        public void ShowMessage(string text) => _message.text = text;

        public void Hide()
        {
            IsOpen = false;
            // Lo escondido no puede quedarse con los botones del mando.
            (_root.focusController?.focusedElement as VisualElement)?.Blur();
            _root.style.display = DisplayStyle.None;
        }

        private void Accept() => Accepted?.Invoke(_field.value);

        private void ShowCount()
        {
            _count.text = $"{_field.value.Length}/{_maxLength}";
            ShowMessage("");
        }
    }
}
