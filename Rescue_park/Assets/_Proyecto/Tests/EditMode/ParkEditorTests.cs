using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.Sanctuary;

namespace RescueRanch.Tests
{
    public class ParkEditorTests
    {
        private ParkGrid _grid;
        private Wallet _wallet;
        private ParkEditor _editor;

        [SetUp]
        public void SetUp()
        {
            _grid = new ParkGrid(10, 8);
            _wallet = new Wallet(600);
            _editor = new ParkEditor(_grid, _wallet);
        }

        [Test]
        public void PlacingChargesTheCost()
        {
            Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.SmallEnclosure, 0, 0));
            Assert.AreEqual(450, _wallet.Coins);
            Assert.AreEqual(1, _grid.Placements.Count());
        }

        [Test]
        public void PreviewDoesNotChargeAnything()
        {
            Assert.AreEqual(EditError.None, _editor.Preview(ParkGridTests.Bench, 0, 0));
            Assert.AreEqual(600, _wallet.Coins);
            Assert.IsEmpty(_grid.Placements);
        }

        [Test]
        public void WithoutEnoughCoinsNothingChanges()
        {
            var wallet = new Wallet(100);
            var editor = new ParkEditor(_grid, wallet);
            Assert.AreEqual(EditError.NotEnoughCoins, editor.Place(ParkGridTests.Bench, 0, 0));
            Assert.AreEqual(100, wallet.Coins);
            Assert.IsEmpty(_grid.Placements);
            Assert.IsFalse(editor.CanUndo);
        }

        [Test]
        public void CoinsCanReachExactlyZeroButNeverBelow()
        {
            var wallet = new Wallet(120);
            var editor = new ParkEditor(_grid, wallet);
            Assert.AreEqual(EditError.None, editor.Place(ParkGridTests.Bench, 0, 0));
            Assert.AreEqual(0, wallet.Coins);
            Assert.AreEqual(EditError.NotEnoughCoins, editor.Place(ParkGridTests.Path, 5, 5));
            Assert.AreEqual(0, wallet.Coins);
        }

        [Test]
        public void RemovingRefundsAllThatWasPaid()
        {
            _editor.Place(ParkGridTests.Bench, 0, 0);
            Assert.AreEqual(EditError.None, _editor.RemoveAt(1, 0));
            Assert.AreEqual(600, _wallet.Coins);
            Assert.IsEmpty(_grid.Placements);
        }

        [Test]
        public void RemovingAnEmptyCellOrAFullEnclosureFails()
        {
            Assert.AreEqual(EditError.NothingToRemove, _editor.RemoveAt(3, 3));
            _editor.Place(ParkGridTests.SmallEnclosure, 0, 0);
            _editor.Place(ParkGridTests.Feeder, 1, 1);
            Assert.AreEqual(EditError.EnclosureNotEmpty, _editor.RemoveAt(0, 0));
            Assert.AreEqual(420, _wallet.Coins);
        }

        [Test]
        public void UndoPlaceReturnsGridAndCoins()
        {
            var before = GridSnapshot.Of(_grid, _wallet);
            _editor.Place(ParkGridTests.SmallEnclosure, 2, 2);
            Assert.IsTrue(_editor.Undo());
            Assert.AreEqual(before, GridSnapshot.Of(_grid, _wallet));
        }

        [Test]
        public void UndoRemovePutsTheSameItemBackAndChargesAgain()
        {
            _editor.Place(ParkGridTests.Tree, 4, 4);
            var before = GridSnapshot.Of(_grid, _wallet);
            _editor.RemoveAt(4, 4);
            Assert.IsTrue(_editor.Undo());
            Assert.AreEqual(before, GridSnapshot.Of(_grid, _wallet));
            Assert.AreEqual(550, _wallet.Coins);
        }

        [Test]
        public void UndoingEverythingGoesBackToTheStart()
        {
            var start = GridSnapshot.Of(_grid, _wallet);
            _editor.Place(ParkGridTests.SmallEnclosure, 0, 0);
            _editor.Place(ParkGridTests.Feeder, 1, 1);
            _editor.Place(ParkGridTests.Path, 5, 0);
            _editor.RemoveAt(1, 1);
            _editor.Place(ParkGridTests.Pond, 1, 1);
            while (_editor.Undo()) { }
            Assert.AreEqual(start, GridSnapshot.Of(_grid, _wallet));
            Assert.IsFalse(_editor.CanUndo);
        }

        [Test]
        public void ClearHistoryForgetsTheSteps()
        {
            _editor.Place(ParkGridTests.Tree, 0, 0);
            _editor.ClearHistory();
            Assert.IsFalse(_editor.Undo());
            Assert.AreEqual(550, _wallet.Coins);
        }

        [Test]
        public void EventsFireOnPlaceRemoveAndUndo()
        {
            var placed = 0;
            var removed = 0;
            _editor.ItemPlaced += _ => placed++;
            _editor.ItemRemoved += _ => removed++;
            _editor.Place(ParkGridTests.Tree, 0, 0);
            _editor.RemoveAt(0, 0);
            _editor.Undo();
            _editor.Undo();
            Assert.AreEqual(2, placed);
            Assert.AreEqual(2, removed);
        }

        [Test]
        public void WalletRejectsNegativeAmounts()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new Wallet(-1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _wallet.Add(-5));
            Assert.IsFalse(_wallet.TrySpend(601));
            Assert.AreEqual(600, _wallet.Coins);
        }
    }

    public class ParkEditorStressTests
    {
        [Test]
        public void ThousandsOfRandomActionsKeepTheParkConsistent()
        {
            var catalog = CatalogCsv.Parse(TestData.Read("catalogo.csv"));
            var random = new System.Random(19122026);
            var grid = new ParkGrid(20, 16);
            var wallet = new Wallet(5000);
            var editor = new ParkEditor(grid, wallet);
            // Foto de antes de cada acción que tuvo éxito: deshacer debe volver exactamente a ella.
            var history = new Stack<string>();
            int placed = 0, removed = 0, undone = 0;

            for (var step = 0; step < 5000; step++)
            {
                var roll = random.NextDouble();
                var before = GridSnapshot.Of(grid, wallet);
                if (roll < 0.55)
                {
                    var item = catalog[random.Next(catalog.Count)];
                    var x = random.Next(-2, grid.Width);
                    var y = random.Next(-2, grid.Height);
                    var expected = grid.Validate(item, x, y, wallet.Coins);
                    var result = editor.Place(item, x, y);
                    Assert.AreEqual(expected, result, $"Paso {step}: Place no respetó a Validate");
                    if (result == EditError.None) { history.Push(before); placed++; }
                    else Assert.AreEqual(before, GridSnapshot.Of(grid, wallet), $"Paso {step}: un Place fallido cambió algo");
                }
                else if (roll < 0.8)
                {
                    var result = editor.RemoveAt(random.Next(grid.Width), random.Next(grid.Height));
                    if (result == EditError.None) { history.Push(before); removed++; }
                    else Assert.AreEqual(before, GridSnapshot.Of(grid, wallet), $"Paso {step}: un Remove fallido cambió algo");
                }
                else
                {
                    Assert.AreEqual(history.Count > 0, editor.Undo(), $"Paso {step}: Undo");
                    if (history.Count > 0)
                    {
                        Assert.AreEqual(history.Pop(), GridSnapshot.Of(grid, wallet), $"Paso {step}: deshacer no dejó todo igual");
                        undone++;
                    }
                }

                GridSnapshot.AssertConsistent(grid, wallet, 5000, $"Paso {step}");
            }

            // Que la prueba de verdad haya ejercitado las tres acciones.
            Assert.Greater(placed, 300);
            Assert.Greater(removed, 100);
            Assert.Greater(undone, 100);
        }
    }

    public static class GridSnapshot
    {
        public static string Of(ParkGrid grid, Wallet wallet)
        {
            var parts = new List<string> { $"coins={wallet.Coins}" };
            parts.AddRange(grid.Placements.Select(p => $"{p.Id}:{p.Item.Id}@{p.X},{p.Y}${p.PaidCost}"));
            for (var x = 0; x < grid.Width; x++)
            for (var y = 0; y < grid.Height; y++)
            {
                var c = grid.GetCell(x, y);
                parts.Add($"{(int)c.Content}.{c.PlacementId}.{c.EnclosureId}");
            }

            return string.Join("|", parts);
        }

        // Nada superpuesto ni fuera de la grilla, celdas y objetos de acuerdo, y monedas que cuadran.
        public static void AssertConsistent(ParkGrid grid, Wallet wallet, int startingCoins, string where)
        {
            Assert.GreaterOrEqual(wallet.Coins, 0, where);
            Assert.AreEqual(startingCoins - grid.Placements.Sum(p => p.PaidCost), wallet.Coins, $"{where}: las monedas no cuadran");

            var objectOwner = new int[grid.Width, grid.Height];
            var enclosureOwner = new int[grid.Width, grid.Height];
            foreach (var p in grid.Placements)
            {
                Assert.IsTrue(grid.IsInside(p.X, p.Y) && grid.IsInside(p.X + p.Item.Width - 1, p.Y + p.Item.Height - 1), $"{where}: {p.Item.Id} fuera de la grilla");
                var owner = p.Item.Kind == ItemKind.Enclosure ? enclosureOwner : objectOwner;
                for (var x = p.X; x < p.X + p.Item.Width; x++)
                for (var y = p.Y; y < p.Y + p.Item.Height; y++)
                {
                    Assert.AreEqual(0, owner[x, y], $"{where}: {p.Item.Id} se superpone en ({x},{y})");
                    owner[x, y] = p.Id;
                }
            }

            for (var x = 0; x < grid.Width; x++)
            for (var y = 0; y < grid.Height; y++)
            {
                var cell = grid.GetCell(x, y);
                Assert.AreEqual(objectOwner[x, y], cell.PlacementId, $"{where}: celda ({x},{y})");
                Assert.AreEqual(enclosureOwner[x, y], cell.EnclosureId, $"{where}: recinto en ({x},{y})");
                Assert.AreEqual(cell.PlacementId == 0, cell.Content == CellContent.Ground, $"{where}: contenido en ({x},{y})");
            }

            // Ningún objeto cruza una cerca.
            foreach (var p in grid.Placements.Where(p => p.Item.Kind != ItemKind.Enclosure))
            for (var x = p.X; x < p.X + p.Item.Width; x++)
            for (var y = p.Y; y < p.Y + p.Item.Height; y++)
                Assert.AreEqual(enclosureOwner[p.X, p.Y], enclosureOwner[x, y], $"{where}: {p.Item.Id} cruza una cerca");
        }
    }
}
