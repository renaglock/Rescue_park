using System.Linq;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.Sanctuary;

namespace RescueRanch.Tests
{
    /// Mover, recintos con animales, puente y arco de flores.
    public class ParkMoveTests
    {
        public static readonly ItemDefinition Bridge = new ItemDefinition("PuenteDeMadera", 80, 3, 1, 2, ItemKind.Bridge, true);
        public static readonly ItemDefinition Arch = new ItemDefinition("ArcoDeFlores", 160, 5, 2, 1, ItemKind.Object, true);

        private ParkGrid _grid;
        private Wallet _wallet;
        private ParkEditor _editor;

        [SetUp]
        public void SetUp()
        {
            _grid = new ParkGrid(12, 10);
            _wallet = new Wallet(2000);
            _editor = new ParkEditor(_grid, _wallet);
        }

        private int IdAt(int x, int y) => _grid.GetPlacementAt(x, y).Id;

        [Test]
        public void Move_Object_IsOneUndoStepAndFree()
        {
            _editor.Place(ParkGridTests.Tree, 1, 1);
            var id = IdAt(1, 1);
            var before = GridSnapshot.Of(_grid, _wallet);
            Assert.AreEqual(EditError.None, _editor.Move(id, 5, 5));
            Assert.AreEqual(id, IdAt(5, 5));
            Assert.IsNull(_grid.GetPlacementAt(1, 1));
            Assert.AreEqual(1950, _wallet.Coins);
            Assert.IsTrue(_editor.Undo());
            Assert.AreEqual(before, GridSnapshot.Of(_grid, _wallet));
        }

        [Test]
        public void Move_Enclosure_CarriesEverythingInside()
        {
            _editor.Place(ParkGridTests.SmallEnclosure, 0, 0);
            _editor.Place(ParkGridTests.Feeder, 1, 1);
            _editor.Place(ParkGridTests.Pond, 2, 2);
            var enclosure = _grid.GetCell(0, 0).EnclosureId;
            var feeder = IdAt(1, 1);
            var before = GridSnapshot.Of(_grid, _wallet);

            Assert.AreEqual(EditError.None, _editor.Move(enclosure, 5, 3));
            Assert.AreEqual(enclosure, _grid.GetCell(5, 3).EnclosureId);
            Assert.AreEqual(feeder, IdAt(6, 4));
            Assert.AreEqual(CellContent.Water, _grid.GetCell(7, 5).Content);
            Assert.AreEqual(0, _grid.GetCell(1, 1).EnclosureId);
            GridSnapshot.AssertConsistent(_grid, _wallet, 2000, "Después de mover");

            Assert.IsTrue(_editor.Undo(), "Mover el recinto con todo es un solo paso");
            Assert.AreEqual(before, GridSnapshot.Of(_grid, _wallet));
        }

        [Test]
        public void Move_DoesNotFit_ChangesNothing()
        {
            _editor.Place(ParkGridTests.SmallEnclosure, 0, 0);
            _editor.Place(ParkGridTests.Feeder, 1, 1);
            _editor.Place(ParkGridTests.Tree, 6, 6);
            var enclosure = _grid.GetCell(0, 0).EnclosureId;
            _editor.ClearHistory();
            var before = GridSnapshot.Of(_grid, _wallet);

            Assert.AreEqual(EditError.Occupied, _editor.Move(enclosure, 5, 5), "El árbol queda debajo");
            Assert.AreEqual(EditError.OutOfBounds, _editor.Move(enclosure, 10, 0));
            Assert.AreEqual(EditError.Occupied, _editor.Move(IdAt(6, 6), 1, 1), "Encima del comedero");
            Assert.AreEqual(EditError.NothingToRemove, _editor.Move(999, 1, 1));
            Assert.AreEqual(before, GridSnapshot.Of(_grid, _wallet));
            Assert.IsFalse(_editor.CanUndo);
        }

