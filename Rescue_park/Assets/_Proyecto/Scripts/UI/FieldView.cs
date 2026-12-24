using System;
using RescueRanch.Inventory;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// Lo que se agrega al HUD al salir del parque: la mochila y el letrero de lo que se puede hacer, con su barra.
    [RequireComponent(typeof(UIDocument))]
    public sealed class FieldView : MonoBehaviour
    {
        private static readonly (Forage kind, string icon)[] Shown =
        {
            (Forage.Berry, "baya"), (Forage.Herb, "hierba"), (Forage.Branch, "rama"), (Forage.Stone, "piedra"), (Forage.Fruit, "fruta")
        };

        [SerializeField] private View.ArtLibrary _art;

        private readonly Label[] _counts = new Label[Backpack.Kinds];
        private VisualElement _prompt, _bar, _fill;
        private Label _text;
        private Backpack _backpack;

        /// Lo que dice el letrero; vacío si no se ve.
        public string Prompt { get; private set; } = "";

        public void Bind(Backpack backpack)
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _prompt = root.Q("letrero");
            _text = root.Q<Label>("letrero-texto");
            _bar = root.Q("letrero-barra");
            _fill = root.Q("letrero-relleno");
            var row = root.Q("mochila");
            foreach (var (kind, icon) in Shown)
            {
                var image = new VisualElement();
                image.AddToClassList("icono");
                image.style.backgroundImage = new StyleBackground(_art.Get("iconos/inventario", icon));
                row.Add(image);
                _counts[(int)kind] = new Label(backpack.Count(kind).ToString(System.Globalization.CultureInfo.InvariantCulture));
                _counts[(int)kind].AddToClassList("mochila-cuenta");
                row.Add(_counts[(int)kind]);
            }

            _backpack = backpack;
            _backpack.Changed += OnChanged;
        }

        private void OnDestroy()
        {
            if (_backpack != null) _backpack.Changed -= OnChanged;
        }

        /// Cambia el letrero; vacío lo esconde.
        public void SetPrompt(string text)
        {
            Prompt = text ?? throw new ArgumentNullException(nameof(text));
            _prompt.EnableInClassList("oculto", text.Length == 0);
            _text.text = text;
        }

        /// Cuánto va, de 0 a 1; menos de 0 esconde la barra.
        public void SetProgress(float progress)
        {
            _bar.EnableInClassList("oculto", progress < 0f);
            _fill.style.width = Length.Percent(Mathf.Clamp01(progress) * 100f);
        }

        private void OnChanged(Forage kind, int count) => _counts[(int)kind].text = count.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
