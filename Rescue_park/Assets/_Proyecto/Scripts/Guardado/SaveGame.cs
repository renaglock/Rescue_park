using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Inventory;
using RescueRanch.Missions;
using RescueRanch.Neighbors;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Saving
{
    // Guardar y cargar la partida: un solo JSON con versión en la carpeta de FolderOn.
    public static class SaveGame
    {
        // En la Web, la carpeta de Unity cambia con la URL de la página, y en itch.io cada versión del juego tiene otra URL.
        private const string WebFolder = "/idbfs/RescueRanch";

        public static string DefaultPath => Path.Combine(FolderOn(Application.platform, Application.persistentDataPath), "partida.json");

        /// La carpeta de lo que se guarda en esa plataforma.
        public static string FolderOn(RuntimePlatform platform, string persistentDataPath) =>
            platform == RuntimePlatform.WebGLPlayer ? WebFolder : persistentDataPath;

        // Los animales van por referencia: escribe el JSON enseguida.
        public static SaveData Capture(Wallet wallet, GameClock clock, ParkGrid grid, CleaningSystem cleaning, IEnumerable<AnimalState> animals,
            LevelProgress progress, Backpack backpack, ForageZone forest, ForageZone jungle, MissionSystem missions,
            NeighborSystem neighbors, EmployeeSystem employees, GiftInventory gifts)
        {
            if (gifts == null) throw new ArgumentNullException(nameof(gifts), "Sin el inventario, la partida perdería los regalos de amistad");
            if (employees == null) throw new ArgumentNullException(nameof(employees), "Sin los empleados, la partida perdería los contratos");
            if (neighbors == null) throw new ArgumentNullException(nameof(neighbors), "Sin los vecinos, la partida perdería la amistad");
            if (missions == null) throw new ArgumentNullException(nameof(missions), "Sin las misiones, la partida perdería la historia");
            if (backpack == null) throw new ArgumentNullException(nameof(backpack), "Sin la mochila, la partida perdería lo recolectado");
            if (forest == null) throw new ArgumentNullException(nameof(forest));
            if (jungle == null) throw new ArgumentNullException(nameof(jungle));
            if (progress == null) throw new ArgumentNullException(nameof(progress), "Sin el progreso, la partida perdería el nivel");
            return new SaveData
            {
                version = SaveData.CurrentVersion,
                level = progress.Level,
                satisfiedVisitors = progress.SatisfiedVisitors,
                daysWithoutSick = progress.DaysWithoutSick,
                missionSpecies = progress.MissionSpecies.OrderBy(s => s).ToList(),
                coins = wallet.Coins,
                day = clock.Day,
                secondsIntoDay = clock.SecondsIntoDay,
                gridWidth = grid.Width,
                gridHeight = grid.Height,
                placements = grid.Placements
                    .Select(p => new PlacedItemSave { id = p.Id, itemId = p.Item.Id, x = p.X, y = p.Y, paidCost = p.PaidCost })
                    .ToList(),
                // Solo de recintos que existen: las de un recinto quitado se quedan en memoria por si se deshace.
                poops = cleaning.AllPoops.Where(kv => grid.GetPlacement(kv.Key)?.Item.Kind == ItemKind.Enclosure).OrderBy(kv => kv.Key)
                    .Select(kv => new PoopSave { enclosureId = kv.Key, count = kv.Value }).ToList(),
                animals = animals.ToList(),
                backpack = backpack.ToArray(),
                forest = forest.ToArray(),
                jungle = jungle.ToArray(),
                forestTaken = forest.TakenToArray(),
                jungleTaken = jungle.TakenToArray(),
                missions = missions.ToArray(),
                neighbors = neighbors.ToArray(),
                extraAreas = grid.ExtraAreas.SelectMany(a => new[] { a.x, a.y, a.width, a.height }).ToArray(),
                employees = employees.ToArray(),
                gifts = gifts.ToArray()
            };
        }

        public static string ToJson(SaveData data) => JsonUtility.ToJson(data, true);

        public static SaveData FromJson(string json)
        {
            SaveData data;
            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (ArgumentException e)
            {
                throw new InvalidDataException("La partida no es un JSON válido", e);
            }

            if (data == null || data.version < 1) throw new InvalidDataException("La partida no tiene versión");
            if (data.version > SaveData.CurrentVersion)
                throw new InvalidDataException($"La partida es de una versión más nueva ({data.version}) que la del juego ({SaveData.CurrentVersion})");
            return data;
        }

        // Escribe primero un .tmp y después lo cambia por el archivo, para no perder la partida si algo falla a medias.
        public static void WriteFile(SaveData data, string path)
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, ToJson(data));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        // null si todavía no hay partida guardada.
        public static SaveData ReadFile(string path)
        {
            return File.Exists(path) ? FromJson(File.ReadAllText(path)) : null;
        }

        // Las áreas extra van con el terreno, antes que los objetos; las que no caben en la grilla se descartan.
        private static void RestoreExtraAreas(SaveData data, LoadedGame result)
        {
            var values = data.extraAreas ?? System.Array.Empty<int>();
            if (values.Length % 4 != 0) result.Repairs.Add($"Áreas extra: {values.Length} valores, sobran {values.Length % 4}");
            for (var i = 0; i + 3 < values.Length; i += 4)
            {
                var area = new RectInt(values[i], values[i + 1], values[i + 2], values[i + 3]);
                if (area.xMin < 0 || area.yMin < 0 || area.width < 1 || area.height < 1 || area.xMax > result.Grid.Width
                    || area.yMax > result.Grid.Height || result.Grid.ExtraAreas.Contains(area))
                    result.Repairs.Add($"Área extra {area} fuera de la grilla o repetida");
                else result.Grid.AddOpenArea(area);
            }
        }

        // Arma los sistemas desde la partida. La grilla se valida con ParkGrid.Validate, la misma regla del editor:
        // lo que no cabe se quita y se devuelve lo que se pagó.
        public static LoadedGame Restore(SaveData data, Func<string, ItemDefinition> findItem, AnimalSettings settings, LevelTable levels)
        {
            if (levels == null) throw new ArgumentNullException(nameof(levels));
            var result = new LoadedGame { Grid = new ParkGrid(Math.Max(1, data.gridWidth), Math.Max(1, data.gridHeight)) };
            if (data.gridWidth < 1 || data.gridHeight < 1) result.Repairs.Add($"Grilla inválida: {data.gridWidth}x{data.gridHeight}");
            result.Progress = RestoreProgress(data, levels, result.Repairs);
            // El terreno sale del nivel y va antes que los objetos, para que Validate quite y devuelva lo que quedó afuera.
            LevelTerrain.Apply(result.Grid, result.Progress.Current);
            RestoreExtraAreas(data, result);
            var returnedGifts = new List<string>();
            var refund = PlacementRestore.Restore(data, findItem, result, returnedGifts);
            var coins = Math.Max(0, data.coins) + refund;
            if (coins > int.MaxValue) result.Repairs.Add($"Monedas fuera de rango: {coins}");
            result.Wallet = new Wallet((int)Math.Min(int.MaxValue, coins));

            result.Clock = RestoreClock(data, result.Repairs);
            RestoreOpenedDay(data, result);
            result.Cleaning = RestoreCleaning(data, settings, result);
            result.Animals = RestoreAnimals(data, result);
            RestoreForage(data, result);
            result.Missions = data.missions ?? System.Array.Empty<int>();
            result.Neighbors = data.neighbors ?? System.Array.Empty<int>();
            result.Employees = data.employees ?? System.Array.Empty<int>();
            result.Litter = data.litter ?? System.Array.Empty<int>();
            (result.RescueDay, result.Rescues) = (data.rescueDay, data.rescues ?? new List<RescueSite>());
            result.Gifts = RestoreGifts(data.gifts, returnedGifts, findItem, result);
            return result;
        }

        private static GameClock RestoreClock(SaveData data, List<string> repairs)
        {
            var day = Math.Max(1, data.day);
            var seconds = data.secondsIntoDay >= 0 && data.secondsIntoDay < GameClock.SecondsPerDay ? data.secondsIntoDay : 0;
            if (day != data.day || seconds != data.secondsIntoDay) repairs.Add($"Reloj inválido: día {data.day}, {data.secondsIntoDay} s");
            return new GameClock(day, seconds);
        }

        // Solo vale para el día del reloj: un día anterior ya cerró y el de hoy todavía no abre. Los visitantes no pasan de la
        // capacidad del nivel (el mismo tope de VisitorRules; el nivel solo sube al dormir), para no desbordar las entradas.
        private static void RestoreOpenedDay(SaveData data, LoadedGame result)
        {
            if (data.openedDay != result.Clock.Day) return;
            if (data.openedVisitors < 0)
            {
                result.Repairs.Add($"Visitantes del día inválidos: {data.openedVisitors}");
                return;
            }

            var capacity = result.Progress.Current.DailyCapacity;
            if (data.openedVisitors > capacity) result.Repairs.Add($"Visitantes del día sobre la capacidad: {data.openedVisitors} > {capacity}");
            result.OpenedDay = data.openedDay;
            result.OpenedVisitors = Math.Min(data.openedVisitors, capacity);
        }

        private static CleaningSystem RestoreCleaning(SaveData data, AnimalSettings settings, LoadedGame result)
        {
            var cleaning = new CleaningSystem(settings);
            foreach (var poop in data.poops ?? new List<PoopSave>())
            {
                if (IsEnclosure(result.Grid, poop.enclosureId)) cleaning.SetPoops(poop.enclosureId, poop.count);
                else result.Repairs.Add($"Heces en el recinto {poop.enclosureId}, que ya no existe");
            }

            return cleaning;
        }

        // Ids únicos, barras reparadas, y a la caja de transporte si su recinto ya no existe.
        private static List<AnimalState> RestoreAnimals(SaveData data, LoadedGame result)
        {
            var animals = (data.animals ?? new List<AnimalState>()).Where(a => a != null).ToList();
            var usedIds = new HashSet<int>();
            var nextId = animals.Select(a => a.id).DefaultIfEmpty(0).Max() + 1;
            foreach (var animal in animals)
            {
                if (animal.id <= 0 || !usedIds.Add(animal.id))
                {
                    result.Repairs.Add($"{animal.name}: id {animal.id} repetido o inválido, pasa a {nextId}");
                    animal.id = nextId++;
                    usedIds.Add(animal.id);
                }

                RepairAnimal(animal, result.Repairs);
                if (animal.enclosureId == 0 || IsEnclosure(result.Grid, animal.enclosureId)) continue;
                result.Repairs.Add($"{animal.name} (#{animal.id}) vuelve a la caja de transporte: su recinto {animal.enclosureId} ya no existe");
                animal.enclosureId = 0;
            }

            return animals;
        }

        // El inventario de regalos (decisiones.md, 12): solo regalos de amistad, y cada uno una sola vez entre el parque y el
        // inventario, porque cada vecino lo da una vez.
        private static GiftInventory RestoreGifts(string[] saved, IEnumerable<string> returned, Func<string, ItemDefinition> findItem, LoadedGame result)
        {
            var all = (saved ?? System.Array.Empty<string>()).Concat(returned).ToList();
            var kept = new List<string>();
            foreach (var id in all)
                if (!string.IsNullOrEmpty(id) && findItem(id)?.IsGift == true && result.Grid.CountOf(id) == 0 && !kept.Contains(id)) kept.Add(id);
            var gifts = new GiftInventory();
            gifts.Load(kept, _ => true);
            if (all.Count > kept.Count) result.Repairs.Add($"Se descartaron {all.Count - kept.Count} regalos del inventario: no son regalos de amistad o ya estaban");
            return gifts;
        }

        // Antes de la versión 4 no había mochila: queda vacía, y las zonas se reponen a la mañana siguiente (ForageSystem).
        private static void RestoreForage(SaveData data, LoadedGame result)
        {
            result.Backpack = new Backpack();
            result.Forest = new ForageZone(Zone.Forest);
            result.Jungle = new ForageZone(Zone.Jungle);
            if (result.Backpack.Load(data.backpack) > 0) result.Repairs.Add("Mochila con valores inválidos");
            if (result.Forest.Load(data.forest, data.forestTaken) > 0) result.Repairs.Add("Bosque con valores inválidos");
            if (result.Jungle.Load(data.jungle, data.jungleTaken) > 0) result.Repairs.Add("Selva con valores inválidos");
        }

        private static LevelProgress RestoreProgress(SaveData data, LevelTable levels, List<string> repairs)
        {
            var level = data.version < 2 ? 1 : Math.Max(1, Math.Min(levels.MaxLevel, data.level));
            if (data.version >= 2 && level != data.level) repairs.Add($"Nivel inválido: {data.level}");
            var progress = new LevelProgress(levels, level, Math.Max(0, data.satisfiedVisitors), Math.Max(0, data.daysWithoutSick));
            foreach (var species in data.missionSpecies ?? new List<string>())
                if (!string.IsNullOrEmpty(species)) progress.UnlockSpecies(species);
            return progress;
        }

        // Barras de 0 a 100 (NaN cuenta como 0), banderas de salud coherentes y tiempos no negativos.
        private static void RepairAnimal(AnimalState a, List<string> repairs)
        {
            var problems = new List<string>();
            a.food = Bar(a.food, "comida", problems);
            a.water = Bar(a.water, "agua", problems);
            a.fun = Bar(a.fun, "diversión", problems);
            if (a.inClinic && !a.isSick) { a.inClinic = false; problems.Add("en la clínica sin estar enfermo"); }
            if (!a.inClinic && (a.herbsGiven || a.recoveryDaysLeft != 0f)) { a.herbsGiven = false; a.recoveryDaysLeft = 0f; problems.Add("cura fuera de la clínica"); }
            if (!(a.recoveryDaysLeft >= 0f)) { a.recoveryDaysLeft = 0f; problems.Add("cura negativa"); }
            if (!(a.daysAtZero >= 0f)) { a.daysAtZero = 0f; problems.Add("tiempo en 0 negativo"); }
            if (!(a.daysSincePoop >= 0f)) { a.daysSincePoop = 0f; problems.Add("tiempo de heces negativo"); }
            if (!(a.pregnancyDaysLeft >= 0f)) { a.pregnancyDaysLeft = 0f; problems.Add("preñez negativa"); }
            if (a.happyDays < 0 || a.restDaysLeft < 0) { a.happyDays = Math.Max(0, a.happyDays); a.restDaysLeft = Math.Max(0, a.restDaysLeft); problems.Add("días de crías negativos"); }
            if (problems.Count > 0) repairs.Add($"{a.name} (#{a.id}): {string.Join(", ", problems)}");
        }

        private static float Bar(float value, string name, List<string> problems)
        {
            if (value >= 0f && value <= NeedsRules.Max) return value;
            problems.Add($"{name} {value}");
            return float.IsNaN(value) ? 0f : Math.Max(0f, Math.Min(NeedsRules.Max, value));
        }

        private static bool IsEnclosure(ParkGrid grid, int id) => grid.GetPlacement(id)?.Item.Kind == ItemKind.Enclosure;
    }
}
