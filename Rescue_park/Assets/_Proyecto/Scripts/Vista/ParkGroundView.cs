using System.Collections.Generic;
using RescueRanch.Core;
using RescueRanch.Game;
using RescueRanch.Sanctuary;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RescueRanch.View
{
    /// El suelo del parque en un Tilemap: pasto con variaciones, suelo gastado en los recintos, camino y agua con autotile, y
    /// el agua animada. Se vuelve a pintar cuando cambia el parque, el nivel o la estación; solo escucha eventos.
    public class ParkGroundView : MonoBehaviour
    {
        [SerializeField] private ArtLibrary _art;
        [Tooltip("Segundos por cuadro del agua (3 cuadros)")]
        [SerializeField] private float _waterFrameSeconds = 0.35f;
        [Tooltip("1 de cada N casillas de pasto lleva flores")]
        [SerializeField] private int _flowerEvery = 9;
        [Tooltip("Casillas de pasto y bosque alrededor de la grilla: la cámara nunca ve el borde del mundo")]
        [SerializeField] private int _margin = 14;

        /// El borde de pasto y bosque alrededor de la grilla.
        public int Margin => _margin;

        private readonly Dictionary<Sprite, Tile> _tiles = new Dictionary<Sprite, Tile>();
        private readonly List<(Vector3Int cell, int index, int variant)> _water = new List<(Vector3Int, int, int)>();
        private SanctuarySession _session;
        private Tilemap _tilemap;
        private Season _season;
        private int _waterFrame;
        private float _waterTime;

        /// Conecta la vista con la partida y pinta el suelo.
        public void Bind(SanctuarySession session)
        {
            Unbind();
            _session = session;
            if (_tilemap == null)
            {
                var grid = new GameObject("Suelo").AddComponent<Grid>();
                grid.transform.SetParent(transform, false);
                var map = new GameObject("Tilemap");
                map.transform.SetParent(grid.transform, false);
                _tilemap = map.AddComponent<Tilemap>();
                map.AddComponent<TilemapRenderer>().sortingOrder = SpriteSort.Ground;
            }

            session.Editor.ItemPlaced += OnPlacement;
            session.Editor.ItemRemoved += OnPlacement;
            session.Editor.ItemMoved += OnMoved;
            session.Level.LevelChanged += OnLevelChanged;
            session.Clock.DayChanged += OnDayChanged;
            Redraw();
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (_session == null) return;
            _session.Editor.ItemPlaced -= OnPlacement;
            _session.Editor.ItemRemoved -= OnPlacement;
            _session.Editor.ItemMoved -= OnMoved;
            _session.Level.LevelChanged -= OnLevelChanged;
            _session.Clock.DayChanged -= OnDayChanged;
            _session = null;
        }

        private void Update()
        {
            if (_water.Count == 0) return;
            _waterTime += Time.deltaTime;
            if (_waterTime < _waterFrameSeconds) return;
            _waterTime = 0f;
            _waterFrame = (_waterFrame + 1) % 3;
            foreach (var (cell, index, variant) in _water) _tilemap.SetTile(cell, WaterTile(index, variant));
        }

        private void OnPlacement(PlacedItem placed)
        {
            if (placed.Item.Kind != ItemKind.Object) Redraw();
        }

        private void OnMoved(PlacedItem from, PlacedItem to) => OnPlacement(to);

        private void OnLevelChanged(int level) => Redraw();

        private void OnDayChanged(int day)
        {
            if (_session.Clock.Season != _season) Redraw();
        }

        /// Pinta todas las casillas (al cambiar el parque, no en cada cuadro).
        public void Redraw()
        {
            var grid = _session.Grid;
            _season = _session.Clock.Season;
            _water.Clear();
            var ground = _art.ForSeason("tiles/suelo", _season);
            var path = _art.ForSeason("tiles/camino", _season);
            var cells = new Vector3Int[(grid.Width + 2 * _margin) * (grid.Height + 2 * _margin)];
            var tiles = new TileBase[cells.Length];
            var i = 0;
            for (var x = -_margin; x < grid.Width + _margin; x++)
                for (var y = -_margin; y < grid.Height + _margin; y++, i++)
                {
                    cells[i] = new Vector3Int(x, y, 0);
                    var hash = Hash(x, y);
                    var inside = grid.IsInside(x, y);
                    var cell = inside ? grid.GetCell(x, y) : default;
                    if (IsPath(grid, x, y))
                    {
                        var mask = BlobTiles.Mask((nx, ny) => IsPath(grid, nx, ny), x, y);
                        tiles[i] = mask == BlobTiles.Full && hash % 3 == 0
                            ? TileFor(_art.At("tiles/camino_centro", hash / 3 % _art.Count("tiles/camino_centro")))
                            : TileFor(_art.At(path, BlobTiles.Index(mask)));
                    }
                    else if (inside && cell.Content == CellContent.Water)
                    {
                        var mask = BlobTiles.Mask((nx, ny) => grid.IsInside(nx, ny) && grid.GetCell(nx, ny).Content == CellContent.Water, x, y);
                        var variant = mask == BlobTiles.Full && hash % 2 == 0 ? hash / 2 % 4 : -1;
                        _water.Add((cells[i], BlobTiles.Index(mask), variant));
                        tiles[i] = WaterTile(BlobTiles.Index(mask), variant);
                    }
                    else if (inside && cell.EnclosureId != 0) tiles[i] = TileFor(_art.Get(ground, "pasto_gastado"));
                    else if (hash % _flowerEvery == 0) tiles[i] = TileFor(_art.Get(ground, $"pasto_flores{hash / _flowerEvery % 2}"));
                    else tiles[i] = TileFor(_art.Get(ground, $"pasto{hash % 4}"));
                }

            _tilemap.ClearAllTiles();
            _tilemap.SetTiles(cells, tiles);
        }

        /// Un número estable por casilla, para variar el pasto sin que cambie al volver a pintar.
        public static int Hash(int x, int y) => ((x * 73856093) ^ (y * 19349663)) & 0x7fffffff;

        /// Si la casilla se dibuja como camino: los de la grilla, los puentes y el camino que llega a la entrada desde afuera.
        public static bool IsPath(ParkGrid grid, int x, int y) =>
            grid.IsInside(x, y)
                ? grid.GetCell(x, y).Content == CellContent.Path || grid.GetCell(x, y).BridgeId != 0
                : x == grid.Entrance.x && y < grid.Entrance.y;

        private Tile WaterTile(int index, int variant) =>
            TileFor(variant >= 0 ? _art.At($"tiles/agua_centro_{_waterFrame}", variant) : _art.At($"tiles/agua_{_waterFrame}", index));

        private Tile TileFor(Sprite sprite)
        {
            if (_tiles.TryGetValue(sprite, out var tile)) return tile;
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            return _tiles[sprite] = tile;
        }
    }
}
