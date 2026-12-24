using RescueRanch.Inventory;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// Lo que se agrega al HUD al salir del parque: la mochila.
    [RequireComponent(typeof(UIDocument))]
    public sealed class FieldView : MonoBehaviour
    {
        private static readonly (Forage kind, string icon)[] Shown =
        {
            (Forage.Berry, "baya"), (Forage.Herb, "hierba"), (Forage.Branch, "rama"), (Forage.Stone, "piedra"), (Forage.Fruit, "fruta")
        };

        [SerializeField] private View.ArtLibrary _art;

        private readonly Label[] _counts = new Label[Backpack.Kinds];
        private Backpack _backpack;

        public void Bind(Backpack backpack)
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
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

        private void OnChanged(Forage kind, int count) => _counts[(int)kind].text = count.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
