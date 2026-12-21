using System.Collections.Generic;
using RescueRanch.Game;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.View
{
    /// Lo que se para sobre el suelo: los objetos colocados con su sombra, las cercas y la puerta de los recintos, las heces y
    /// el bosque que cubre el terreno que todavía no se abre. Todo ordenado por su Y. Solo escucha eventos.
    public class ParkObjectsView : MonoBehaviour
    {
        [SerializeField] private ArtLibrary _art;
        [Tooltip("1 de cada N puntos del terreno cerrado lleva un árbol")]
        [SerializeField] private int _forestEvery = 3;
        [Tooltip("El mismo borde que ParkGroundView: afuera de la grilla también hay bosque")]
        [SerializeField] private int _margin = 14;
        [SerializeField] private FeelSettings _feel;
        [SerializeField] private Audio.SoundPlayer _sounds;

        private readonly Dictionary<int, GameObject> _placements = new Dictionary<int, GameObject>();
        // Las heces de cada recinto, por id de recinto.
        private readonly Dictionary<int, List<SpriteRenderer>> _poops = new Dictionary<int, List<SpriteRenderer>>();
        private SanctuarySession _session;
        private bool _subscribed;
        private Transform _root;
        private Transform _forest;
        private Core.Season _season;

        /// Cuántos objetos colocados se dibujan (caminos y agua incluidos, aunque los pinte el suelo).
        public int PlacementViewCount => _placements.Count;

        /// Conecta la vista con la partida y dibuja todo.
        public void Bind(SanctuarySession session)
        {
            Unsubscribe();
            _session = session;
            if (_root == null)
            {
                _root = new GameObject("Objetos").transform;
                _root.SetParent(transform, false);
            }

            if (isActiveAndEnabled) Subscribe();
            Redraw();
        }

        // La partida vive en GameRoot más que esta vista: se suscribe mientras está activa (docs/calidad.md).
        private void OnEnable()
        {
            if (_session == null || _subscribed) return;
            Subscribe();
            Redraw();
        }

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            _session.Editor.ItemPlaced += OnPlaced;
            _session.Editor.ItemRemoved += Hide;
            _session.Editor.ItemMoved += OnMoved;
            _session.Cleaning.PoopsChanged += OnPoopsChanged;
            _session.Level.LevelChanged += OnLevelChanged;
            _session.Clock.DayChanged += OnDayChanged;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            _session.Editor.ItemPlaced -= OnPlaced;
            _session.Editor.ItemRemoved -= Hide;
            _session.Editor.ItemMoved -= OnMoved;
            _session.Cleaning.PoopsChanged -= OnPoopsChanged;
            _session.Level.LevelChanged -= OnLevelChanged;
            _session.Clock.DayChanged -= OnDayChanged;
        }

        private void Redraw()
        {
            _season = _session.Clock.Season;
            foreach (var view in _placements.Values) Destroy(view);
            _placements.Clear();
            foreach (var placed in _session.Grid.Placements) Show(placed);
            // Las heces de una partida cargada ya estaban antes de conectar la vista.
            foreach (var poops in _session.Cleaning.AllPoops) OnPoopsChanged(poops.Key, poops.Value);
            DrawForest();
        }

        private void OnLevelChanged(int level) => DrawForest();

        private void OnDayChanged(int day)
        {
            if (_session.Clock.Season != _season) Redraw();
        }

        private void Show(PlacedItem placed)
        {
            Hide(placed);
            var item = placed.Item;
            var root = new GameObject($"{item.Id} #{placed.Id}");
            root.transform.SetParent(_root, false);
            root.transform.localPosition = new Vector3(placed.X + item.Width / 2f, placed.Y, 0f);
            _placements[placed.Id] = root;
            if (item.Kind == ItemKind.Enclosure) DrawFence(placed, root.transform);
            else if (item.Kind == ItemKind.Object) AddSprite(root.transform, SpriteFor(item.Id), placed.Y, item.Width >= 2 || IsTree(item.Id));
        }

        // Lo recién puesto rebota y suena un pop.
        private void OnPlaced(PlacedItem placed)
        {
            Show(placed);
            if (_feel != null) PlaceBounce.Play(_placements[placed.Id], _feel);
            if (_sounds != null) _sounds.Play(Audio.Sfx.Pop);
        }

        private void OnMoved(PlacedItem from, PlacedItem to)
        {
            Show(to);
            // El recinto se mueve con sus heces: se vuelven a ubicar.
            if (to.Item.Kind == ItemKind.Enclosure) OnPoopsChanged(to.Id, _session.Cleaning.PoopsIn(to.Id));
        }

        private void Hide(PlacedItem placed)
        {
            if (_poops.TryGetValue(placed.Id, out var poops))
                foreach (var poop in poops) poop.gameObject.SetActive(false);
            if (!_placements.TryGetValue(placed.Id, out var view)) return;
            Destroy(view);
            _placements.Remove(placed.Id);
        }

        private Sprite SpriteFor(string itemId) =>
            IsTree(itemId) ? _art.Get(_art.ForSeason("objetos/arbol", _season), itemId == "Arbol" ? "arbol" : "arbol_frutal") : _art.ForItem(itemId);

        private static bool IsTree(string itemId) => itemId == "Arbol" || itemId == "ArbolGrande";

        private SpriteRenderer AddSprite(Transform parent, Sprite sprite, float y, bool largeShadow)
        {
            SpriteSort.AddShadow(parent, _art, largeShadow);
            var go = new GameObject("Sprite");
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = SpriteSort.ForY(y);
            return renderer;
        }

        // La cerca va por el borde del recinto, de esquina a esquina, así no le quita casillas al interior. La puerta queda en el
        // tramo que da a un camino (o abajo al centro).
        private void DrawFence(PlacedItem enclosure, Transform parent)
        {
            var gate = EnclosureFence.Gate(_session.Grid, enclosure);
            foreach (var (point, mask) in EnclosureFence.Posts(enclosure, gate))
            {
                var go = new GameObject("Cerca");
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(point.x, point.y, 0f);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = _art.Get("tiles/cerca", $"conexiones_{mask}");
                // Un poco hacia abajo: la cerca de abajo tapa lo que está en la primera fila del recinto.
                renderer.sortingOrder = SpriteSort.ForY(point.y - 0.25f);
            }

            var gateGo = new GameObject("Puerta");
            gateGo.transform.SetParent(parent, false);
            gateGo.transform.position = new Vector3(gate.Center.x, gate.Center.y - 0.5f, 0f);
            var gateRenderer = gateGo.AddComponent<SpriteRenderer>();
            gateRenderer.sprite = _art.Get("objetos/objetos", gate.Horizontal ? "puerta_horizontal_cerrada" : "puerta_vertical_cerrada");
            gateRenderer.sortingOrder = SpriteSort.ForY(gate.Center.y - 0.25f);
        }

        // Árboles sobre el terreno que todavía no se abre: el parque crece hacia el bosque.
        private void DrawForest()
        {
            if (_forest != null) Destroy(_forest.gameObject);
            _forest = new GameObject("Bosque").transform;
            _forest.SetParent(transform, false);
            var grid = _session.Grid;
            var tree = _art.Get(_art.ForSeason("objetos/arbol", _season), "arbol");
            for (var x = -_margin; x < grid.Width + _margin; x += 2)
                for (var y = -_margin; y < grid.Height + _margin; y += 2)
                {
                    // El camino de la entrada queda libre.
                    var road = !grid.IsInside(x, y) && Mathf.Abs(x - grid.Entrance.x) <= 1 && y < grid.Entrance.y;
                    if (road || grid.IsOpen(x, y) || ParkGroundView.Hash(x, y) % _forestEvery == 0) continue;
                    var go = new GameObject("Árbol");
                    go.transform.SetParent(_forest, false);
                    // Un corrimiento estable de hasta media casilla, para que el bosque no quede en filas.
                    var treeY = y + ParkGroundView.Hash(x + 7, y) % 3 * 0.25f;
                    go.transform.localPosition = new Vector3(x + 0.5f + ParkGroundView.Hash(y, x) % 3 * 0.25f, treeY, 0f);
                    AddSprite(go.transform, tree, treeY, true);
                }
        }

        // Las heces se dibujan en orden por las casillas del recinto; solo importa cuántas hay.
        private void OnPoopsChanged(int enclosureId, int count)
        {
            var enclosure = _session.Grid.GetPlacement(enclosureId);
            if (!_poops.TryGetValue(enclosureId, out var poops)) _poops[enclosureId] = poops = new List<SpriteRenderer>();
            if (enclosure == null) count = 0;
            while (poops.Count < count)
            {
                var go = new GameObject("Hez");
                go.transform.SetParent(_root, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = _art.Get("efectos/heces", "heces");
                poops.Add(renderer);
            }

            for (var i = 0; i < poops.Count; i++)
            {
                poops[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                var w = enclosure.Item.Width;
                var cell = i % (w * enclosure.Item.Height);
                var y = enclosure.Y + cell / w + 0.3f;
                poops[i].transform.localPosition = new Vector3(enclosure.X + cell % w + 0.3f, y, 0f);
                poops[i].sortingOrder = SpriteSort.ForY(y);
            }
        }
    }
}