        [Test]
        public void PreviewMove_AnyPlace_MatchesMoveAndChangesNothing()
        {
            _editor.Place(ParkGridTests.SmallEnclosure, 0, 0);
            _editor.Place(ParkGridTests.Tree, 6, 6);
            var enclosure = _grid.GetCell(0, 0).EnclosureId;
            _editor.ClearHistory();
            var before = GridSnapshot.Of(_grid, _wallet);
            Assert.AreEqual(EditError.Occupied, _editor.PreviewMove(enclosure, 5, 5));
            Assert.AreEqual(EditError.None, _editor.PreviewMove(enclosure, 1, 1));
            Assert.AreEqual(before, GridSnapshot.Of(_grid, _wallet));
            Assert.IsFalse(_editor.CanUndo);
            Assert.AreEqual(EditError.Occupied, _editor.Move(enclosure, 5, 5));
            Assert.AreEqual(EditError.None, _editor.Move(enclosure, 1, 1));
        }

        [Test]
        public void Move_SamePlace_LeavesNoUndoStep()
        {
            _editor.Place(ParkGridTests.Tree, 1, 1);
            _editor.ClearHistory();
            Assert.AreEqual(EditError.None, _editor.Move(IdAt(1, 1), 1, 1));
            Assert.IsFalse(_editor.CanUndo);
        }

        [Test]
        public void Move_EnclosureWithBridgeOverPond_CarriesBothAndSaves()
        {
            _editor.Place(ParkGridTests.SmallEnclosure, 0, 0);
            _editor.Place(ParkGridTests.Pond, 1, 1);
            _editor.Place(Bridge, 1, 0);
            var enclosure = _grid.GetCell(0, 0).EnclosureId;
            Assert.AreEqual(EditError.None, _editor.Move(enclosure, 6, 5));
            Assert.AreNotEqual(0, _grid.GetCell(7, 5).BridgeId);
            Assert.AreEqual(CellContent.Water, _grid.GetCell(7, 6).Content);
            GridSnapshot.AssertConsistent(_grid, _wallet, 2000, "Recinto con puente");

            var items = new System.Collections.Generic.Dictionary<string, ItemDefinition>
            {
                [ParkGridTests.SmallEnclosure.Id] = ParkGridTests.SmallEnclosure,
                [ParkGridTests.Pond.Id] = ParkGridTests.Pond,
                [Bridge.Id] = Bridge
            };
            var settings = new RescueRanch.Animals.AnimalSettings();
            var data = RescueRanch.Saving.SaveGame.Capture(_wallet, new GameClock(), _grid, new RescueRanch.Animals.CleaningSystem(settings), new System.Collections.Generic.List<RescueRanch.Animals.AnimalState>(), TestData.Reserve(), new RescueRanch.Inventory.Backpack(), new RescueRanch.Inventory.ForageZone(RescueRanch.Animals.Zone.Forest), new RescueRanch.Inventory.ForageZone(RescueRanch.Animals.Zone.Jungle), TestData.Missions, TestData.Neighbors, TestData.Employees);
            var loaded = RescueRanch.Saving.SaveGame.Restore(data, id => items[id], settings, TestData.Levels);
            Assert.IsEmpty(loaded.Repairs);
            Assert.AreEqual(GridSnapshot.Of(_grid, _wallet), GridSnapshot.Of(loaded.Grid, loaded.Wallet));
        }

        [Test]
        public void Move_WaterUnderBridge_ReturnsHoldsBridge()
        {
            _editor.Place(ParkGridTests.Pond, 3, 3);
            _editor.Place(Bridge, 3, 3);
            Assert.AreEqual(EditError.HoldsBridge, _editor.Move(_grid.GetCell(3, 3).PlacementId, 6, 6));
        }

