using RescueRanch.Core;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.View
{
    /// Cómo se dibuja un objeto del catálogo. Lo usan el parque (ParkObjectsView) y la vista previa del modo edición
    /// (PlacementPreview), para que lo que se ve antes de colocar sea igual a lo que queda.
    public static class ItemDrawing
    {
        /// Hacia dónde sigue una pieza que se une con sus vecinas (setos y cercas): N=1, E=2, S=4, O=8, como tiles/cerca. No se
        /// une consigo misma (la vista previa al moverla) ni a través de la cerca de un recinto.
        public static int Connections(ParkGrid grid, PlacedItem placed)
        {
            var enclosure = EnclosureAt(grid, placed.X, placed.Y);
            bool Same(int x, int y)
            {
                if (!grid.IsInside(x, y) || EnclosureAt(grid, x, y) != enclosure) return false;
                var neighbor = grid.GetPlacement(grid.GetCell(x, y).PlacementId);
                return neighbor != null && neighbor.Id != placed.Id && neighbor.Item.Id == placed.Item.Id;
            }

            return (Same(placed.X, placed.Y + 1) ? EnclosureFence.North : 0) | (Same(placed.X + 1, placed.Y) ? EnclosureFence.East : 0)
                | (Same(placed.X, placed.Y - 1) ? EnclosureFence.South : 0) | (Same(placed.X - 1, placed.Y) ? EnclosureFence.West : 0);
        }

        /// Arma el objeto en root, que está abajo al centro de su huella: su sombra y su sprite, o la cerca si es un recinto.
        public static void Draw(Transform root, ArtLibrary art, ParkGrid grid, PlacedItem placed, Season season)
        {
            var item = placed.Item;
            if (item.Kind == ItemKind.Enclosure)
            {
                DrawFence(root, art, grid, placed, season);
                return;
            }

            // Los tiles llevan el pivote al centro; los objetos, abajo al centro.
            var tile = item.Kind != ItemKind.Object || art.Connects(item.Id);
            var sprite = SpriteFor(art, grid, placed, season);
            if (!tile) AddShadow(root, art, item.Id, sprite);
            var order = item.Kind == ItemKind.Object ? SpriteSort.ForY(placed.Y) : SpriteSort.OnGround;
            AddSprite(root, "Sprite", sprite, new Vector3(0f, tile ? item.Height / 2f : 0f), order);
        }

        // El cursor de la vista previa puede estar fuera de la grilla.
        private static int EnclosureAt(ParkGrid grid, int x, int y) => grid.IsInside(x, y) ? grid.GetCell(x, y).EnclosureId : 0;

        private static Sprite SpriteFor(ArtLibrary art, ParkGrid grid, PlacedItem placed, Season season)
        {
            // Una casilla suelta de agua o de camino: la pieza sin vecinas.
            if (placed.Item.Kind == ItemKind.Water) return art.At(art.ForSeason("tiles/agua_0", season), 0);
            if (placed.Item.Kind == ItemKind.Path) return art.At(art.ForSeason(art.PathSheets(placed.Item.Id).edges, season), 0);
            return art.ForItem(placed.Item.Id, season, art.Connects(placed.Item.Id) ? Connections(grid, placed) : 0);
        }

        private static void AddShadow(Transform root, ArtLibrary art, string itemId, Sprite sprite)
        {
            var sheet = art.ShadowOf(itemId);
            if (sheet == ArtLibrary.NoShadow) return;
            if (sheet == null) SpriteSort.AddShadow(root, art, sprite.rect.width >= 32f);
            else SpriteSort.AddShadow(root, art.At(sheet, 0));
        }

        // La cerca va por el borde del recinto, de esquina a esquina, así no le quita casillas al interior. La puerta queda en el
        // tramo que da a un camino (o abajo al centro).
        private static void DrawFence(Transform root, ArtLibrary art, ParkGrid grid, PlacedItem enclosure, Season season)
        {
            var gate = EnclosureFence.Gate(grid, enclosure);
            var origin = new Vector2(enclosure.X + enclosure.Item.Width / 2f, enclosure.Y);
            foreach (var (point, mask) in EnclosureFence.Posts(enclosure, gate))
            {
                // Un poco hacia abajo: la cerca de abajo tapa lo que está en la primera fila del recinto.
                AddSprite(root, "Cerca", art.Get(art.ForSeason("tiles/cerca", season), $"conexiones_{mask}"), point - origin, SpriteSort.ForY(point.y - 0.25f));
            }

            var (sheet, name) = (art.ForSeason("objetos/objetos", season), gate.Horizontal ? "puerta_horizontal_" : "puerta_vertical_");
            var door = AddSprite(root, "Puerta", art.Get(sheet, name + "cerrada"), gate.Center + Vector2.down * 0.5f - origin, SpriteSort.ForY(gate.Center.y - 0.25f));
            door.gameObject.AddComponent<GateDoor>().Set(door, art.Get(sheet, name + "abierta"), gate.Center);
        }

        private static SpriteRenderer AddSprite(Transform root, string name, Sprite sprite, Vector3 offset, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = offset;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
