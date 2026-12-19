using System;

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

        /// Cuenta los servicios colocados en la grilla.
        public static ParkServices Count(ParkGrid grid, EconomySettings s)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (s == null) throw new ArgumentNullException(nameof(s));
            var seats = grid.CountOf(BenchItem) * s.benchSeats + grid.CountOf(PicnicTableItem) * s.picnicTableSeats + grid.CountOf(GazeboItem) * s.gazeboSeats;
            return new ParkServices(grid.CountOf(BinItem), seats, grid.CountOf(ToiletItem), grid.CountOf(FoodStallItem), grid.CountOf(ShopItem),
                grid.CountOf(ViewpointItem) > 0);
        }
    }
}
