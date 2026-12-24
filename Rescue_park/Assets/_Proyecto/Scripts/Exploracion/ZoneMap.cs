using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RescueRanch.Exploration
{
    /// El mapa fijo del bosque o de la selva, escrito en texto (Datos/Mapas/*.txt): un carácter por casilla, con la primera línea
    /// arriba. Los caracteres están explicados al comienzo de cada archivo, en líneas que empiezan con ';'.
    public sealed class ZoneMap
    {
        public const char Grass = '.', Path = '=', Water = '~', Tree = '#', Araucaria = 'A', Entrance = 'I', Debris = 'T', Ruins = 'g', RuinsCorner = 'G',
            Daily = 'x', Berry = 'b', Herb = 'h', Branch = 'l', Stone = 'p', Fern = 'f', Mushrooms = 'o', Bamboo = 'B';

        // Medio ancho de los pies: el personaje no se mete de lado en un árbol.
        private const float FootHalfWidth = 0.25f;
        private const string Blocked = "#AgGB";
        private const string InUse = "bhlpxT123456789";

        private readonly string[] _rows;
        private Vector2Int _entrance;

        private ZoneMap(string[] rows) => _rows = rows;

        public int Width => _rows[0].Length;
        public int Height => _rows.Length;

        /// En invierno la laguna se congela y se cruza caminando (decisión 23).
        public bool Frozen { get; set; }

        /// La casilla (0, 0) es la de abajo a la izquierda. Afuera del mapa todo es bosque cerrado.
        public char this[int x, int y] => x < 0 || y < 0 || x >= Width || y >= Height ? Tree : _rows[Height - 1 - y][x];

        public static ZoneMap Parse(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var rows = text.Split('\n').Select(l => l.TrimEnd('\r', ' ')).Where(l => l.Length > 0 && l[0] != ';').ToArray();
            if (rows.Length == 0) throw new FormatException("El mapa está vacío");
            var uneven = Array.FindIndex(rows, r => r.Length != rows[0].Length);
            if (uneven >= 0) throw new FormatException($"La fila {uneven + 1} del mapa mide {rows[uneven].Length} y la primera, {rows[0].Length}");
            var map = new ZoneMap(rows);
            var entrances = map.Cells(Entrance);
            if (entrances.Count != 1) throw new FormatException("El mapa necesita una entrada (I)");
            map._entrance = entrances[0];
            return map;
        }

        /// Si por ahí va el sendero, contando el tramo que sale del mapa por la entrada.
        public bool IsPath(int x, int y) => this[x, y] == Path || (y == _entrance.y && x <= _entrance.x);

        /// Si ahí puede haber algo que se recoge, un animal que rescatar o el árbol caído.
        public bool IsInUse(int x, int y) => InUse.IndexOf(this[x, y]) >= 0;

        /// Las casillas con ese carácter, de abajo hacia arriba.
        public List<Vector2Int> Cells(char kind)
        {
            var cells = new List<Vector2Int>();
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                    if (this[x, y] == kind) cells.Add(new Vector2Int(x, y));
            return cells;
        }

        /// La casilla del animal de esa misión (el número está escrito en el mapa).
        public Vector2Int MissionCell(int mission) => Cells((char)('0' + mission))[0];

        /// La casilla del rescate número index de ese día: distinta de los otros del día y de la del día anterior.
        public Vector2Int DailyCell(int day, int index)
        {
            var cells = Cells(Daily);
            return cells[(day + index * 2) % cells.Count];
        }

        /// Si se puede pisar. passageOpen: ya se despejó el árbol caído (T).
        public bool IsWalkable(int x, int y, bool passageOpen)
        {
            var kind = this[x, y];
            if (kind == Water) return Frozen;
            return kind == Debris ? passageOpen : Blocked.IndexOf(kind) < 0;
        }

        /// Un lugar donde pararse a 2 casillas de ese punto (primero a la izquierda y abajo), o null si no hay.
        public Vector2? SpotBeside(Vector2 point)
        {
            foreach (var offset in new[] { Vector2.left, Vector2.down, Vector2.right, Vector2.up })
            {
                var spot = point + offset * 2f;
                if (IsWalkable(Mathf.FloorToInt(spot.x), Mathf.FloorToInt(spot.y), false)) return spot;
            }

            return null;
        }

        /// A dónde llega quien va de from a to: contra un obstáculo sigue de lado en vez de trabarse.
        public Vector2 Slide(Vector2 from, Vector2 to, bool passageOpen)
        {
            var next = new Vector2(to.x, from.y);
            if (!Fits(next, passageOpen)) next.x = from.x;
            var up = new Vector2(next.x, to.y);
            return Fits(up, passageOpen) ? up : next;
        }

        private bool Fits(Vector2 p, bool passageOpen) =>
            IsWalkable(Mathf.FloorToInt(p.x - FootHalfWidth), Mathf.FloorToInt(p.y), passageOpen)
            && IsWalkable(Mathf.FloorToInt(p.x + FootHalfWidth), Mathf.FloorToInt(p.y), passageOpen);
    }
}
