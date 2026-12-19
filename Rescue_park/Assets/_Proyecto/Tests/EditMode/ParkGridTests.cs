using System;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Sanctuary;

namespace RescueRanch.Tests
{
    public class ParkGridTests
    {
        public static readonly ItemDefinition Tree = new ItemDefinition("Arbol", 50, 2, 1, 1, ItemKind.Object);
        public static readonly ItemDefinition Bench = new ItemDefinition("Banca", 120, 4, 2, 1, ItemKind.Object);
        public static readonly ItemDefinition Path = new ItemDefinition("CaminoDeTierra", 2, 0, 1, 1, ItemKind.Path);
        public static readonly ItemDefinition Pond = new ItemDefinition("Estanque", 15, 0.5f, 1, 1, ItemKind.Water);
        public static readonly ItemDefinition SmallEnclosure = new ItemDefinition("RecintoPequeno", 150, 0, 3, 3, ItemKind.Enclosure);
        public static readonly ItemDefinition Feeder = new ItemDefinition("Comedero", 30, 0, 1, 1, ItemKind.Object);

        private const int Rich = 100000;
        private ParkGrid _grid;

        [SetUp]
        public void SetUp()
        {
            _grid = new ParkGrid(10, 8);
        }

        [Test]
        public void EmptyGroundAcceptsAnObject()
        {
            Assert.AreEqual(EditError.None, _grid.Validate(Bench, 0, 0, Rich));
            Assert.AreEqual(EditError.None, _grid.Validate(Bench, 8, 7, Rich));
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(9, 0)]
        [TestCase(0, 8)]
        public void ObjectsMustBeFullyInsideTheGrid(int x, int y)
        {
            Assert.AreEqual(EditError.OutOfBounds, _grid.Validate(Bench, x, y, Rich));
        }

        [Test]
        public void ObjectsHalfOutOnTopOrRightAreOutOfBounds()
        {
            var big = new ItemDefinition("Fuente", 520, 14, 2, 2, ItemKind.Object);
            Assert.AreEqual(EditError.OutOfBounds, _grid.Validate(big, 0, _grid.Height - 1, Rich));
            Assert.AreEqual(EditError.OutOfBounds, _grid.Validate(big, _grid.Width - 1, 0, Rich));
            Assert.AreEqual(EditError.None, _grid.Validate(big, _grid.Width - 2, _grid.Height - 2, Rich));
        }

        [Test]
        public void CellsWithObjectsOrPathsAreOccupied()
        {
            _grid.Place(Tree, 3, 3, Tree.Cost);
            _grid.Place(Path, 6, 3, Path.Cost);
            Assert.AreEqual(EditError.Occupied, _grid.Validate(Bench, 2, 3, Rich));
            Assert.AreEqual(EditError.Occupied, _grid.Validate(Tree, 6, 3, Rich));
            Assert.AreEqual(EditError.Occupied, _grid.Validate(Path, 6, 3, Rich));
            Assert.AreEqual(EditError.None, _grid.Validate(Bench, 4, 3, Rich));
        }

        [Test]
        public void WaterIsReportedAsWater()
        {
            _grid.Place(Pond, 5, 5, Pond.Cost);
            Assert.AreEqual(EditError.Water, _grid.Validate(Bench, 4, 5, Rich));
            Assert.AreEqual(EditError.Water, _grid.Validate(Path, 5, 5, Rich));
        }

        [Test]
        public void OccupiedWinsOverWater()
        {
            _grid.Place(Pond, 0, 0, Pond.Cost);
            _grid.Place(Tree, 1, 0, Tree.Cost);
            Assert.AreEqual(EditError.Occupied, _grid.Validate(Bench, 0, 0, Rich));
        }

        [Test]
        public void CoinsAreCheckedAfterSpace()
        {
            Assert.AreEqual(EditError.NotEnoughCoins, _grid.Validate(Bench, 0, 0, 119));
            Assert.AreEqual(EditError.None, _grid.Validate(Bench, 0, 0, 120));
            Assert.AreEqual(EditError.OutOfBounds, _grid.Validate(Bench, 9, 0, 0));
        }

