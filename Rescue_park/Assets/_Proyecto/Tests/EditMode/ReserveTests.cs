using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Saving;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// La Reserva: empleados con sueldo y zona, y áreas extra compradas con monedas.
    public class ReserveTests
    {
        private static readonly ItemDefinition Rock = new ItemDefinition("Roca", 10, 1f, 2, 2, ItemKind.Object);

        private EconomySettings _settings;
        private EmployeeSystem _staff;
        private LevelProgress _reserve;

        [SetUp]
        public void SetUp()
        {
            _settings = new EconomySettings();
            _staff = new EmployeeSystem(_settings);
            _reserve = TestData.Reserve();
        }

        // La grilla de 62×46 que piden los lugares de las áreas, con el terreno de la Reserva (50×34).
        private ParkGrid ReserveGrid()
        {
            var grid = new ParkGrid(62, 46);
            LevelTerrain.Apply(grid, _reserve.Current);
            return grid;
        }

        private static AnimalState Hungry(int enclosureId) =>
            new AnimalState { id = 100 + enclosureId, enclosureId = enclosureId, food = 10, water = 10, fun = 10 };

        [Test]
        public void Settings_MatchTheCsv()
        {
            Assert.AreEqual((150, 100, 100), (_settings.keeperWage, _settings.cleanerWage, _settings.janitorWage));
            Assert.AreEqual((6, 6, 150), (_settings.enclosuresPerKeeper, _settings.enclosuresPerCleaner, _settings.visitorsPerJanitor));
            CollectionAssert.AreEqual(new[] { 3000, 4500, 6500, 9000, 12500, 17000, 23000 }, _settings.extraAreaPrices);
            Assert.AreEqual(12, _settings.extraAreaSize);
            // economia.csv: 1.700 casillas en la Reserva, más 144 por área extra, hasta 2.708.
            Assert.AreEqual(2708, 1700 + _settings.extraAreaSlots.Length * 144);
        }

        [Test]
        public void Hire_OnlyInTheReserve()
        {
            Assert.IsFalse(_staff.Hire(Staff.Keeper, new LevelProgress(TestData.Levels, 4)));
            Assert.IsTrue(_staff.Hire(Staff.Keeper, _reserve));
            Assert.IsTrue(_staff.Hire(Staff.Cleaner, _reserve));
            Assert.IsTrue(_staff.Hire(Staff.Janitor, _reserve));
            Assert.AreEqual(350, _staff.Wages);
            Assert.IsTrue(_staff.Fire(Staff.Janitor));
            Assert.IsFalse(_staff.Fire(Staff.Janitor));
            Assert.AreEqual(250, _staff.Wages);
        }

        [Test]
        public void PayDay_AllOrNobody_AndTheyComeBackWhenThereIsMoney()
        {
            _staff.Hire(Staff.Keeper, _reserve);
            _staff.Hire(Staff.Cleaner, _reserve);
            var wallet = new Wallet(200);
            Assert.AreEqual(0, _staff.PayDay(wallet), "Con 200 no alcanza para 250: no viene ninguno");
            Assert.IsFalse(_staff.PresentToday);
            Assert.AreEqual(200, wallet.Coins, "Sueldos impagos no dejan deuda");
            wallet.Add(100);
            Assert.AreEqual(250, _staff.PayDay(wallet));
            Assert.IsTrue(_staff.PresentToday);
            Assert.AreEqual(50, wallet.Coins);
            Assert.AreEqual(0, new EmployeeSystem(_settings).PayDay(wallet), "Sin empleados no se cobra nada");
        }

        [Test]
        public void Working_OnlyThosePaidThisMorning()
        {
            _staff.Hire(Staff.Keeper, _reserve);
            _staff.PayDay(new Wallet(1000));
            _staff.Hire(Staff.Keeper, _reserve);
            _staff.Hire(Staff.Janitor, _reserve);
            Assert.AreEqual(1, _staff.Working(Staff.Keeper), "Quien se contrata después del pago empieza mañana");
            Assert.AreEqual(0, _staff.LitterCleared(150, 10), "El conserje nuevo tampoco trabaja hoy");
            _staff.Fire(Staff.Keeper);
            _staff.Fire(Staff.Keeper);
            Assert.AreEqual(0, _staff.Working(Staff.Keeper), "Quien se despide se va enseguida");
            _staff.PayDay(new Wallet(1000));
            Assert.AreEqual(1, _staff.Working(Staff.Janitor));
        }

        [Test]
        public void Work_KeeperAndCleanerServeSixEnclosuresEach()
        {
            var cleaning = new CleaningSystem(new AnimalSettings());
            var animals = Enumerable.Range(1, 8).Select(Hungry).ToList();
            foreach (var animal in animals) cleaning.SetPoops(animal.enclosureId, 3);
            _staff.Hire(Staff.Keeper, _reserve);
            _staff.Hire(Staff.Cleaner, _reserve);

            Assert.AreEqual((0, 0), _staff.Work(animals, cleaning), "Sin pagar no trabajan");
            _staff.PayDay(new Wallet(1000));
            Assert.AreEqual((6, 6), _staff.Work(animals, cleaning), "Los recintos 1 a 6");
            Assert.AreEqual(NeedsRules.Max, animals[5].food);
            Assert.AreEqual(10, animals[6].food, "El recinto 7 queda fuera de su zona");
            Assert.AreEqual(0, cleaning.PoopsIn(6));
            Assert.AreEqual(3, cleaning.PoopsIn(7));
        }

        [Test]
        public void Work_EnclosuresWithNothingToDo_DoNotTakeASlot()
        {
            // El recinto 1 está vacío, el 2 solo tiene un animal en la clínica (y está limpio) y otro espera en la caja.
            var cleaning = new CleaningSystem(new AnimalSettings());
            var animals = Enumerable.Range(2, 8).Select(Hungry).ToList();
            animals[0].inClinic = true;
            var inBox = Hungry(0);
            animals.Add(inBox);
            foreach (var id in Enumerable.Range(3, 7)) cleaning.SetPoops(id, 3);
            _staff.Hire(Staff.Keeper, _reserve);
            _staff.Hire(Staff.Cleaner, _reserve);
            _staff.PayDay(new Wallet(1000));

            Assert.AreEqual((6, 6), _staff.Work(animals, cleaning), "Los recintos 3 a 8");
            Assert.AreEqual(10, animals[0].food, "En la clínica la cuida la clínica");
            Assert.AreEqual(10, inBox.food, "La caja de transporte no es un recinto");
            Assert.AreEqual(NeedsRules.Max, animals[6].food, "Recinto 8");
            Assert.AreEqual(10, animals[7].food, "Recinto 9: fuera de su zona");
            Assert.AreEqual(3, cleaning.PoopsIn(9));
        }

        [Test]
        public void LitterCleared_JanitorCoversAbout150Visitors()
        {
            _staff.Hire(Staff.Janitor, _reserve);
            Assert.AreEqual(0, _staff.LitterCleared(300, 20), "Sin pagar no viene");
            _staff.PayDay(new Wallet(1000));
            Assert.AreEqual(10, _staff.LitterCleared(300, 20));
            Assert.AreEqual(20, _staff.LitterCleared(100, 20));
            Assert.AreEqual(0, _staff.LitterCleared(0, 0));
        }

        [Test]
        public void Employees_SaveRoundTripAndRepairs()
        {
            _staff.Hire(Staff.Keeper, _reserve);
            _staff.Hire(Staff.Keeper, _reserve);
            _staff.PayDay(new Wallet(1000));
            _staff.Hire(Staff.Cleaner, _reserve);
            var other = new EmployeeSystem(_settings);
            Assert.AreEqual(0, other.Load(_staff.ToArray()));
            CollectionAssert.AreEqual(_staff.ToArray(), other.ToArray());
            Assert.AreEqual((2, 0), (other.Working(Staff.Keeper), other.Working(Staff.Cleaner)), "El limpiador nuevo sigue esperando a mañana");

            // Cuántos hay (-1 y 999 se corrigen) y cuántos cobraron (nunca más de los que hay).
            Assert.AreEqual(3, other.Load(new[] { -1, 999, 0, 3, 5, 0 }));
            Assert.AreEqual(0, other.Count(Staff.Keeper));
            Assert.AreEqual(_settings.maxEmployeesPerKind, other.Count(Staff.Cleaner));
            Assert.AreEqual(5, other.Working(Staff.Cleaner));
            Assert.AreEqual(1, other.Load(new[] { 1, 0, 0 }), "Sin lo que se pagó en la mañana");
            Assert.AreEqual(0, other.Working(Staff.Keeper));
            Assert.AreEqual(0, other.Load(null));
        }

        [Test]
        public void ExtraArea_BuyInTheReserve_PricesGoUp_ThenPlaceThere()
        {
            var grid = ReserveGrid();
            var wallet = new Wallet(8000);
            Assert.AreEqual(EditError.OutsideTerrain, grid.Validate(Rock, 2, 36, 1000));
            Assert.IsFalse(ExtraAreaRules.TryBuy(0, grid, new LevelProgress(TestData.Levels, 4), wallet, _settings), "Solo en la Reserva");
            Assert.IsTrue(ExtraAreaRules.TryBuy(0, grid, _reserve, wallet, _settings));
            Assert.AreEqual(5000, wallet.Coins);
            Assert.AreEqual(EditError.None, grid.Validate(Rock, 2, 36, 1000));
            Assert.AreEqual(EditError.OutsideTerrain, grid.Validate(Rock, 11, 44, 1000), "Medio adentro del área y medio afuera de la grilla");
            Assert.AreEqual(EditError.OutsideTerrain, grid.Validate(Rock, 13, 36, 1000), "El área de al lado no se compró");
            Assert.AreEqual(EditError.None, grid.Validate(Rock, 3, 33, 1000), "Una roca puede quedar entre la Reserva y el área");
            Assert.IsFalse(ExtraAreaRules.TryBuy(0, grid, _reserve, wallet, _settings), "Ya comprada");
            Assert.AreEqual(4500, ExtraAreaRules.NextPrice(grid, _settings));
            Assert.IsTrue(ExtraAreaRules.TryBuy(4, grid, _reserve, wallet, _settings));
            Assert.IsFalse(ExtraAreaRules.TryBuy(5, grid, _reserve, wallet, _settings), "Quedan 500 y la tercera cuesta 6.500");
            Assert.AreEqual(500, wallet.Coins);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 5, 6 }, ExtraAreaRules.FreeSlots(grid, _settings));
        }

        [Test]
        public void ExtraArea_AllSevenOpen2708Cells_AndASmallGridRefuses()
        {
            var grid = ReserveGrid();
            var wallet = new Wallet(100000);
            for (var slot = 0; slot < 7; slot++) Assert.IsTrue(ExtraAreaRules.TryBuy(slot, grid, _reserve, wallet, _settings));
            Assert.AreEqual(-1, ExtraAreaRules.NextPrice(grid, _settings));
            var open = 0;
            for (var x = 0; x < grid.Width; x++)
                for (var y = 0; y < grid.Height; y++)
                    if (grid.IsOpen(x, y)) open++;
            Assert.AreEqual(2708, open);
            Assert.AreEqual(100000 - _settings.extraAreaPrices.Sum(), wallet.Coins);

            var small = new ParkGrid(50, 34);
            Assert.IsFalse(ExtraAreaRules.TryBuy(0, small, _reserve, wallet, _settings), "El área no cabe en una grilla del tamaño de la Reserva");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => small.AddOpenArea(new RectInt(45, 30, 12, 12)));
        }

        [Test]
        public void IsOpen_OutsideTheGrid_IsFalse()
        {
            var grid = ReserveGrid();
            Assert.IsTrue(grid.IsOpen(0, 0));
            Assert.IsFalse(grid.IsOpen(-1, -1));
            Assert.IsFalse(grid.IsOpen(-1, 5));
        }

        [Test]
        public void Validate_TheCornerBetweenTheAreas_StaysClosed()
        {
            // Con las 7 áreas compradas siguen cerradas las casillas x 48-49 desde y 34, y x 50-61 desde y 36.
            var grid = ReserveGrid();
            var wallet = new Wallet(100000);
            for (var slot = 0; slot < 7; slot++) ExtraAreaRules.TryBuy(slot, grid, _reserve, wallet, _settings);
            Assert.AreEqual(EditError.None, grid.Validate(Rock, 46, 36, 1000), "Dentro del área de arriba a la derecha");
            Assert.AreEqual(EditError.OutsideTerrain, grid.Validate(Rock, 47, 36, 1000), "Medio en el área y medio en la esquina");
            Assert.AreEqual(EditError.OutsideTerrain, grid.Validate(Rock, 48, 33, 1000), "Medio en la Reserva y medio en la esquina");
            Assert.AreEqual(EditError.None, grid.Validate(Rock, 52, 34, 1000), "Dentro del área de la derecha");
            Assert.AreEqual(EditError.OutsideTerrain, grid.Validate(Rock, 52, 35, 1000), "Medio en el área y medio sobre ella");
        }

        [Test]
        public void Editor_MoveIntoAnExtraArea_UndoRestoresParkAndCoins()
        {
            var grid = ReserveGrid();
            ExtraAreaRules.TryBuy(0, grid, _reserve, new Wallet(3000), _settings);
            var wallet = new Wallet(100);
            var editor = new ParkEditor(grid, wallet, TestData.Gifts);
            var start = GridSnapshot.Of(grid, wallet);

            Assert.AreEqual(EditError.None, editor.Place(Rock, 2, 30));
            var id = grid.GetPlacementAt(2, 30).Id;
            Assert.AreEqual(EditError.None, editor.Move(id, 2, 40), "De la Reserva al área extra");
            Assert.AreEqual(EditError.OutsideTerrain, editor.Move(id, 13, 40), "El área de al lado no se compró");
            Assert.AreEqual(EditError.None, editor.Place(Rock, 6, 40), "Colocar dentro del área extra");
            Assert.AreEqual(80, wallet.Coins);

            Assert.IsTrue(editor.Undo());
            Assert.IsTrue(editor.Undo());
            Assert.AreEqual(id, grid.GetPlacementAt(2, 30)?.Id, "La primera roca vuelve a la Reserva");
            Assert.IsTrue(editor.Undo());
            Assert.AreEqual(start, GridSnapshot.Of(grid, wallet));
        }

        [Test]
        public void ExtraArea_SavedAndRestoredBeforeWhatIsOnIt()
        {
            var grid = ReserveGrid();
            ExtraAreaRules.TryBuy(0, grid, _reserve, new Wallet(5000), _settings);
            grid.Place(Rock, 2, 36, 10);
            var settings = new AnimalSettings();
            var data = SaveGame.Capture(new Wallet(0), new GameClock(), grid, new CleaningSystem(settings), new List<AnimalState>(), _reserve,
                new RescueRanch.Inventory.Backpack(), new RescueRanch.Inventory.ForageZone(Zone.Forest), new RescueRanch.Inventory.ForageZone(Zone.Jungle),
                TestData.Missions, TestData.Neighbors, _staff, TestData.Gifts);
            var loaded = SaveGame.Restore(SaveGame.FromJson(SaveGame.ToJson(data)), id => id == Rock.Id ? Rock : null, settings, TestData.Levels);
            Assert.IsEmpty(loaded.Repairs);
            Assert.AreEqual(1, loaded.Grid.ExtraAreas.Count);
            Assert.AreEqual(1, loaded.Grid.Placements.Count(), "La roca del área extra sigue ahí");

            data.extraAreas = new[] { 100, 100, 12, 12, 0 };
            var broken = SaveGame.Restore(data, id => id == Rock.Id ? Rock : null, settings, TestData.Levels);
            Assert.AreEqual(0, broken.Grid.ExtraAreas.Count);
            Assert.AreEqual(0, broken.Grid.Placements.Count(), "Sin el área, la roca se quita y se devuelve");
            Assert.GreaterOrEqual(broken.Repairs.Count, 3);
        }

        [Test]
        public void SetOpenArea_KeepsWhatIsOnTheExtraAreas()
        {
            var grid = ReserveGrid();
            ExtraAreaRules.TryBuy(4, grid, _reserve, new Wallet(5000), _settings);
            grid.Place(Rock, 55, 5, 10);
            Assert.DoesNotThrow(() => grid.SetOpenArea(10, 10), "La roca está en el área extra, no en el rectángulo del nivel");
            grid.SetOpenArea(50, 34);
            grid.Place(Rock, 20, 20, 10);
            Assert.Throws<System.InvalidOperationException>(() => grid.SetOpenArea(10, 10));
        }
    }
}
