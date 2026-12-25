using System.Collections.Generic;
using RescueRanch.Core;
using RescueRanch.Game;
using RescueRanch.Sanctuary;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RescueRanch.View
{
    /// El suelo del parque: el pasto abajo (GrassCarpet) y, en un Tilemap, el suelo gastado de los recintos, el camino y el agua con
    /// autotile, y el agua animada. Se vuelve a pintar cuando cambia el parque, el nivel o la estación; solo escucha eventos.
    public class ParkGroundView : MonoBehaviour
    {
        [SerializeField] private ArtLibrary _art;
        [Tooltip("Segundos por cuadro del agua (3 cuadros)")]
        [SerializeField] private float _waterFrameSeconds = 0.35f;
        [Tooltip("Casillas de pasto y bosque alrededor de la grilla: la cámara nunca ve el borde del mundo")]
        [SerializeField] private int _margin = 14;

        /// El borde de pasto y bosque alrededor de la grilla.
        public int Margin => _margin;

        private const string Worn = "tiles/gastado";
        // El sendero que cruza el patio, desde el camino de la entrada hasta la puerta de donde duerme el jugador.
        private const int YardPathEnd = 10;
        // El camino de la reserva llega hasta la reja vieja. Al otro lado lo tapó el pasto: solo quedan unas manchas de tierra gastada.
        private static readonly RectInt GateTrail = new RectInt(5, 1 - ParkGrid.YardDepth, 2, 1);
        private static readonly RectInt OldTrail = new RectInt(5, 3 - ParkGrid.YardDepth, 2, ParkGrid.YardDepth - 3);

        private readonly Dictionary<(Sprite sprite, Vector3 scale), Tile> _tiles = new Dictionary<(Sprite sprite, Vector3 scale), Tile>();
        private readonly List<(Vector3Int cell, int index, int variant)> _water = new List<(Vector3Int, int, int)>();
        private SanctuarySession _session;
        private bool _subscribed;
        private Tilemap _tilemap;
        private GrassCarpet _grass;
        private Season _season;
        // Las hojas de los 3 cuadros del agua, armadas una vez.
        private static readonly string[] WaterSheets = { "tiles/agua_0", "tiles/agua_1", "tiles/agua_2" };
        private static readonly string[] WaterCenterSheets = { "tiles/agua_centro_0", "tiles/agua_centro_1", "tiles/agua_centro_2" };
        private int _waterFrame;
        private float _waterTime;
        private Vector3Int[] _waterCells = System.Array.Empty<Vector3Int>();
        private TileBase[] _waterTiles = System.Array.Empty<TileBase>();

        /// Conecta la vista con la partida y pinta el suelo.
        public void Bind(SanctuarySession session)
        {
            Unsubscribe();
            _session = session;
            if (_tilemap == null)
            {
                var grid = new GameObject("Suelo").AddComponent<Grid>();
                grid.transform.SetParent(transform, false);
                _grass = grid.gameObject.AddComponent<GrassCarpet>();
                var map = new GameObject("Tilemap");
                map.transform.SetParent(grid.transform, false);
                _tilemap = map.AddComponent<Tilemap>();
                map.AddComponent<TilemapRenderer>().sortingOrder = SpriteSort.Ground;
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
            _session.Editor.ItemPlaced += OnPlacement;
            _session.Editor.ItemRemoved += OnPlacement;
            _session.Editor.ItemMoved += OnMoved;
            _session.Level.LevelChanged += OnLevelChanged;
            _session.Clock.DayChanged += OnDayChanged;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            _session.Editor.ItemPlaced -= OnPlacement;
            _session.Editor.ItemRemoved -= OnPlacement;
            _session.Editor.ItemMoved -= OnMoved;
            _session.Level.LevelChanged -= OnLevelChanged;
            _session.Clock.DayChanged -= OnDayChanged;
        }

        private void Update()
        {
            // En invierno el agua está congelada y no se anima
            if (_water.Count == 0 || _season == Season.Winter) return;
            _waterTime += Time.deltaTime;
            if (_waterTime < _waterFrameSeconds) return;
            _waterTime = 0f;
            _waterFrame = (_waterFrame + 1) % 3;
            if (_waterCells.Length != _water.Count)
            {
                _waterCells = new Vector3Int[_water.Count];
                _waterTiles = new TileBase[_water.Count];
            }

            for (var i = 0; i < _water.Count; i++)
            {
                _waterCells[i] = _water[i].cell;
                _waterTiles[i] = WaterTile(_water[i].index, _water[i].variant);
            }

            _tilemap.SetTiles(_waterCells, _waterTiles);
        }

        private void OnPlacement(PlacedItem placed)
        {
            // El arco y la entrada decorada son objetos, pero su suelo es camino.
            if (placed.Item.Kind != ItemKind.Object || placed.Item.CountsAsPath) Redraw();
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
            if (_season == Season.Winter) _waterFrame = 0;
            var area = new RectInt(-_margin, -_margin, grid.Width + 2 * _margin, grid.Height + 2 * _margin);
            _grass.Lay(_art.Get(_art.ForSeason("tiles/pasto", _season), "pasto"), area);
            var cells = new Vector3Int[area.width * area.height];
            var tiles = new TileBase[cells.Length];
            var i = 0;
            for (var x = area.xMin; x < area.xMax; x++)
                for (var y = area.yMin; y < area.yMax; y++, i++)
                {
                    cells[i] = new Vector3Int(x, y, 0);
                    var hash = Hash(x, y);
                    var inside = grid.IsInside(x, y);
                    var cell = inside ? grid.GetCell(x, y) : default;
                    if (IsPath(grid, x, y))
                    {
                        var mask = BlobTiles.Mask((nx, ny) => IsPath(grid, nx, ny) || IsBridge(grid, nx, ny), x, y);
                        var (edges, centers) = _art.PathSheets(inside ? grid.GetPlacement(cell.PlacementId)?.Item.Id : null);
                        tiles[i] = mask == BlobTiles.Full && hash % 3 == 0
                            ? TileFor(_art.At(_art.ForSeason(centers, _season), hash / 3 % _art.Count(centers)))
                            // La mitad de los tramos rectos de tierra va en espejo, para que el borde no repita el mismo diente. Los adoquines solo calzan sin voltear.
                            : TileFor(_art.At(_art.ForSeason(edges, _season), BlobTiles.Index(mask)), edges == _art.PathSheets(null).edges && Pick(hash, 2) != 0 ? BlobTiles.Mirror(mask) : Vector3.one);
                    }
                    else if (inside && cell.Content == CellContent.Water)
                    {
                        var mask = BlobTiles.Mask((nx, ny) => grid.IsInside(nx, ny) && grid.GetCell(nx, ny).Content == CellContent.Water, x, y);
                        var variant = mask == BlobTiles.Full && hash % 2 == 0 ? hash / 2 % 4 : -1;
                        _water.Add((cells[i], BlobTiles.Index(mask), variant));
                        tiles[i] = WaterTile(BlobTiles.Index(mask), variant);
                    }
                    else if (OldTrail.Contains(new Vector2Int(x, y))) tiles[i] = TileFor(_art.At(Worn, _art.Count(Worn) - 1 - Pick(hash, 2)));
                    else if (inside && cell.EnclosureId != 0) tiles[i] = TileFor(_art.At(Worn, Pick(hash, _art.Count(Worn))));
                }

            _tilemap.ClearAllTiles();
            _tilemap.SetTiles(cells, tiles);
        }

        /// Un número estable por casilla, para variar el dibujo sin que cambie al volver a pintar.
        public static int Hash(int x, int y) => ((x * 73856093) ^ (y * 19349663)) & 0x7fffffff;

        // Los bits bajos del hash se repiten cada pocas casillas: se usan los del medio, para que no se vea un patrón.
        private static int Pick(int hash, int count) => (hash >> 8) % count;

        /// Si la casilla se dibuja como camino: los de la grilla, el que llega a la entrada desde afuera, el sendero del patio y el tramo hasta la reja vieja. El
        /// puente no: lo dibuja ParkObjectsView, con el agua debajo.
        public static bool IsPath(ParkGrid grid, int x, int y)
        {
            if (grid.IsInside(x, y)) return grid.GetCell(x, y).Content == CellContent.Path;
            return (x == grid.Entrance.x && y < grid.Entrance.y) || (y == -ParkGrid.YardDepth && x > grid.Entrance.x && x <= YardPathEnd) ||
                   (x == YardPathEnd && y == 1 - ParkGrid.YardDepth) || GateTrail.Contains(new Vector2Int(x, y));
        }

        private static bool IsBridge(ParkGrid grid, int x, int y) => grid.IsInside(x, y) && grid.GetCell(x, y).BridgeId != 0;

        private Tile WaterTile(int index, int variant) =>
            TileFor(variant >= 0 ? _art.At(_art.ForSeason(WaterCenterSheets[_waterFrame], _season), variant) : _art.At(_art.ForSeason(WaterSheets[_waterFrame], _season), index));

        private Tile TileFor(Sprite sprite) => TileFor(sprite, Vector3.one);

        private Tile TileFor(Sprite sprite, Vector3 scale)
        {
            if (_tiles.TryGetValue((sprite, scale), out var tile)) return tile;
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.transform = Matrix4x4.Scale(scale);
            return _tiles[(sprite, scale)] = tile;
        }
    }
}
