using System.Collections.Generic;
using RescueRanch.Core;
using RescueRanch.Sanctuary;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RescueRanch.View
{
    /// La vista previa del modo edición, como en docs/maquetas/arte/parque3_edicion.png: la rejilla del terreno abierto, la
    /// huella teñida con su borde (verde, amarilla o roja) y el objeto de verdad encima.
    public class PlacementPreview : MonoBehaviour
    {
        /// Lo que dice el color de la huella.
        public enum Tone { Fits, Warning, Blocked }

        private const string Sheet = "efectos/edicion";
        // El objeto más alto se reparte en estos órdenes; el borde va justo encima.
        private const int MaxGhostOrder = 1000;

        [SerializeField] private ArtLibrary _art;
        [Tooltip("Transparencia de las líneas de la rejilla")]
        [SerializeField] private float _gridAlpha = 0.18f;

        private readonly Dictionary<string, Tile> _tiles = new Dictionary<string, Tile>();
        private Transform _ghost;
        // Las capas de tiles: así cada línea calza con los píxeles de la grilla.
        private Tilemap _lines, _fill, _stripes, _border;

        /// Los sprites del objeto que se ve encima de la huella (para las pruebas).
        public int GhostSpriteCount => _ghost == null ? 0 : _ghost.childCount;
        /// El color de la huella.
        public Tone CurrentTone { get; private set; }

        /// Enciende la rejilla sobre las casillas abiertas de la grilla, sin la huella de la vez anterior.
        public void Show(ParkGrid grid)
        {
            if (_lines == null) Build();
            _lines.ClearAllTiles();
            for (var x = 0; x < grid.Width; x++)
                for (var y = 0; y < grid.Height; y++)
                    if (grid.IsOpen(x, y)) _lines.SetTile(new Vector3Int(x, y, 0), TileFor("rejilla"));
            ClearFootprint();
            ClearGhost();
            gameObject.SetActive(true);
        }

        /// Apaga todo.
        public void Hide() => gameObject.SetActive(false);

        /// Muestra placed en su casilla con ese color: lo que se colocaría (id 0) o lo que se está moviendo, con su id. Se llama
        /// solo cuando algo cambia, no en cada cuadro.
        public void Preview(ParkGrid grid, PlacedItem placed, Season season, Tone tone)
        {
            if (_lines == null) Build();
            CurrentTone = tone;
            var (border, fill) = Colors(tone);
            var item = placed.Item;
            DrawFootprint(new RectInt(placed.X, placed.Y, item.Width, item.Height), border, fill);
            ClearGhost();
            _ghost.localPosition = new Vector3(placed.X + item.Width / 2f, placed.Y, 0f);
            ItemDrawing.Draw(_ghost, _art, grid, placed, season);
            foreach (var renderer in _ghost.GetComponentsInChildren<SpriteRenderer>())
            {
                // La sombra ensuciaría el borde de la huella.
                if (renderer.sortingOrder == SpriteSort.Shadow)
                {
                    renderer.enabled = false;
                    continue;
                }

                // Sobre todo lo demás, pero con el mismo orden entre sus partes y bajo el borde.
                renderer.sortingOrder = SpriteSort.Overlay + 2 + Mathf.Clamp(renderer.sortingOrder - SpriteSort.ForY(placed.Y + item.Height), 0, MaxGhostOrder);
                if (tone == Tone.Blocked) renderer.color = Color.Lerp(Color.white, border, 0.25f);
            }
        }

        // Los hijos viejos se sueltan antes de borrarlos, que es diferido: así GhostSpriteCount cuenta solo los nuevos.
        private void ClearGhost()
        {
            for (var i = _ghost.childCount - 1; i >= 0; i--)
            {
                var child = _ghost.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
        }

        private void ClearFootprint()
        {
            _fill.ClearAllTiles();
            _stripes.ClearAllTiles();
            _border.ClearAllTiles();
        }

        private void DrawFootprint(RectInt area, Color border, Color fill)
        {
            ClearFootprint();
            _fill.color = fill;
            _border.color = border;
            foreach (var cell in area.allPositionsWithin)
            {
                _fill.SetTile((Vector3Int)cell, TileFor("relleno"));
                if (CurrentTone == Tone.Blocked) _stripes.SetTile((Vector3Int)cell, TileFor("rayas"));
                var sides = (cell.y == area.yMax - 1 ? EnclosureFence.North : 0) | (cell.x == area.xMax - 1 ? EnclosureFence.East : 0)
                    | (cell.y == area.yMin ? EnclosureFence.South : 0) | (cell.x == area.xMin ? EnclosureFence.West : 0);
                if (sides != 0) _border.SetTile((Vector3Int)cell, TileFor($"borde_{sides}"));
            }
        }

        // Borde y relleno, de la paleta: hoja 5 y agua m, amarillos D y C, y rojos t y w. Cada relleno lleva la transparencia con
        // que se separa del pasto y de los otros dos.
        private static (Color border, Color fill) Colors(Tone tone) => tone switch
        {
            Tone.Fits => (new Color32(0x2f, 0x66, 0x46, 255), new Color32(0x78, 0xc3, 0xcf, 115)),
            Tone.Warning => (new Color32(0xc9, 0x9a, 0x2e, 255), new Color32(0xf2, 0xc1, 0x4e, 153)),
            _ => (new Color32(0xa2, 0x3e, 0x3c, 255), new Color32(0xd9, 0x53, 0x4a, 166))
        };

        private void Build()
        {
            var grid = new GameObject("Casillas").AddComponent<Grid>();
            grid.transform.SetParent(transform, false);
            _lines = Layer(grid, "Rejilla", SpriteSort.OnGround + 1);
            _lines.color = new Color(1f, 1f, 1f, _gridAlpha);
            _fill = Layer(grid, "Relleno", SpriteSort.Overlay);
            _stripes = Layer(grid, "Rayas", SpriteSort.Overlay + 1);
            _stripes.color = new Color32(0xa2, 0x3e, 0x3c, 140);
            _border = Layer(grid, "Borde", SpriteSort.Overlay + 3 + MaxGhostOrder);
            _ghost = new GameObject("Objeto").transform;
            _ghost.SetParent(transform, false);
        }

        private static Tilemap Layer(Grid grid, string layerName, int order)
        {
            var map = new GameObject(layerName).AddComponent<Tilemap>();
            map.transform.SetParent(grid.transform, false);
            map.gameObject.AddComponent<TilemapRenderer>().sortingOrder = order;
            return map;
        }

        private Tile TileFor(string frame)
        {
            if (_tiles.TryGetValue(frame, out var tile)) return tile;
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = _art.Get(Sheet, frame);
            return _tiles[frame] = tile;
        }

        private void OnDestroy()
        {
            foreach (var tile in _tiles.Values) Destroy(tile);
        }
    }
}
