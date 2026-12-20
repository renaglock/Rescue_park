using System;
using System.Linq;

namespace RescueRanch.Sanctuary
{
    /// Los servicios colocados en el parque, contados en la grilla: basureros, asientos, baños, puestos, tiendas y mirador.
    public readonly struct ParkServices
    {
        // Ids del catálogo (IdUtil.ToId del nombre en catalogo.csv).
        public const string BinItem = "Basurero";
        public const string BenchItem = "Banca";
        public const string PicnicTableItem = "MesaDePicnic";
        public const string GazeboItem = "Glorieta";
        public const string ToiletItem = "Bano";
        public const string FoodStallItem = "PuestoDeComida";
        public const string ShopItem = "TiendaDeSouvenirs";
        public const string ViewpointItem = "Mirador";
        public const string ClinicItem = "ClinicaVeterinaria";

        /// Servicios con sus cantidades.
        public ParkServices(int bins, int seats, int toilets, int foodStalls, int shops, bool hasViewpoint)
        {
            Bins = bins;
            Seats = seats;
            Toilets = toilets;
            FoodStalls = foodStalls;
            Shops = shops;
            HasViewpoint = hasViewpoint;
        }

        public int Bins { get; }
        /// Asientos: banca 2, mesa de pícnic 4 y glorieta 6 (economia.csv).
        public int Seats { get; }
        public int Toilets { get; }
        public int FoodStalls { get; }
        public int Shops { get; }
        public bool HasViewpoint { get; }

        /// Si los visitantes van a usarlo: bancas, mesas, glorieta, baño, puesto, tienda y mirador (el basurero lo usan al pasar).
        public static bool IsService(ItemDefinition item)
        {
            switch (item.Id)
            {
                case BenchItem:
                case PicnicTableItem:
                case GazeboItem:
                case ToiletItem:
                case FoodStallItem:
                case ShopItem:
                case ViewpointItem:
                    return true;
                default:
                    return false;
            }
        }

        /// Cuenta los servicios colocados que atienden (ver Serves).
        public static ParkServices Count(ParkGrid grid, EconomySettings s)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (s == null) throw new ArgumentNullException(nameof(s));
            var reachable = ParkPaths.Reachable(grid);
            var serving = grid.Placements.Where(p => (p.Item.Id == BinItem || IsService(p.Item)) && Serves(grid, p.Item, p.X, p.Y, reachable, s))
                .GroupBy(p => p.Item.Id).ToDictionary(g => g.Key, g => g.Count());
            int Of(string id) => serving.TryGetValue(id, out var count) ? count : 0;
            var seats = Of(BenchItem) * s.benchSeats + Of(PicnicTableItem) * s.picnicTableSeats + Of(GazeboItem) * s.gazeboSeats;
            return new ParkServices(Of(BinItem), seats, Of(ToiletItem), Of(FoodStallItem), Of(ShopItem), Of(ViewpointItem) > 0);
        }

        /// Si el objeto, colocado en (x, y), atendería a los visitantes (decisiones.md, 10): el basurero, con un camino desde la
        /// entrada a binReach casillas o menos; los servicios y negocios, con un camino que llegue a uno de sus lados. Lo demás, sí.
        public static bool Serves(ParkGrid grid, ItemDefinition item, int x, int y, bool[,] reachable, EconomySettings s)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (reachable == null) throw new ArgumentNullException(nameof(reachable));
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (item.Id == BinItem) return NearAPath(item, x, y, reachable, s.binReach);
            return !IsService(item) || ParkPaths.WouldHaveAccess(grid, item, x, y, reachable);
        }

        // Alguna casilla con camino desde la entrada a reach casillas o menos de alguna casilla del objeto, contadas por la grilla
        // sin diagonales (distancia Manhattan, sin mirar cercas, agua ni objetos en medio).
        private static bool NearAPath(ItemDefinition item, int x, int y, bool[,] reachable, int reach)
        {
            int right = x + item.Width - 1, top = y + item.Height - 1;
            for (var cx = Math.Max(0, x - reach); cx <= Math.Min(reachable.GetLength(0) - 1, right + reach); cx++)
                for (var cy = Math.Max(0, y - reach); cy <= Math.Min(reachable.GetLength(1) - 1, top + reach); cy++)
                {
                    var distance = Math.Max(0, Math.Max(x - cx, cx - right)) + Math.Max(0, Math.Max(y - cy, cy - top));
                    if (reachable[cx, cy] && distance <= reach) return true;
                }
            return false;
        }
    }
}
