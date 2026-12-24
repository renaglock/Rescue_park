using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Sanctuary;
using RescueRanch.Saving;

namespace RescueRanch.Game
{
    /// Los datos del día 1: el recinto de Copito con su comedero, su bebedero y su camino desde la entrada (regalos de Rosa en la
    /// misión 1, sin cobrar), la clínica de Ana (viene colocada: decisiones.md, 1) y Copito adentro, o esperando en el bosque.
    /// Pasan por SaveGame.Restore como cualquier partida guardada, así hay un solo camino para armar una partida.
    public static class NewGameData
    {
        public const string StarterEnclosureItem = "RecintoPequeno";
        public const string StarterPathItem = "CaminoDeTierra";

        /// Los datos de una partida nueva.
        public static SaveData Build(NewGameOptions options)
        {
            var data = new SaveData
            {
                version = SaveData.CurrentVersion,
                coins = options.StartCoins,
                day = 1,
                secondsIntoDay = options.StartHour * GameClock.SecondsPerHour,
                gridWidth = options.GridWidth,
                gridHeight = options.GridHeight,
                level = 1
            };
            var cell = options.EnclosureCell;
            data.placements.Add(new PlacedItemSave { id = 1, itemId = StarterEnclosureItem, x = cell.x, y = cell.y });
            // El comedero y el bebedero, contra la cerca de atrás.
            data.placements.Add(new PlacedItemSave { id = 2, itemId = "Comedero", x = cell.x, y = cell.y + 2 });
            data.placements.Add(new PlacedItemSave { id = 3, itemId = "Bebedero", x = cell.x + 2, y = cell.y + 2 });
            var nextId = 4;
            for (var y = 0; y <= cell.y; y++) data.placements.Add(new PlacedItemSave { id = nextId++, itemId = StarterPathItem, x = 0, y = y });
            for (var x = 1; x < cell.x; x++) data.placements.Add(new PlacedItemSave { id = nextId++, itemId = StarterPathItem, x = x, y = cell.y });
            data.placements.Add(new PlacedItemSave { id = nextId, itemId = ParkServices.ClinicItem, x = options.ClinicCell.x, y = options.ClinicCell.y });
            if (options.RescueFirstAnimal) return data;
            data.animals.Add(new AnimalState
            {
                id = 1,
                name = options.FirstAnimalName,
                speciesId = options.FirstAnimalSpecies,
                sex = Sex.Male,
                ageDays = 30f,
                weightKg = 1.8f,
                personality = Personality.Sociable,
                favoriteDecoration = FavoriteDecoration.Flowers,
                enclosureId = 1,
                food = 60f,
                water = 60f,
                fun = 60f
            });
            return data;
        }
    }
}
