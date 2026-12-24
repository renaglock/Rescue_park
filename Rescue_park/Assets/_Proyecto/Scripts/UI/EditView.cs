using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Sanctuary;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// El panel del modo edición (maqueta Edicion): el catálogo por categorías con sus íconos, las monedas, el atractivo y si lo
    /// elegido cabe. Solo muestra y avisa lo que se toca.
    [RequireComponent(typeof(UIDocument))]
    public sealed class EditView : MonoBehaviour
    {
        private const string ItemIcons = "iconos/catalogo";
        private const string CategoryIcons = "iconos/categorias";
        private const string SelectedClass = "elegido";

        [SerializeField] private View.ArtLibrary _art;

        private readonly Dictionary<ItemCategory, Button> _tabs = new Dictionary<ItemCategory, Button>();
        private readonly Dictionary<string, Button> _cards = new Dictionary<string, Button>();
        private List<ItemData> _items = new List<ItemData>();
        private Func<ItemDefinition, bool> _isUnlocked;
        private int _level;
        private ItemCategory _category;
        private string _selectedId;
        private VisualElement _root, _message;
        private ScrollView _list;
        private Label _title, _detail, _coins, _attractiveness, _categoryName, _help;

        /// El jugador tocó un objeto del catálogo (su id).
        public event Action<string> ItemPicked;
        public event Action UndoRequested;
        /// Tocó "Listo".
        public event Action DoneRequested;

        public bool IsOpen { get; private set; }

        private void Start()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            Texts.Localize(_root);
            _message = _root.Q("mensaje");
            _title = _root.Q<Label>("mensaje-titulo");
            _detail = _root.Q<Label>("mensaje-detalle");
            _coins = _root.Q<Label>("monedas");
            _attractiveness = _root.Q<Label>("atractivo");
            _categoryName = _root.Q<Label>("categoria");
            _help = _root.Q<Label>("ayuda");
            // En el teléfono ayuda y mapa se pelean el espacio: después de colocar algo, ya se sabe cómo.
            if (TryGetComponent<TouchControls>(out var touch)) touch.Pressed += _ => _help.AddToClassList("oculto");
            _list = _root.Q<ScrollView>("objetos");
            // El tema del ScrollView manda sobre el USS: las dos columnas se piden aquí.
            _list.contentContainer.style.flexDirection = FlexDirection.Row;
            _list.contentContainer.style.flexWrap = Wrap.Wrap;
            _root.Q("icono-moneda").style.backgroundImage = new StyleBackground(_art.Get("iconos/hud", "moneda"));
            _root.Q<Button>("deshacer").clicked += () => UndoRequested?.Invoke();
            _root.Q<Button>("listo").clicked += () => DoneRequested?.Invoke();
            // Sin foco: con el mando, la A que coloca apretaría también el último botón tocado.
            _root.Q<Button>("deshacer").focusable = _root.Q<Button>("listo").focusable = false;
            foreach (ItemCategory category in Enum.GetValues(typeof(ItemCategory))) AddTab(category);
            SetVisible(false);
        }

        /// Abre el panel con lo que se vende. isUnlocked: lo que todavía no abre se ve, pero no se elige.
        public void Open(IEnumerable<ItemData> items, Func<ItemDefinition, bool> isUnlocked, int level)
        {
            _items = items.ToList();
            _isUnlocked = isUnlocked;
            _level = level;
            _help.RemoveFromClassList("oculto");
            ShowCategory(_category);
            SetVisible(true);
        }

        /// Cierra el panel.
        public void Close() => SetVisible(false);

        /// Si ese punto de la pantalla (en píxeles, desde abajo) cae sobre una tarjeta del panel.
        public bool Covers(Vector2 screen)
        {
            if (!IsOpen) return false;
            var point = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screen.x, Screen.height - screen.y));
            return _root.panel.Pick(point) != null;
        }

        /// Las monedas y el atractivo del parque.
        public void ShowTotals(int coins, float attractiveness)
        {
            _coins.text = TextFormat.Thousands(coins);
            _attractiveness.text = TextFormat.Thousands(Mathf.RoundToInt(attractiveness));
        }

        /// El objeto elegido (o el que se mueve) y si cabe donde está el cursor.
        public void ShowItem(ItemDefinition item, bool moving, EditError error, bool lacksPath)
        {
            // Solo al elegir otro: si no, el catálogo saltaría de vuelta mientras se recorre.
            if (_selectedId != item.Id)
            {
                _selectedId = item.Id;
                if (item.Category != _category && !moving) ShowCategory(item.Category);
                foreach (var card in _cards) card.Value.EnableInClassList(SelectedClass, card.Key == item.Id);
                if (_cards.TryGetValue(item.Id, out var selected)) _list.ScrollTo(selected);
            }

            _help.text = Texts.Get("edicion_ayuda");
            var fits = error == EditError.None;
            _message.EnableInClassList("mensaje-no", !fits);
            _message.EnableInClassList("mensaje-ojo", fits && lacksPath);
            var name = Texts.Get("objeto_" + item.Id);
            _title.text = moving ? Texts.Get("edicion_moviendo", name) : name;
            _detail.text = !fits ? Texts.Get("edicion_no_cabe", Texts.Get("error_" + error))
                : lacksPath ? Texts.Get("edicion_sin_camino")
                : moving ? Texts.Get("edicion_soltar")
                : Texts.Get("edicion_cabe", TextFormat.Thousands(item.Cost), Decimal(item.Attractiveness));
        }

        private void SetVisible(bool visible)
        {
            IsOpen = visible;
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void AddTab(ItemCategory category)
        {
            var tab = new Button(() => ShowCategory(category)) { name = $"pestana-{category}" };
            tab.AddToClassList("pestana-icono");
            tab.focusable = false;
            tab.style.backgroundImage = new StyleBackground(_art.Get(CategoryIcons, category.ToString()));
            _root.Q("pestanas").Add(tab);
            _tabs[category] = tab;
        }

        private void ShowCategory(ItemCategory category)
        {
            _category = category;
            foreach (var tab in _tabs) tab.Value.EnableInClassList(SelectedClass, tab.Key == category);
            _categoryName.text = Texts.Get("categoria_" + category);
            _cards.Clear();
            _list.Clear();
            foreach (var item in _items.Where(i => i.Category == category)) AddCard(item.Definition);
            _list.scrollOffset = Vector2.zero;
        }

        private void AddCard(ItemDefinition item)
        {
            var unlocked = _isUnlocked(item);
            var card = new Button(() => ItemPicked?.Invoke(item.Id)) { name = $"objeto-{item.Id}" };
            card.AddToClassList("objeto");
            card.EnableInClassList(SelectedClass, item.Id == _selectedId);
            card.focusable = false;
            card.SetEnabled(unlocked);
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("objeto-icono");
            icon.style.backgroundImage = new StyleBackground(_art.Get(ItemIcons, item.Id));
            var title = new Label(Texts.Get("objeto_" + item.Id)) { pickingMode = PickingMode.Ignore };
            title.AddToClassList("objeto-nombre");
            var meta = new Label(unlocked ? Price(item) : item.Level > _level ? Texts.Get("edicion_se_abre", item.Level) : Texts.Get("edicion_con_mision")) { pickingMode = PickingMode.Ignore };
            meta.AddToClassList("objeto-precio");
            card.Add(icon);
            card.Add(title);
            card.Add(meta);
            _list.Add(card);
            _cards[item.Id] = card;
        }

        private static string Decimal(float value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        // "120 · +4"; sin atractivo, solo el costo.
        private static string Price(ItemDefinition item)
        {
            var cost = item.Cost == 0 ? Texts.Get("edicion_gratis") : TextFormat.Thousands(item.Cost);
            return item.Attractiveness > 0f ? $"{cost} · +{Decimal(item.Attractiveness)}" : cost;
        }
    }
}