        [Test]
        public void CellsKnowWhatIsOnTop()
        {
            _grid.Place(Tree, 0, 0, Tree.Cost);
            _grid.Place(Path, 1, 0, Path.Cost);
            _grid.Place(Pond, 2, 0, Pond.Cost);
            Assert.AreEqual(CellContent.Object, _grid.GetCell(0, 0).Content);
            Assert.AreEqual(CellContent.Path, _grid.GetCell(1, 0).Content);
            Assert.AreEqual(CellContent.Water, _grid.GetCell(2, 0).Content);
            Assert.AreEqual(CellContent.Ground, _grid.GetCell(3, 0).Content);
        }

        [Test]
        public void ItemsGoInsideAnEnclosureButNotAcrossItsFence()
        {
            var enclosure = _grid.Place(SmallEnclosure, 2, 2, SmallEnclosure.Cost);
            Assert.AreEqual(CellContent.Ground, _grid.GetCell(3, 3).Content);
            Assert.AreEqual(enclosure.Id, _grid.GetCell(3, 3).EnclosureId);

            Assert.AreEqual(EditError.None, _grid.Validate(Feeder, 3, 3, Rich));
            Assert.AreEqual(EditError.None, _grid.Validate(Pond, 4, 4, Rich));
            Assert.AreEqual(EditError.CrossesFence, _grid.Validate(Bench, 4, 2, Rich));
            Assert.AreEqual(EditError.CrossesFence, _grid.Validate(Bench, 1, 2, Rich));

            var feeder = _grid.Place(Feeder, 3, 3, Feeder.Cost);
            CollectionAssert.AreEqual(new[] { feeder }, _grid.ItemsInEnclosure(enclosure.Id).ToArray());
        }

        [Test]
        public void EnclosuresDoNotOverlapAnythingPlaced()
        {
            _grid.Place(SmallEnclosure, 0, 0, SmallEnclosure.Cost);
            _grid.Place(Tree, 5, 5, Tree.Cost);
            Assert.AreEqual(EditError.Occupied, _grid.Validate(SmallEnclosure, 2, 2, Rich));
            Assert.AreEqual(EditError.Occupied, _grid.Validate(SmallEnclosure, 4, 4, Rich));
            Assert.AreEqual(EditError.None, _grid.Validate(SmallEnclosure, 3, 0, Rich));
        }

        [Test]
        public void AnEnclosureWithThingsInsideCannotBeRemoved()
        {
            var enclosure = _grid.Place(SmallEnclosure, 0, 0, SmallEnclosure.Cost);
            var feeder = _grid.Place(Feeder, 1, 1, Feeder.Cost);
            Assert.AreEqual(EditError.EnclosureNotEmpty, _grid.CanRemove(enclosure.Id));
            _grid.Remove(feeder.Id);
            Assert.AreEqual(EditError.None, _grid.CanRemove(enclosure.Id));
            _grid.Remove(enclosure.Id);
            Assert.AreEqual(0, _grid.GetCell(1, 1).EnclosureId);
        }

        [Test]
        public void RemoveFreesTheCellsAndUnknownIdsFail()
        {
            var bench = _grid.Place(Bench, 0, 0, Bench.Cost);
            _grid.Remove(bench.Id);
            Assert.AreEqual(CellContent.Ground, _grid.GetCell(1, 0).Content);
            Assert.AreEqual(EditError.NothingToRemove, _grid.CanRemove(bench.Id));
            Assert.Throws<InvalidOperationException>(() => _grid.Remove(bench.Id));
        }

        [Test]
        public void PlaceRefusesWhatValidateRefuses()
        {
            _grid.Place(Tree, 0, 0, Tree.Cost);
            Assert.Throws<InvalidOperationException>(() => _grid.Place(Bench, 0, 0, Bench.Cost));
            Assert.Throws<InvalidOperationException>(() => _grid.Place(Bench, 9, 0, Bench.Cost));
        }

        [Test]
        public void GetPlacementAtPrefersTheItemOverItsEnclosure()
        {
            var enclosure = _grid.Place(SmallEnclosure, 0, 0, SmallEnclosure.Cost);
            var feeder = _grid.Place(Feeder, 1, 1, Feeder.Cost);
            Assert.AreSame(feeder, _grid.GetPlacementAt(1, 1));
            Assert.AreSame(enclosure, _grid.GetPlacementAt(0, 0));
            Assert.IsNull(_grid.GetPlacementAt(5, 5));
            Assert.IsNull(_grid.GetPlacementAt(-1, 5));
        }
    }
}
