using System.Collections.Generic;
using RescueRanch.Core;
using RescueRanch.Exploration;
using UnityEngine;

namespace RescueRanch.View
{
    /// Dibuja el mapa fijo del bosque: el pasto, el sendero y la laguna (dibujados enteros por herramientas/arte/dibujar/bosque.py), y
    /// encima los árboles, las plantas y las ruinas. Alrededor sigue el bosque cerrado, para que la cámara nunca vea el borde. En
    /// invierno se cubre de nieve.
    public sealed class FieldMapView : MonoBehaviour
    {
        /// Casillas de sendero dibujadas a la izquierda del mapa (LEAD en bosque.py).
        public const int PathLead = 14;
        private const string Small = "objetos/bosque_chicos", Tall = "objetos/bosque_altos", Undergrowth = "tiles/sotobosque";
        private const int PassageLogs = 2;
        private const string Thicket = "objetos/matorral";
        // Las casillas de bosque alrededor del mapa: hasta donde llega el sendero dibujado.
        private const int Margin = PathLead;

        [SerializeField] private ArtLibrary _art;
        [SerializeField] private FeelSettings _feel;
        [SerializeField] private Transform _player;
        [SerializeField] private float _waterFrameSeconds = 0.35f;

        private readonly List<GameObject> _passage = new List<GameObject>();
        private SpriteRenderer _water;
        private Sprite[] _waterFrames;
        private Season _season;
        private float _time;
        private int _frame;

        /// Lo que deja ver a través de los árboles.
        public SeeThrough SeeThrough { get; private set; }

        /// Las casillas de la laguna con una de orilla alrededor: lo que ocupa su dibujo. Vacío si no hay agua.
        public static RectInt PondBox(ZoneMap map)
        {
            var box = new RectInt();
            foreach (var cell in map.Cells(ZoneMap.Water))
            {
                if (box.width == 0) box = new RectInt(cell.x - 1, cell.y - 1, 3, 3);
                box.SetMinMax(Vector2Int.Min(box.min, cell - Vector2Int.one), Vector2Int.Max(box.max, cell + 2 * Vector2Int.one));
            }

            return box;
        }

        /// Pinta el mapa en esa estación, en lugar de lo que hubiera. passageOpen: el árbol caído ya no está.
        public void Show(ZoneMap map, Season season, bool passageOpen)
        {
            foreach (Transform child in transform) Destroy(child.gameObject);
            _passage.Clear();
            _season = season;
            if (SeeThrough == null) SeeThrough = gameObject.AddComponent<SeeThrough>();
            SeeThrough.Clear();
            (SeeThrough.Feel, SeeThrough.Player) = (_feel, _player);
            PaintGround(map);
            foreach (var (cell, kind) in ForestLayout.Plant(map, Margin)) DrawTree(cell, kind);
            for (var x = 0; x < map.Width; x++)
                for (var y = 0; y < map.Height; y++)
                    DrawCell(map[x, y], x, y, passageOpen);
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
            var renderer = Draw(name, sprite, position, SpriteSort.ForY(position.y));
            if (shadow) SpriteSort.AddShadow(renderer.transform, _art, sprite.rect.width >= 32f);
            return renderer;
        }

        /// Prop de algo que se recoge o se usa: ningún árbol lo tapa.
        public SpriteRenderer UsefulProp(string name, Sprite sprite, Vector2 position, bool shadow = true)
        {
            var renderer = Prop(name, sprite, position, shadow);
            SeeThrough.Watch(renderer);
            return renderer;
        }

        private void Update()
        {
            if (_water == null || _season == Season.Winter) return;
            _time += Time.deltaTime;
            if (_time < _waterFrameSeconds) return;
            _time = 0f;
            _frame = (_frame + 1) % _waterFrames.Length;
            _water.sprite = _waterFrames[_frame];
        }

        private void PaintGround(ZoneMap map)
        {
            var ground = new GameObject("Suelo").AddComponent<GrassCarpet>();
            ground.transform.SetParent(transform, false);
            // La luz del bosque es otra paleta del mismo pasto; la nieve la tapa.
            var grass = _season == Season.Winter ? _art.ForSeason("tiles/pasto", _season) : "tiles/pasto_bosque";
            ground.Lay(_art.Get(grass, "pasto"), new RectInt(-Margin, -Margin, map.Width + 2 * Margin, map.Height + 2 * Margin));
            Draw("Sendero", _art.Get(_art.ForSeason("tiles/bosque_sendero", _season), "sendero"), new Vector2((map.Width - PathLead) / 2f, map.Height / 2f), SpriteSort.Trail);
            var box = PondBox(map);
            _water = null;
            if (box.width == 0) return;
            _waterFrames = _art.Sequence(_art.ForSeason("tiles/bosque_laguna", _season), "agua");
            _water = Draw("Laguna", _waterFrames[0], box.center, SpriteSort.Trail);
        }

        private void DrawTree(Vector2Int cell, TreeKind kind)
        {
            var roll = ForestLayout.Scramble(cell);
            var foot = new Vector2(cell.x + 0.5f + (roll % 7 - 3) * SpriteSort.Pixel, cell.y + 0.05f + roll / 7 % 5 * SpriteSort.Pixel);
            var shade = _art.ForSeason(Undergrowth, _season);
            Draw("Suelo del bosque", _art.At(shade, roll % _art.Count(shade)), foot + Vector2.up * 0.4f, SpriteSort.Ground);
            var sprite = kind switch
            {
                TreeKind.Thicket => Seasonal(Thicket, "matorral"),
                TreeKind.Leafy => _art.ForItem("Arbol", _season),
                TreeKind.TallPine => Seasonal(Tall, "pino_alto"),
                TreeKind.YoungPine => Seasonal(Tall, "pino_joven"),
                TreeKind.Araucaria => Seasonal(Tall, "araucaria"),
                _ => Seasonal(Tall, "pino")
            };
            var tree = Prop("Árbol", sprite, foot);
            SeeThrough.Add(tree, kind == TreeKind.Thicket ? _art.DrawnSize(Thicket).y : sprite.bounds.size.y);
        }

        private void DrawCell(char kind, int x, int y, bool passageOpen)
        {
            var center = new Vector2(x + 0.5f, y + 0.2f);
            switch (kind)
            {
                case ZoneMap.Araucaria: CanCover(Prop("Araucaria", Seasonal(Tall, "araucaria"), center)); break;
                case ZoneMap.Fern: Prop("Helecho", Seasonal(Small, "helecho"), center); break;
                case ZoneMap.Mushrooms: Prop("Hongos", Seasonal(Small, "hongos_del_bosque"), center); break;
                case ZoneMap.Bamboo: CanCover(Prop("Bambú", Seasonal("objetos/bambu", "bambu"), center)); break;
                case ZoneMap.RuinsCorner: CanCover(Prop("Invernadero", Seasonal("objetos/invernadero", "invernadero"), new Vector2(x + 3f, y), false)); break;
                // Un tronco por cada par de casillas.
                case ZoneMap.Debris when !passageOpen && x % PassageLogs == 1:
                    _passage.Add(UsefulProp("Árbol caído", Seasonal("objetos/tronco_caido", "tronco_caido"), new Vector2(x + 1f, y + 0.1f)).gameObject);
                    break;
            }
        }

        private void CanCover(SpriteRenderer prop) => SeeThrough.Add(prop, prop.sprite.bounds.size.y);

        private Sprite Seasonal(string sheet, string frame) => _art.Get(_art.ForSeason(sheet, _season), frame);

        private SpriteRenderer Draw(string name, Sprite sprite, Vector2 position, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.transform.localPosition = position;
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
