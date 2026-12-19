using System.Collections.Generic;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Playtest
{
    /// Dibuja la grilla, lo colocado y las heces con cuadrados de colores. Solo escucha eventos.
    public class ParkView : MonoBehaviour
    {
        /// Orden de dibujo.
        public const int GroundOrder = 0;
        /// Orden de dibujo.
        public const int EnclosureOrder = 1;
        /// Orden de dibujo.
        public const int ObjectOrder = 2;
        /// Orden de dibujo.
        public const int BridgeOrder = 3;
        /// Orden de dibujo.
        public const int PoopOrder = 4;
        /// Orden de dibujo.
        public const int AnimalOrder = 5;
        /// Orden de dibujo.
        public const int VisitorOrder = 6;
        /// Orden de dibujo.
        public const int PlayerOrder = 7;
        /// Orden de dibujo.
        public const int PreviewOrder = 10;

        [SerializeField] private TestSceneController _scene;

        private readonly Dictionary<int, SpriteRenderer> _placements = new Dictionary<int, SpriteRenderer>();
        private readonly List<SpriteRenderer> _poops = new List<SpriteRenderer>();
        private Transform _root;

        public int PlacementViewCount => _placements.Count;

        private void Awake()
        {
            _root = new GameObject("Vista").transform;
            _root.SetParent(transform, false);
        }

        private void OnEnable()
        {
            _scene.Editor.ItemPlaced += Show;
            _scene.Editor.ItemRemoved += Hide;
            _scene.Editor.ItemMoved += OnMoved;
            _scene.Cleaning.PoopsChanged += OnPoopsChanged;
        }

        private void OnDisable()
        {
            _scene.Editor.ItemPlaced -= Show;
            _scene.Editor.ItemRemoved -= Hide;
            _scene.Editor.ItemMoved -= OnMoved;
            _scene.Cleaning.PoopsChanged -= OnPoopsChanged;
        }

        private void Start()
        {
            for (var x = 0; x < _scene.Grid.Width; x++)
                for (var y = 0; y < _scene.Grid.Height; y++)
                {
                    var tile = PixelSquare.Create($"Suelo {x},{y}", _root, (x + y) % 2 == 0 ? new Color32(118, 170, 84, 255) : new Color32(108, 160, 78, 255), GroundOrder);
                    tile.transform.localPosition = TestSceneController.CellCenter(x, y);
                }

            foreach (var placed in _scene.Grid.Placements) Show(placed);
        }

        /// El color de prueba de cada objeto.
        public static Color ColorOf(ItemDefinition item)
        {
            switch (item.Kind)
            {
                case ItemKind.Path: return new Color32(196, 164, 112, 255);
                case ItemKind.Water: return new Color32(74, 136, 204, 255);
                case ItemKind.Bridge: return new Color32(160, 110, 60, 255);
                case ItemKind.Enclosure: return new Color32(150, 98, 52, 110);
                default:
                    // Un color estable por objeto, para distinguirlos sin arte.
                    var hue = (item.Id.GetHashCode() & 0xffff) / 65535f;
                    return Color.HSVToRGB(hue, 0.55f, 0.85f);
            }
        }

        /// Pone y escala el cuadrado para cubrir las casillas del objeto.
        public static void Fit(Transform t, ItemDefinition item, int x, int y)
        {
            t.localPosition = new Vector3(x + item.Width / 2f, y + item.Height / 2f, 0f);
            t.localScale = new Vector3(item.Width, item.Height, 1f);
        }

        private void Show(PlacedItem placed)
        {
            Hide(placed);
            var order = placed.Item.Kind == ItemKind.Enclosure ? EnclosureOrder : placed.Item.Kind == ItemKind.Bridge ? BridgeOrder : ObjectOrder;
            var view = PixelSquare.Create($"{placed.Item.Id} #{placed.Id}", _root, ColorOf(placed.Item), order);
            Fit(view.transform, placed.Item, placed.X, placed.Y);
            _placements[placed.Id] = view;
        }

        private void OnMoved(PlacedItem from, PlacedItem to)
        {
            Show(to);
            // El recinto se mueve con sus heces: se vuelven a ubicar.
            if (to.Item.Kind == ItemKind.Enclosure) OnPoopsChanged(to.Id, _scene.Cleaning.PoopsIn(to.Id));
        }

        private void Hide(PlacedItem placed)
        {
            if (!_placements.TryGetValue(placed.Id, out var view)) return;
            Destroy(view.gameObject);
            _placements.Remove(placed.Id);
        }

        // Las heces se dibujan en orden por las casillas del recinto; solo importa cuántas hay.
        private void OnPoopsChanged(int enclosureId, int count)
        {
            var enclosure = _scene.Grid.GetPlacement(enclosureId);
            if (enclosure == null) return;
            while (_poops.Count < count)
            {
                var poop = PixelSquare.Create("Hez", _root, new Color32(92, 60, 34, 255), PoopOrder);
                poop.transform.localScale = new Vector3(0.375f, 0.375f, 1f);
                _poops.Add(poop);
            }

            for (var i = 0; i < _poops.Count; i++)
            {
                _poops[i].gameObject.SetActive(i < count);
                var w = enclosure.Item.Width;
                var cell = i % (w * enclosure.Item.Height);
                _poops[i].transform.localPosition = new Vector3(enclosure.X + cell % w + 0.25f, enclosure.Y + cell / w + 0.25f, 0f);
            }
        }
    }
}
