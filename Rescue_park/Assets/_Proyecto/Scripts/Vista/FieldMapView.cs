using System.Collections.Generic;
using RescueRanch.Core;
using RescueRanch.Exploration;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RescueRanch.View
{
    /// Dibuja el mapa fijo del bosque: suelo, sendero y laguna en un Tilemap, y encima los árboles, las plantas y las ruinas.
    /// Alrededor sigue el bosque cerrado, para que la cámara nunca vea el borde. En invierno se cubre de nieve.
    public sealed class FieldMapView : MonoBehaviour
    {
        private const string Small = "objetos/bosque_chicos";
        private const string Tall = "objetos/bosque_altos";
        private const int PassageLogs = 2;

        [SerializeField] private ArtLibrary _art;
        [Tooltip("Casillas de bosque alrededor del mapa")]
        [SerializeField] private int _margin = 14;
        [SerializeField] private float _waterFrameSeconds = 0.35f;

        private readonly Dictionary<Sprite, Tile> _tiles = new Dictionary<Sprite, Tile>();
        private readonly List<GameObject> _passage = new List<GameObject>();
        private Vector3Int[] _waterCells;
        private TileBase[][] _waterFrames;
        private ZoneMap _map;
        private Vector2Int _entrance;
        private Season _season;
        private Tilemap _tilemap;
        private float _time;
        private int _frame;

        /// Pinta el mapa en esa estación, en lugar de lo que hubiera. passageOpen: el árbol caído ya no está.
        public void Show(ZoneMap map, Season season, bool passageOpen)
        {
            foreach (Transform child in transform) Destroy(child.gameObject);
            _passage.Clear();
            (_map, _season, _entrance) = (map, season, map.Cells(ZoneMap.Entrance)[0]);
            var grid = new GameObject("Suelo").AddComponent<Grid>();
            grid.transform.SetParent(transform, false);
            var ground = new GameObject("Tilemap");
            ground.transform.SetParent(grid.transform, false);
            _tilemap = ground.AddComponent<Tilemap>();
            ground.AddComponent<TilemapRenderer>().sortingOrder = SpriteSort.Ground;
            PaintGround();
            PaintWater();
            for (var x = -_margin; x < map.Width + _margin; x++)
                for (var y = -_margin; y < map.Height + _margin; y++)
                    DrawCell(x, y, passageOpen);
        }

        /// Se despejó el árbol caído.
        public void OpenPassage()
        {
            foreach (var log in _passage) Destroy(log);
            _passage.Clear();
        }

        /// Un objeto del mapa con su sombra, ordenado por su Y; position es donde toca el suelo.
        public SpriteRenderer Prop(string name, Sprite sprite, Vector2 position, bool shadow = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = position;
            if (shadow) SpriteSort.AddShadow(go.transform, _art, sprite.rect.width >= 32f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = SpriteSort.ForY(position.y);
            return renderer;
        }

        private void Update()
        {
            if (_waterCells == null || _season == Season.Winter) return;
            _time += Time.deltaTime;
            if (_time < _waterFrameSeconds) return;
            _time = 0f;
            _frame = (_frame + 1) % _waterFrames.Length;
            _tilemap.SetTiles(_waterCells, _waterFrames[_frame]);
        }

        // La luz del bosque es otra paleta de las mismas hojas; la nieve la tapa.
        private string Sheet(string name)
        {
            if (_season == Season.Winter) return _art.ForSeason(name, _season);
            return _art.Has(name + "_bosque") ? name + "_bosque" : name;
        }

        private bool IsPath(int x, int y) => _map[x, y] == ZoneMap.Path || _map[x, y] == ZoneMap.Entrance || (y == _entrance.y && x < _entrance.x);

        private bool IsWater(int x, int y) => _map[x, y] == ZoneMap.Water;

        private void PaintGround()
        {
            var (edges, centers, grass) = (Sheet("tiles/camino"), Sheet("tiles/camino_centro"), Sheet("tiles/suelo"));
            for (var x = -_margin; x < _map.Width + _margin; x++)
                for (var y = -_margin; y < _map.Height + _margin; y++)
                {
                    var hash = ParkGroundView.Hash(x, y);
                    Sprite sprite;
                    if (IsPath(x, y))
                    {
                        var mask = BlobTiles.Mask(IsPath, x, y);
                        sprite = mask == BlobTiles.Full ? _art.At(centers, hash % _art.Count(centers)) : _art.At(edges, BlobTiles.Index(mask));
                    }
                    else sprite = hash % 11 == 0 ? _art.Get(grass, $"pasto_flores{hash / 11 % 2}") : _art.Get(grass, $"pasto{hash % 4}");

                    _tilemap.SetTile(new Vector3Int(x, y, 0), TileFor(sprite));
                }
        }

        private void PaintWater()
        {
            var cells = _map.Cells(ZoneMap.Water);
            if (cells.Count == 0) return;
            _waterCells = cells.ConvertAll(c => new Vector3Int(c.x, c.y, 0)).ToArray();
            _waterFrames = new TileBase[_season == Season.Winter ? 1 : 3][];
            for (var f = 0; f < _waterFrames.Length; f++)
            {
                var sheet = Sheet($"tiles/agua_{f}");
                _waterFrames[f] = cells.ConvertAll<TileBase>(c => TileFor(_art.At(sheet, BlobTiles.Index(BlobTiles.Mask(IsWater, c.x, c.y))))).ToArray();
            }

            _tilemap.SetTiles(_waterCells, _waterFrames[0]);
        }

        private void DrawCell(int x, int y, bool passageOpen)
        {
            var center = new Vector2(x + 0.5f, y + 0.2f);
            switch (_map[x, y])
            {
                case ZoneMap.Tree:
                    if (!IsPath(x, y)) DrawTree(x, y);
                    break;
                case ZoneMap.Araucaria: Prop("Araucaria", _art.Get(Tall, "araucaria"), center); break;
                case ZoneMap.Fern: Prop("Helecho", _art.Get(Small, "helecho"), center); break;
                case ZoneMap.Mushrooms: Prop("Hongos", _art.Get(Small, "hongos_del_bosque"), center); break;
                case ZoneMap.Bamboo: Prop("Bambú", _art.Get("objetos/bambu", "bambu"), center); break;
                case ZoneMap.RuinsCorner: Prop("Invernadero", _art.Get("objetos/invernadero", "invernadero"), new Vector2(x + 3f, y), false); break;
                // Un tronco por cada par de casillas.
                case ZoneMap.Debris when !passageOpen && x % PassageLogs == 1:
                    _passage.Add(Prop("Árbol caído", _art.Get("objetos/tronco_caido", "tronco_caido"), new Vector2(x + 1f, y + 0.1f)).gameObject);
                    break;
            }
        }

        // Un pino cada dos casillas, corrido hasta media: el bosque se ve cerrado sin quedar en filas. En la orilla van todos, para
        // que se vea dónde no se pasa.
        private void DrawTree(int x, int y)
        {
            var edge = _map.IsWalkable(x, y - 1, true) || _map.IsWalkable(x, y + 1, true) || _map.IsWalkable(x - 1, y, true) || _map.IsWalkable(x + 1, y, true);
            // Que los de adelante no tapen el sendero por donde se entra.
            if (x < 2 && (IsPath(x, y + 1) || IsPath(x, y + 2) || IsPath(x, y + 3))) return;
            if ((x + y) % 2 != 0 || (!edge && y % 2 != 0)) return;
            var hash = ParkGroundView.Hash(x, y);
            var sprite = hash % 5 == 0 ? _art.ForItem("Arbol", _season) : _art.Get(Tall, "pino");
            Prop("Árbol", sprite, new Vector2(x + 0.35f + hash % 3 * 0.15f, y + 0.05f + hash % 4 * 0.1f));
        }

        private Tile TileFor(Sprite sprite)
        {
            if (_tiles.TryGetValue(sprite, out var tile)) return tile;
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            return _tiles[sprite] = tile;
        }
    }
}
