using System.Collections.Generic;
using RescueRanch.Game;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.View
{
    /// Lo que se para sobre el suelo: los objetos colocados con su sombra, las cercas y la puerta de los recintos, las heces, la
    /// basura y el bosque que cubre el terreno que todavía no se abre. Todo ordenado por su Y. Solo escucha eventos.
    public class ParkObjectsView : MonoBehaviour
    {
        private const string Litter = "efectos/basura";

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
        // La puerta que se dibujó en cada recinto, para redibujar solo los que la cambian.
        private readonly Dictionary<int, EnclosureFence.GateSpot> _gates = new Dictionary<int, EnclosureFence.GateSpot>();
        private readonly List<SpriteRenderer> _litter = new List<SpriteRenderer>();
        // Lo que se vuelve a dibujar con cada cambio; se reusa para no pedir memoria.
        private readonly HashSet<PlacedItem> _neighbors = new HashSet<PlacedItem>();
        private SanctuarySession _session;
        private Transform _walker;
        private bool _subscribed;
        private Transform _root;
        private Transform _forest;
        private Core.Season _season;

        /// Cuántos objetos colocados se dibujan (caminos y agua incluidos, aunque los pinte el suelo).
        public int PlacementViewCount => _placements.Count;

        /// Conecta la vista con la partida y dibuja todo. walker: a quién le abren las puertas.
        public void Bind(SanctuarySession session, Transform walker)
        {
            Unsubscribe();
            _walker = walker;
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
            _session.Editor.ItemRemoved += OnRemoved;
            _session.Editor.ItemMoved += OnMoved;
            _session.Cleaning.PoopsChanged += OnPoopsChanged;
            _session.Litter.Changed += DrawLitter;
            _session.Level.LevelChanged += OnLevelChanged;
            _session.Clock.DayChanged += OnDayChanged;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            _session.Editor.ItemPlaced -= OnPlaced;
            _session.Editor.ItemRemoved -= OnRemoved;
            _session.Editor.ItemMoved -= OnMoved;
            _session.Cleaning.PoopsChanged -= OnPoopsChanged;
            _session.Litter.Changed -= DrawLitter;
            _session.Level.LevelChanged -= OnLevelChanged;
            _session.Clock.DayChanged -= OnDayChanged;
        }

        private void Redraw()
        {
            _season = _session.Clock.Season;
            foreach (var view in _placements.Values) Destroy(view);
            _placements.Clear();
            _gates.Clear();
            foreach (var placed in _session.Grid.Placements) Show(placed);
            // Las heces de una partida cargada ya estaban antes de conectar la vista.
            foreach (var poops in _session.Cleaning.AllPoops) OnPoopsChanged(poops.Key, poops.Value);
            DrawLitter();
            DrawForest();
        }

        private void OnLevelChanged(int level)
        {
            DrawForest();
            RedrawMovedGates();
        }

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
            // Los caminos y el agua los pinta ParkGroundView.
            if (item.Kind != ItemKind.Path && item.Kind != ItemKind.Water) ItemDrawing.Draw(root.transform, _art, _session.Grid, placed, _season);
            if (item.Kind != ItemKind.Enclosure) return;
            root.GetComponentInChildren<GateDoor>().Watch(_walker);
            _gates[placed.Id] = EnclosureFence.Gate(_session.Grid, placed);
            // El recinto se dibuja con sus heces, que Hide apagó.
            OnPoopsChanged(placed.Id, _session.Cleaning.PoopsIn(placed.Id));
        }

        // Lo que cambia de dibujo con lo que tiene al lado: las puertas de los recintos y las piezas que se unen (setos y cercas).
        private void RedrawNeighbors(PlacedItem changed)
        {
            RedrawMovedGates();
            if (!_art.Connects(changed.Item.Id)) return;
            _neighbors.Clear();
            for (var x = changed.X - 1; x <= changed.X + changed.Item.Width; x++)
                for (var y = changed.Y - 1; y <= changed.Y + changed.Item.Height; y++)
                {
                    if (!_session.Grid.IsInside(x, y)) continue;
                    var neighbor = _session.Grid.GetPlacement(_session.Grid.GetCell(x, y).PlacementId);
                    if (neighbor != null && neighbor.Id != changed.Id && neighbor.Item.Id == changed.Item.Id) _neighbors.Add(neighbor);
                }

            foreach (var neighbor in _neighbors) Show(neighbor);
        }

        // La puerta mira al camino y no queda detrás de un objeto ni del terreno cerrado: cambia con lo que se coloca y al subir de nivel.
        private void RedrawMovedGates()
        {
            _neighbors.Clear();
            foreach (var drawn in _gates)
            {
                var enclosure = _session.Grid.GetPlacement(drawn.Key);
                if (enclosure == null) continue;
                var gate = EnclosureFence.Gate(_session.Grid, enclosure);
                if (gate.From != drawn.Value.From || gate.To != drawn.Value.To) _neighbors.Add(enclosure);
            }

            foreach (var enclosure in _neighbors) Show(enclosure);
        }

        // Lo recién puesto rebota y suena un pop.
        private void OnPlaced(PlacedItem placed)
        {
            Show(placed);
            RedrawNeighbors(placed);
            if (_feel != null) PlaceBounce.Play(_placements[placed.Id], _feel);
            if (_sounds != null) _sounds.Play(Audio.Sfx.Pop);
        }

        private void OnRemoved(PlacedItem placed)
        {
            Hide(placed);
            RedrawNeighbors(placed);
        }

        private void OnMoved(PlacedItem from, PlacedItem to)
        {
            Show(to);
            RedrawNeighbors(from);
            RedrawNeighbors(to);
        }

        private void Hide(PlacedItem placed)
        {
            if (_poops.TryGetValue(placed.Id, out var poops))
                foreach (var poop in poops) poop.gameObject.SetActive(false);
            if (!_placements.TryGetValue(placed.Id, out var view)) return;
            Destroy(view);
            _placements.Remove(placed.Id);
            _gates.Remove(placed.Id);
        }

        // Árboles sobre el terreno que todavía no se abre: el parque crece hacia el bosque.
        private void DrawForest()
        {
            if (_forest != null) Destroy(_forest.gameObject);
            _forest = new GameObject("Bosque").transform;
            _forest.SetParent(transform, false);
            var grid = _session.Grid;
            var tree = _art.ForItem("Arbol", _season);
            for (var x = -_margin; x < grid.Width + _margin; x += 2)
                for (var y = -_margin; y < grid.Height + _margin; y += 2)
                {
                    // El camino de la entrada y el patio quedan libres.
                    var road = y < grid.Entrance.y && (Mathf.Abs(x - grid.Entrance.x) <= 1 || (y >= -ParkGrid.YardDepth - 1 && x > grid.Entrance.x && x < grid.OpenWidth));
                    if (road || grid.IsOpen(x, y) || ParkGroundView.Hash(x, y) % _forestEvery == 0) continue;
                    var go = new GameObject("Árbol");
                    go.transform.SetParent(_forest, false);
                    // Un corrimiento estable de hasta media casilla, para que el bosque no quede en filas.
                    var treeY = y + ParkGroundView.Hash(x + 7, y) % 3 * 0.25f;
                    go.transform.localPosition = new Vector3(x + 0.5f + ParkGroundView.Hash(y, x) % 3 * 0.25f, treeY, 0f);
                    SpriteSort.AddShadow(go.transform, _art, true);
                    var renderer = go.AddComponent<SpriteRenderer>();
                    renderer.sprite = tree;
                    renderer.sortingOrder = SpriteSort.ForY(treeY);
                }
        }

        // Cada casilla tiene siempre la misma basura, un poco corrida del centro para que no quede en fila.
        private void DrawLitter()
        {
            var cells = _session.Litter.Pieces;
            while (_litter.Count < cells.Count)
            {
                var go = new GameObject("Basura");
                go.transform.SetParent(_root, false);
                _litter.Add(go.AddComponent<SpriteRenderer>());
            }

            for (var i = 0; i < _litter.Count; i++)
            {
                _litter[i].gameObject.SetActive(i < cells.Count);
                if (i >= cells.Count) continue;
                var roll = ParkGroundView.Hash(cells[i].x, cells[i].y);
                var y = cells[i].y + 0.2f + roll % 5 * SpriteSort.Pixel;
                _litter[i].sprite = _art.At(Litter, roll % _art.Count(Litter));
                _litter[i].transform.localPosition = new Vector3(cells[i].x + 0.5f + (roll % 7 - 3) * SpriteSort.Pixel, y, 0f);
                _litter[i].sortingOrder = SpriteSort.ForY(y);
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