        [Test]
        public void Place_BridgeHalfOnGround_IsAllowedAsABank()
        {
            // Decisión: basta una casilla con agua, para cruzar un arroyo de 1 de ancho apoyando el puente en la orilla.
            _editor.Place(ParkGridTests.Pond, 3, 3);
            Assert.AreEqual(EditError.None, _editor.Preview(Bridge, 3, 2));
            Assert.AreEqual(EditError.NeedsWater, _editor.Preview(Bridge, 5, 2));
        }

        [Test]
        public void Remove_EnclosureWithAnimals_FailsButMoveWorks()
        {
            _editor.Place(ParkGridTests.SmallEnclosure, 0, 0);
            var enclosure = _grid.GetCell(0, 0).EnclosureId;
            _editor.EnclosureHasAnimals = id => id == enclosure;
            Assert.AreEqual(EditError.EnclosureHasAnimals, _editor.RemoveAt(1, 1));
            Assert.IsNotNull(_grid.GetPlacement(enclosure));
            Assert.AreEqual(EditError.None, _editor.Move(enclosure, 4, 4));
            Assert.AreEqual(enclosure, _grid.GetCell(4, 4).EnclosureId, "Conserva su id: los animales siguen adentro");
        }

        [Test]
        public void Place_BridgeOverWater_CountsAsPathAndKeepsWater()
        {
            Assert.AreEqual(EditError.NeedsWater, _editor.Preview(Bridge, 3, 3));
            _editor.Place(ParkGridTests.Pond, 3, 3);
            Assert.AreEqual(EditError.None, _editor.Place(Bridge, 3, 3));
            Assert.IsTrue(_grid.IsWalkable(3, 3));
            Assert.IsTrue(_grid.IsWalkable(3, 4));
            Assert.AreEqual(CellContent.Water, _grid.GetCell(3, 3).Content, "El agua sigue debajo");
            Assert.AreEqual(EditError.Occupied, _editor.Preview(ParkGridTests.Tree, 3, 4), "Nada encima del puente");

            // Al tocar la casilla se quita primero el puente; el agua no se puede quitar con el puente encima.
            var bridge = IdAt(3, 3);
            var pond = _grid.GetCell(3, 3).PlacementId;
            Assert.AreEqual(EditError.HoldsBridge, _editor.Remove(pond));
            Assert.AreEqual(EditError.None, _editor.RemoveAt(3, 3));
            Assert.IsNull(_grid.GetPlacement(bridge));
            Assert.IsFalse(_grid.IsWalkable(3, 3));
            Assert.AreEqual(CellContent.Water, _grid.GetCell(3, 3).Content);
            Assert.IsTrue(_editor.Undo());
            Assert.IsTrue(_grid.IsWalkable(3, 3));
        }

        [Test]
        public void IsWalkable_ArchAndPaths_CountAsPath()
        {
            _editor.Place(Arch, 2, 2);
            _editor.Place(ParkGridTests.Path, 6, 6);
            _editor.Place(ParkGridTests.Tree, 8, 8);
            Assert.IsTrue(_grid.IsWalkable(2, 2) && _grid.IsWalkable(3, 2));
            Assert.IsTrue(_grid.IsWalkable(6, 6));
            Assert.IsFalse(_grid.IsWalkable(8, 8));
            Assert.IsFalse(_grid.IsWalkable(0, 0));
            GridSnapshot.AssertConsistent(_grid, _wallet, 2000, "Arco");
        }

        [Test]
        public void CatalogParse_BridgeAndArch_AreMarked()
        {
            var catalog = CatalogCsv.Parse(TestData.Read("catalogo.csv")).ToDictionary(i => i.Id);
            Assert.AreEqual(ItemKind.Bridge, catalog["PuenteDeMadera"].Kind);
            Assert.IsTrue(catalog["PuenteDeMadera"].CountsAsPath);
            Assert.IsTrue(catalog["ArcoDeFlores"].CountsAsPath);
            Assert.IsFalse(catalog["Banca"].CountsAsPath);
        }
    }
}
