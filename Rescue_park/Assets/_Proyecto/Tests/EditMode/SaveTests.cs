using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Saving;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class SaveTests
    {
        private Dictionary<string, ItemDefinition> _catalog;
        private AnimalSettings _settings;
        private Wallet _wallet;
        private GameClock _clock;
        private ParkGrid _grid;
        private CleaningSystem _cleaning;
        private List<AnimalState> _animals;
        private int _enclosureId;
        private string _tempPath;

        [SetUp]
        public void SetUp()
        {
            _catalog = CatalogCsv.Parse(TestData.Read("catalogo.csv")).ToDictionary(i => i.Id);
            _settings = new AnimalSettings();
            _wallet = new Wallet(2000);
            _clock = new GameClock(12, 123.4);
            _grid = new ParkGrid(20, 16);
            _cleaning = new CleaningSystem(_settings);
            var editor = new ParkEditor(_grid, _wallet, TestData.Gifts);
            editor.Place(_catalog["Arbol"], 0, 0);
            editor.Place(_catalog["RecintoPequeno"], 4, 4);
            editor.Place(_catalog["Comedero"], 5, 5);
            editor.Place(_catalog["Estanque"], 6, 6);
            editor.Place(_catalog["CaminoDeTierra"], 3, 4);
            editor.RemoveAt(0, 0);
            editor.Place(_catalog["Banca"], 10, 10);
            _enclosureId = _grid.GetCell(4, 4).EnclosureId;
            _cleaning.SetPoops(_enclosureId, 2);
            _animals = new List<AnimalState>
            {
                new AnimalState
                {
                    id = 1, name = "Copito", speciesId = "Conejo", sex = Sex.Male, ageDays = 9.5f, weightKg = 1.8f,
                    personality = Personality.Sociable, favoriteDecoration = FavoriteDecoration.Flowers,
                    enclosureId = _enclosureId, food = 40.25f, water = 12f, fun = 77f, daysSincePoop = 0.1f
                },
                new AnimalState
                {
                    id = 2, name = "Pelusa", speciesId = "Conejo", sex = Sex.Female, ageDays = 2f, weightKg = 0.4f,
                    personality = Personality.Tidy, favoriteDecoration = FavoriteDecoration.Birdhouse,
                    motherId = 7, fatherId = 1, enclosureId = _enclosureId, pregnancyDaysLeft = 1.5f,
                    food = 0f, water = 0f, fun = 3f, isSick = true, inClinic = true, recoveryDaysLeft = 0.25f, herbsGiven = true
                }
            };
            _tempPath = Path.Combine(Path.GetTempPath(), $"rescue-ranch-test-{System.Guid.NewGuid():N}.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(_tempPath)) File.Delete(_tempPath);
        }

        private SaveData Capture() => SaveGame.Capture(_wallet, _clock, _grid, _cleaning, _animals, TestData.Reserve(), new RescueRanch.Inventory.Backpack(), new RescueRanch.Inventory.ForageZone(RescueRanch.Animals.Zone.Forest), new RescueRanch.Inventory.ForageZone(RescueRanch.Animals.Zone.Jungle), TestData.Missions, TestData.Neighbors, TestData.Employees, TestData.Gifts);

        private LoadedGame Restore(SaveData data) => SaveGame.Restore(data, id => _catalog.TryGetValue(id, out var item) ? item : null, _settings, TestData.Levels);

        [Test]
        public void RoundTrip_AteBasicFood_IsKept()
        {
            // decisiones.md, 8: si se perdiera al cargar, recargar la partida borraría el castigo del día siguiente.
            _animals[0].ateBasicFood = true;
            Assert.IsTrue(Restore(SaveGame.FromJson(SaveGame.ToJson(Capture()))).Animals[0].ateBasicFood);
        }

        [Test]
        public void RoundTripLeavesEverythingTheSame()
        {
            var json = SaveGame.ToJson(Capture());
            var loaded = Restore(SaveGame.FromJson(json));

            Assert.IsEmpty(loaded.Repairs);
            Assert.AreEqual(GridSnapshot.Of(_grid, _wallet), GridSnapshot.Of(loaded.Grid, loaded.Wallet));
            Assert.AreEqual(12, loaded.Clock.Day);
            Assert.AreEqual(123.4, loaded.Clock.SecondsIntoDay, 1e-9);
            Assert.AreEqual(2, loaded.Cleaning.PoopsIn(_enclosureId));
            Assert.AreEqual(_animals.Count, loaded.Animals.Count);
            for (var i = 0; i < _animals.Count; i++)
                Assert.AreEqual(JsonUtility.ToJson(_animals[i]), JsonUtility.ToJson(loaded.Animals[i]));

            // Guardar lo cargado da exactamente el mismo JSON.
            var again = SaveGame.ToJson(SaveGame.Capture(loaded.Wallet, loaded.Clock, loaded.Grid, loaded.Cleaning, loaded.Animals, loaded.Progress, loaded.Backpack, loaded.Forest, loaded.Jungle, TestData.Missions, TestData.Neighbors, TestData.Employees, loaded.Gifts));
            Assert.AreEqual(json, again);
        }

        [Test]
        public void TheFileHasAVersionAndNoSpeciesData()
        {
            var json = SaveGame.ToJson(Capture());
            StringAssert.Contains("\"version\": " + SaveData.CurrentVersion, json);
            StringAssert.Contains("\"speciesId\": \"Conejo\"", json);
            StringAssert.DoesNotContain("dailyRation", json);
            StringAssert.DoesNotContain("gestationDays", json);
        }

        [Test]
        public void WritesAndReadsTheFile()
        {
            SaveGame.WriteFile(Capture(), _tempPath);
            Assert.IsFalse(File.Exists(_tempPath + ".tmp"));
            SaveGame.WriteFile(Capture(), _tempPath); // sobrescribir también funciona
            var loaded = Restore(SaveGame.ReadFile(_tempPath));
            Assert.AreEqual(GridSnapshot.Of(_grid, _wallet), GridSnapshot.Of(loaded.Grid, loaded.Wallet));
        }

        [Test]
        public void MissingFileMeansNoSave()
        {
            Assert.IsNull(SaveGame.ReadFile(_tempPath));
        }

        [Test]
        public void TheDefaultPathIsInPersistentDataPath()
        {
            StringAssert.StartsWith(Application.persistentDataPath, SaveGame.DefaultPath);
        }

        [Test]
        public void OnTheWeb_TheFolderDoesNotChangeWithTheUrl()
        {
            // Unity guarda en IndexedDB solo lo que está dentro de /idbfs/.
            var folder = SaveGame.FolderOn(RuntimePlatform.WebGLPlayer, "/idbfs/0a1b2c");
            StringAssert.StartsWith("/idbfs/", folder);
            Assert.AreEqual(folder, SaveGame.FolderOn(RuntimePlatform.WebGLPlayer, "/idbfs/9f8e7d"));
        }

        [Test]
        public void SavesFromANewerVersionOrBrokenFilesAreRejected()
        {
            var data = Capture();
            data.version = SaveData.CurrentVersion + 1;
            Assert.Throws<InvalidDataException>(() => SaveGame.FromJson(SaveGame.ToJson(data)));
            Assert.Throws<InvalidDataException>(() => SaveGame.FromJson("{}"));
            Assert.Throws<InvalidDataException>(() => SaveGame.FromJson("esto no es json"));
        }

        [Test]
        public void Restore_OpenedToday_KeepsItsVisitors()
        {
            var data = Capture();
            (data.openedDay, data.openedVisitors) = (data.day, 7);
            var loaded = Restore(data);
            Assert.AreEqual((data.day, 7), (loaded.OpenedDay, loaded.OpenedVisitors));
            Assert.IsEmpty(loaded.Repairs);
        }

        [Test]
        public void Restore_OpenedOnAnEarlierDay_DoesNotCount()
        {
            var data = Capture();
            (data.openedDay, data.openedVisitors) = (data.day - 1, 7);
            Assert.AreEqual(0, Restore(data).OpenedDay, "Un día que ya cerró no cuenta");
        }

        [Test]
        public void Restore_OpenedWithNegativeVisitors_IsRepairedAndOpensAgain()
        {
            var data = Capture();
            (data.openedDay, data.openedVisitors) = (data.day, -1);
            var loaded = Restore(data);
            Assert.AreEqual(0, loaded.OpenedDay);
            Assert.AreEqual(1, loaded.Repairs.Count(r => r.Contains("Visitantes del día")));
        }

        [Test]
        public void Restore_OpenedWithVisitorsOverCapacity_IsCappedToTheLevel()
        {
            var data = Capture();
            (data.openedDay, data.openedVisitors) = (data.day, 2_000_000_000);
            var loaded = Restore(data);
            Assert.AreEqual(loaded.Progress.Current.DailyCapacity, loaded.OpenedVisitors);
            Assert.AreEqual(1, loaded.Repairs.Count(r => r.Contains("sobre la capacidad")));
        }

        [Test]
        public void Restore_BenchInsideAnEnclosure_IsRemovedAndRefunded()
        {
            // Una partida de antes de decisiones.md, 4 puede tener una banca dentro de un recinto: la carga usa la misma regla.
            var data = Capture();
            data.placements.Add(new PlacedItemSave { id = 90, itemId = "Banca", x = 5, y = 4, paidCost = 120 });
            var loaded = Restore(data);
            Assert.IsNull(loaded.Grid.GetPlacement(90));
            Assert.AreEqual(data.coins + 120, loaded.Wallet.Coins);
            Assert.IsTrue(loaded.Repairs.Any(r => r.Contains(nameof(EditError.OutsideEnclosuresOnly))), string.Join("; ", loaded.Repairs));
        }

        [Test]
        public void Restore_DecoratedEntranceAwayFromTheCorner_IsRemovedAndRefunded()
        {
            // decisiones.md, 16: la carga usa la misma regla que el editor.
            var data = Capture();
            data.placements.Add(new PlacedItemSave { id = 90, itemId = EntranceRules.DecoratedEntranceItem, x = 10, y = 6, paidCost = 960 });
            var loaded = Restore(data);
            Assert.IsNull(loaded.Grid.GetPlacement(90));
            Assert.AreEqual(data.coins + 960, loaded.Wallet.Coins);
            Assert.IsTrue(loaded.Repairs.Any(r => r.Contains(nameof(EditError.EntranceOnly))), string.Join("; ", loaded.Repairs));
        }

        [Test]
        public void Restore_ClinicThatNoLongerFits_MovesInsteadOfDisappearing()
        {
            // La clínica no se quita (decisiones.md, 1); antes de la decisión 4 podía estar dentro de un recinto.
            var data = Capture();
            data.placements.Add(new PlacedItemSave { id = 90, itemId = "RecintoGrande", x = 10, y = 2, paidCost = 0 });
            data.placements.Add(new PlacedItemSave { id = 91, itemId = ParkServices.ClinicItem, x = 11, y = 3, paidCost = 0 });
            var loaded = Restore(data);
            var clinic = loaded.Grid.GetPlacement(91);
            Assert.IsNotNull(clinic);
            Assert.AreEqual(0, loaded.Grid.GetCell(clinic.X, clinic.Y).EnclosureId, "Quedó afuera de los recintos");
        }

        [Test]
        public void RoundTrip_BridgeOverWater_IsKept()
        {
            var editor = new ParkEditor(_grid, _wallet, TestData.Gifts);
            Assert.AreEqual(EditError.None, editor.Place(_catalog["Estanque"], 14, 6));
            Assert.AreEqual(EditError.None, editor.Place(_catalog["PuenteDeMadera"], 14, 5));
            var loaded = Restore(SaveGame.FromJson(SaveGame.ToJson(Capture())));
            Assert.IsEmpty(loaded.Repairs);
            Assert.AreEqual(GridSnapshot.Of(_grid, _wallet), GridSnapshot.Of(loaded.Grid, loaded.Wallet));
        }

        [Test]
        public void LoadingValidatesTheGridWithTheSameRuleAndRepairs()
        {
            var data = Capture();
            var coinsBefore = data.coins;
            // Encima del comedero, fuera de la grilla y un objeto que ya no existe en el catálogo.
            data.placements.Add(new PlacedItemSave { id = 90, itemId = "Arbol", x = 5, y = 5, paidCost = 50 });
            data.placements.Add(new PlacedItemSave { id = 91, itemId = "Banca", x = 19, y = 0, paidCost = 120 });
            data.placements.Add(new PlacedItemSave { id = 92, itemId = "Teletransportador", x = 0, y = 0, paidCost = 999 });

            var loaded = Restore(data);

            Assert.AreEqual(3, loaded.Repairs.Count);
            Assert.AreEqual(coinsBefore + 50 + 120 + 999, loaded.Wallet.Coins, "Lo que no cabe se devuelve");
            Assert.IsNull(loaded.Grid.GetPlacement(90));
            Assert.IsNull(loaded.Grid.GetPlacement(91));
            // Las monedas de la partida más lo pagado por todo lo que se guardó: lo cargado debe cuadrar con eso.
            var paidInSave = data.placements.Where(p => _catalog.ContainsKey(p.itemId)).Sum(p => p.paidCost) + 999;
            GridSnapshot.AssertConsistent(loaded.Grid, loaded.Wallet, coinsBefore + paidInSave, "Carga");
        }

        [Test]
        public void Restore_DuplicatedIdWhoseFirstCopyDoesNotFit_RefundsNothing()
        {
            // De un id cuenta la copia que quedó colocada: la otra nunca se pagó, aunque venga antes.
            var data = Capture();
            data.placements.Add(new PlacedItemSave { id = 90, itemId = "Banca", x = 19, y = 0, paidCost = 120 });
            data.placements.Add(new PlacedItemSave { id = 90, itemId = "Banca", x = 14, y = 12, paidCost = 120 });
            var loaded = Restore(data);
            Assert.IsNotNull(loaded.Grid.GetPlacement(90));
            Assert.AreEqual(data.coins, loaded.Wallet.Coins);
        }

        [Test]
        public void ADuplicatedIdIsRemovedWithoutRefund()
        {
            var data = Capture();
            var enclosure = data.placements.Single(p => p.itemId == "RecintoPequeno");
            data.placements.Add(new PlacedItemSave { id = enclosure.id, itemId = "RecintoPequeno", x = 14, y = 0, paidCost = 150 });
            var loaded = Restore(data);
            Assert.AreEqual(1, loaded.Repairs.Count);
            Assert.AreEqual(data.coins, loaded.Wallet.Coins, "Una copia con id repetido nunca se pagó");
        }

        [Test]
        public void ABrokenSizeOrHugeCoinsAreRepairedInsteadOfCrashing()
        {
            var loaded = Restore(SaveGame.FromJson("{\"version\":1,\"coins\":2147483600,\"placements\":[{\"id\":1,\"itemId\":\"Arbol\",\"x\":50,\"y\":0,\"paidCost\":500}]}"));
            Assert.GreaterOrEqual(loaded.Grid.Width, 1);
            Assert.GreaterOrEqual(loaded.Grid.Height, 1);
            Assert.AreEqual(int.MaxValue, loaded.Wallet.Coins);
            Assert.IsTrue(loaded.Repairs.Any(r => r.Contains("Grilla")));
        }

        [Test]
        public void BrokenAnimalStateIsRepaired()
        {
            var data = Capture();
            data.animals[0].food = float.NaN;
            data.animals[0].water = 250f;
            data.animals[0].fun = -4f;
            data.animals[0].inClinic = true; // en la clínica sin estar enfermo
            data.animals[1].id = data.animals[0].id;
            data.animals[1].recoveryDaysLeft = -3f;
            var loaded = Restore(data);
            var a = loaded.Animals[0];
            Assert.AreEqual(0f, a.food);
            Assert.AreEqual(100f, a.water);
            Assert.AreEqual(0f, a.fun);
            Assert.IsFalse(a.inClinic);
            Assert.AreNotEqual(loaded.Animals[0].id, loaded.Animals[1].id);
            Assert.GreaterOrEqual(loaded.Animals[1].recoveryDaysLeft, 0f);
            Assert.GreaterOrEqual(loaded.Repairs.Count, 3);
        }

        [Test]
        public void PoopsOfARemovedEnclosureAreNotSaved()
        {
            var grid = new ParkGrid(10, 10);
            var editor = new ParkEditor(grid, _wallet, TestData.Gifts);
            editor.Place(_catalog["RecintoPequeno"], 0, 0);
            var id = grid.GetCell(0, 0).EnclosureId;
            var cleaning = new CleaningSystem(_settings);
            cleaning.SetPoops(id, 4);
            editor.RemoveAt(0, 0);
            var data = SaveGame.Capture(_wallet, _clock, grid, cleaning, new List<AnimalState>(), TestData.Reserve(), new RescueRanch.Inventory.Backpack(), new RescueRanch.Inventory.ForageZone(RescueRanch.Animals.Zone.Forest), new RescueRanch.Inventory.ForageZone(RescueRanch.Animals.Zone.Jungle), TestData.Missions, TestData.Neighbors, TestData.Employees, TestData.Gifts);
            Assert.IsEmpty(data.poops);
            Assert.IsEmpty(Restore(data).Repairs);
        }

        [Test]
        public void AnimalsWhoseEnclosureIsGoneWaitInTheTransportBox()
        {
            var data = Capture();
            data.placements.RemoveAll(p => p.itemId != "RecintoPequeno" && p.itemId != "Banca");
            data.placements.Single(p => p.itemId == "RecintoPequeno").x = 19; // ya no cabe
            var loaded = Restore(data);
            Assert.IsTrue(loaded.Animals.All(a => a.enclosureId == 0));
            Assert.AreEqual(0, loaded.Cleaning.PoopsIn(_enclosureId));
        }

        [Test]
        public void EnclosuresAreRestoredBeforeWhatIsInside()
        {
            var data = Capture();
            data.placements.Reverse();
            var loaded = Restore(data);
            Assert.IsEmpty(loaded.Repairs);
            Assert.AreEqual(GridSnapshot.Of(_grid, _wallet), GridSnapshot.Of(loaded.Grid, loaded.Wallet));
        }

        [Test]
        public void NewItemsAfterLoadingGetFreshIds()
        {
            var loaded = Restore(SaveGame.FromJson(SaveGame.ToJson(Capture())));
            var maxId = loaded.Grid.Placements.Max(p => p.Id);
            var placed = loaded.Grid.Place(_catalog["Flores"], 15, 1, 25);
            Assert.Greater(placed.Id, maxId);
        }
    }
}
