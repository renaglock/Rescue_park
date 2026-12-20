using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// La grilla del parque. Validate es la única regla de colocación: la usan la vista previa,
    /// la colocación, el movimiento y la carga de la partida.
    public class ParkGrid
    {
        private readonly Cell[,] _cells;
        private readonly Dictionary<int, PlacedItem> _placements = new Dictionary<int, PlacedItem>();
        private readonly Dictionary<string, int> _countById = new Dictionary<string, int>();
        private int _nextId = 1;

        /// Grilla vacía de width × height casillas.
        public ParkGrid(int width, int height)
        {
            if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width));
            Width = width;
            Height = height;
            _cells = new Cell[width, height];
            OpenWidth = width;
            OpenHeight = height;
        }

        public int Width { get; }
        public int Height { get; }
        /// La entrada del parque, desde donde caminan los visitantes: la esquina (0, 0), terreno abierto en todos los niveles.
        public Vector2Int Entrance => Vector2Int.zero;

        /// Terreno abierto: un rectángulo desde la esquina (0, 0). Crece con el nivel del parque.
        public int OpenWidth { get; private set; }
        /// Alto del terreno abierto.
        public int OpenHeight { get; private set; }

        /// Las áreas extra compradas en la Reserva, abiertas además del rectángulo del nivel.
        public IReadOnlyList<RectInt> ExtraAreas => _extraAreas;

        private readonly List<RectInt> _extraAreas = new List<RectInt>();

        /// Fija el terreno abierto. Falla si dejaría afuera algo ya colocado (al cargar se fija antes de colocar).
        public void SetOpenArea(int width, int height)
        {
            if (width < 1 || width > Width) throw new ArgumentOutOfRangeException(nameof(width), $"El terreno va de 1 a {Width} de ancho");
            if (height < 1 || height > Height) throw new ArgumentOutOfRangeException(nameof(height), $"El terreno va de 1 a {Height} de alto");
            foreach (var p in _placements.Values)
                if (!IsOpenArea(p.X, p.Y, p.Item.Width, p.Item.Height, width, height))
                    throw new InvalidOperationException($"{p.Item.Id} #{p.Id} quedaría fuera del terreno {width}x{height}");
            OpenWidth = width;
            OpenHeight = height;
        }

        /// Abre un área extra (se compra en la Reserva). Tiene que caber en la grilla.
        public void AddOpenArea(RectInt area)
        {
            if (area.xMin < 0 || area.yMin < 0 || area.xMax > Width || area.yMax > Height || area.width < 1 || area.height < 1)
                throw new ArgumentOutOfRangeException(nameof(area), $"El área {area} no cabe en la grilla {Width}x{Height}");
            _extraAreas.Add(area);
        }

        /// Si la casilla es terreno abierto: el rectángulo del nivel o un área extra.
        public bool IsOpen(int x, int y) => IsInside(x, y) && IsOpen(x, y, OpenWidth, OpenHeight);

        private bool IsOpen(int x, int y, int openWidth, int openHeight)
        {
            if (x < openWidth && y < openHeight) return true;
            foreach (var area in _extraAreas)
                if (area.Contains(new Vector2Int(x, y))) return true;
            return false;
        }

        // Todas las casillas del rectángulo abiertas; lo común (dentro del terreno del nivel) sale sin recorrerlas.
        private bool IsOpenArea(int x, int y, int width, int height, int openWidth, int openHeight)
        {
            if (x + width <= openWidth && y + height <= openHeight) return true;
            for (var cx = x; cx < x + width; cx++)
                for (var cy = y; cy < y + height; cy++)
                    if (!IsOpen(cx, cy, openWidth, openHeight)) return false;
            return true;
        }

        /// Ordenados por id, para que el guardado y las comparaciones sean estables.
        public IEnumerable<PlacedItem> Placements => _placements.Values.OrderBy(p => p.Id);

        /// Si la casilla está dentro de la grilla.
        public bool IsInside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        /// Lo que tiene encima la casilla.
        public Cell GetCell(int x, int y) => _cells[x, y];

        /// El objeto con ese id, o null.
        public PlacedItem GetPlacement(int id) => _placements.TryGetValue(id, out var p) ? p : null;

        /// Lo que se quitaría al tocar la casilla: primero el puente, después el objeto y al final su recinto.
        public PlacedItem GetPlacementAt(int x, int y)
        {
            if (!IsInside(x, y)) return null;
            var cell = _cells[x, y];
            if (cell.BridgeId != 0) return GetPlacement(cell.BridgeId);
            return GetPlacement(cell.PlacementId != 0 ? cell.PlacementId : cell.EnclosureId);
        }

        /// Si los visitantes pueden pisar la casilla: caminos, puentes y objetos que cuentan como camino.
        public bool IsWalkable(int x, int y) => IsInside(x, y) && (_cells[x, y].Content == CellContent.Path || _cells[x, y].BridgeId != 0);

        /// Cuántos objetos con ese id hay colocados.
        public int CountOf(string itemId) => _countById.TryGetValue(itemId, out var n) ? n : 0;

        /// Lo que está dentro del recinto (según su casilla de arriba a la izquierda), sin el recinto.
        public IEnumerable<PlacedItem> ItemsInEnclosure(int enclosureId)
        {
            return Placements.Where(p => p.Item.Kind != ItemKind.Enclosure && _cells[p.X, p.Y].EnclosureId == enclosureId);
        }

        /// Si el objeto cabe en (x, y) con esas monedas; si no, el motivo. replacingPaths: la entrada decorada no choca con los
        /// caminos que reemplaza (EntranceRules.ReplacedBy), porque el editor los quita al colocarla; colocar sin el editor, mover y cargar no.
        /// giftsInHand: cuántos quedan en el inventario de ese regalo de amistad, que se coloca solo si hay uno (decisiones.md, 12);
        /// mover y cargar no lo cuentan, porque ya estaba colocado.
        public EditError Validate(ItemDefinition item, int x, int y, int coins, bool replacingPaths = false, int giftsInHand = int.MaxValue)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (x < 0 || y < 0 || x + item.Width > Width || y + item.Height > Height) return EditError.OutOfBounds;
            if (!IsOpenArea(x, y, item.Width, item.Height, OpenWidth, OpenHeight)) return EditError.OutsideTerrain;
            if (item.Id == EntranceRules.DecoratedEntranceItem && (x != Entrance.x || y != Entrance.y)) return EditError.EntranceOnly;
            if (item.MaxPerPark > 0 && CountOf(item.Id) >= item.MaxPerPark) return EditError.OnePerPark;

            var replaced = replacingPaths ? EntranceRules.ReplacedBy(this, item, x, y) : Array.Empty<PlacedItem>();
            var occupied = false;
            var water = false;
            var crossesFence = false;
            var enclosure = _cells[x, y].EnclosureId;
            for (var cx = x; cx < x + item.Width; cx++)
                for (var cy = y; cy < y + item.Height; cy++)
                {
                    var cell = _cells[cx, cy];
                    var isReplaced = replaced.Count > 0 && replaced.Any(p => p.Id == cell.PlacementId);
                    if (!isReplaced && (cell.Content == CellContent.Object || cell.Content == CellContent.Path || cell.BridgeId != 0)) occupied = true;
                    else if (cell.Content == CellContent.Water) water = true;

                    // Un recinto no pisa otro; un objeto queda todo adentro o todo afuera de un recinto.
                    if (item.Kind == ItemKind.Enclosure) occupied |= cell.EnclosureId != 0;
                    else crossesFence |= cell.EnclosureId != enclosure;
                }

            if (occupied) return EditError.Occupied;
            // El puente pide agua debajo; todo lo demás, que no la haya.
            if (item.Kind == ItemKind.Bridge && !water) return EditError.NeedsWater;
            if (item.Kind != ItemKind.Bridge && water) return EditError.Water;
            if (crossesFence) return EditError.CrossesFence;
            if (enclosure != 0 && item.Kind != ItemKind.Enclosure && !item.GoesInsideEnclosures) return EditError.OutsideEnclosuresOnly;
            if (coins < item.Cost) return EditError.NotEnoughCoins;
            if (item.IsGift && giftsInHand < 1) return EditError.NoGiftLeft;
            return EditError.None;
        }

        /// Coloca sin cobrar: las monedas las maneja ParkEditor. id > 0 solo al deshacer o al cargar.
        public PlacedItem Place(ItemDefinition item, int x, int y, int paidCost, int id = 0)
        {
            var error = Validate(item, x, y, int.MaxValue);
            if (error != EditError.None) throw new InvalidOperationException($"No se puede colocar {item.Id} en ({x},{y}): {error}");
            if (id <= 0) id = _nextId;
            if (_placements.ContainsKey(id)) throw new InvalidOperationException($"El id {id} ya existe");
            _nextId = Math.Max(_nextId, id + 1);

            var placed = new PlacedItem(id, item, x, y, paidCost);
            _placements.Add(id, placed);
            _countById[item.Id] = CountOf(item.Id) + 1;
            SetCells(placed, true);
            return placed;
        }

        /// Si se puede quitar, sin contar los animales (eso lo revisa ParkEditor). keepAccess: GDD, nunca se bloquea el parque, y
        /// la clínica no se quita (decisiones.md, 1); solo deshacer lo apaga, porque vuelve a un estado que ya existió.
        public EditError CanRemove(int id, bool keepAccess = true)
        {
            var placed = GetPlacement(id);
            if (placed == null) return EditError.NothingToRemove;
            // La clínica solo se mueve (decisiones.md, 1); deshacer sí la quita, porque vuelve a un parque que ya existió.
            if (keepAccess && placed.Item.Id == ParkServices.ClinicItem) return EditError.ClinicCannotBeRemoved;
            if (placed.Item.Kind == ItemKind.Enclosure && ItemsInEnclosure(id).Any()) return EditError.EnclosureNotEmpty;
            if (placed.Item.Kind == ItemKind.Water && HasBridgeOver(placed)) return EditError.HoldsBridge;
            // Solo quitar algo que se camina puede cortar el paso; quitar un destino no le quita acceso a los demás.
            if (keepAccess && IsWalkableItem(placed.Item) && LostAccess(ParkPaths.AccessibleTargets(this), ParkPaths.AccessibleTargets(this, id), id))
                return EditError.BlocksPath;
            return EditError.None;
        }

        /// Quita el objeto; falla si CanRemove no lo permite (keepAccess en false salta también la regla de la clínica).
        public PlacedItem Remove(int id, bool keepAccess = true)
        {
            var error = CanRemove(id, keepAccess);
            if (error != EditError.None) throw new InvalidOperationException($"No se puede quitar {id}: {error}");
            return RemoveUnchecked(id);
        }

        /// Mueve el objeto para que su esquina quede en (x, y); un recinto se lleva todo lo de adentro.
        /// Con commit en false solo responde si se puede (la vista previa). Si no se puede, nada cambia.
        /// keepAccess: no deja sin camino a un destino que lo tenía (solo deshacer lo apaga).
        public EditError Move(int id, int x, int y, bool commit, List<(PlacedItem from, PlacedItem to)> moved = null, bool keepAccess = true)
        {
            var main = GetPlacement(id);
            if (main == null) return EditError.NothingToRemove;
            // Lo que impide quitarlo también impide moverlo, salvo tener cosas adentro: se mueven con él.
            if (main.Item.Kind == ItemKind.Water && HasBridgeOver(main)) return EditError.HoldsBridge;
            // Solo puede cortar el paso mover algo que se camina o un destino (un árbol nunca va sobre un camino).
            var before = keepAccess && (IsWalkableItem(main.Item) || ParkPaths.NeedsVisitorAccess(main.Item)) ? ParkPaths.AccessibleTargets(this) : null;

            int dx = x - main.X, dy = y - main.Y;
            var group = new List<PlacedItem> { main };
            if (main.Item.Kind == ItemKind.Enclosure) group.AddRange(ItemsInEnclosure(id));
            // Recinto, después el agua (el puente la necesita debajo) y al final el resto.
            group = group.OrderBy(PlacementOrder).ThenBy(p => p.Id).ToList();

            for (var i = group.Count - 1; i >= 0; i--) RemoveUnchecked(group[i].Id);
            var placed = new List<PlacedItem>();
            var error = EditError.None;
            foreach (var p in group)
            {
                error = Validate(p.Item, p.X + dx, p.Y + dy, int.MaxValue);
                if (error != EditError.None) break;
                placed.Add(Place(p.Item, p.X + dx, p.Y + dy, p.PaidCost, p.Id));
            }

            if (error == EditError.None && before != null && LostAccess(before, ParkPaths.AccessibleTargets(this), 0)) error = EditError.BlocksPath;

            if (error != EditError.None || !commit)
            {
                // Vuelve todo a su lugar; siempre cabe porque estaba ahí.
                for (var i = placed.Count - 1; i >= 0; i--) RemoveUnchecked(placed[i].Id);
                foreach (var p in group) Place(p.Item, p.X, p.Y, p.PaidCost, p.Id);
                return error;
            }

            if (moved != null)
                for (var i = 0; i < group.Count; i++) moved.Add((group[i], placed[i]));
            return EditError.None;
        }

        /// Orden en que se arma el parque: recintos, agua y el resto. Lo usan mover y cargar la partida.
        public static int PlacementOrder(PlacedItem placed) => PlacementOrder(placed.Item);

        /// Orden en que se arma el parque: recintos, agua y el resto.
        public static int PlacementOrder(ItemDefinition item)
        {
            if (item == null) return 2;
            return item.Kind == ItemKind.Enclosure ? 0 : item.Kind == ItemKind.Water ? 1 : 2;
        }

        private static bool IsWalkableItem(ItemDefinition item) => item.Kind == ItemKind.Path || item.Kind == ItemKind.Bridge || item.CountsAsPath;

        // Si algún destino que tenía acceso (salvo el que se quita) lo perdió.
        private static bool LostAccess(HashSet<int> before, HashSet<int> now, int removedId)
        {
            return before.Any(id => id != removedId && !now.Contains(id));
        }

        private bool HasBridgeOver(PlacedItem placed)
        {
            for (var cx = placed.X; cx < placed.X + placed.Item.Width; cx++)
                for (var cy = placed.Y; cy < placed.Y + placed.Item.Height; cy++)
                    if (_cells[cx, cy].BridgeId != 0) return true;
            return false;
        }

        private PlacedItem RemoveUnchecked(int id)
        {
            var placed = _placements[id];
            _placements.Remove(id);
            _countById[placed.Item.Id] = CountOf(placed.Item.Id) - 1;
            SetCells(placed, false);
            return placed;
        }

        private void SetCells(PlacedItem placed, bool add)
        {
            for (var cx = placed.X; cx < placed.X + placed.Item.Width; cx++)
                for (var cy = placed.Y; cy < placed.Y + placed.Item.Height; cy++)
                {
                    ref var cell = ref _cells[cx, cy];
                    switch (placed.Item.Kind)
                    {
                        case ItemKind.Enclosure:
                            cell.EnclosureId = add ? placed.Id : 0;
                            continue;
                        case ItemKind.Bridge:
                            cell.BridgeId = add ? placed.Id : 0;
                            continue;
                    }

                    cell.PlacementId = add ? placed.Id : 0;
                    cell.Content = !add ? CellContent.Ground
                        : placed.Item.Kind == ItemKind.Path || placed.Item.CountsAsPath ? CellContent.Path
                        : placed.Item.Kind == ItemKind.Water ? CellContent.Water
                        : CellContent.Object;
                }
        }
    }
}
