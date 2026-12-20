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
            _editor = new ParkEditor(_grid, _wallet, TestData.Gifts);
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
            var editor = new ParkEditor(_grid, wallet, TestData.Gifts);
            Assert.AreEqual(EditError.NotEnoughCoins, editor.Place(ParkGridTests.Bench, 0, 0));
            Assert.AreEqual(100, wallet.Coins);
            Assert.IsEmpty(_grid.Placements);
            Assert.IsFalse(editor.CanUndo);
        }

        [Test]
        public void CoinsCanReachExactlyZeroButNeverBelow()
        {
            var wallet = new Wallet(120);
            var editor = new ParkEditor(_grid, wallet, TestData.Gifts);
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
        private static bool TryFindWater(ParkGrid grid, System.Random random, out (int x, int y) cell)
        {
            var water = new List<(int x, int y)>();
            for (var x = 0; x < grid.Width; x++)
                for (var y = 0; y < grid.Height; y++)
                    if (grid.GetCell(x, y).Content == CellContent.Water) water.Add((x, y));
            cell = water.Count > 0 ? water[random.Next(water.Count)] : default;
            return water.Count > 0;
        }

        // Una casilla libre junto a un camino que se alcanza desde la entrada (o la entrada misma si está libre).
        private static bool TryFindPathEdge(ParkGrid grid, System.Random random, out (int x, int y) cell)
        {
            var reachable = ParkPaths.Reachable(grid);
            var free = new List<(int x, int y)>();
            var entrance = grid.GetCell(grid.Entrance.x, grid.Entrance.y);
            if (entrance.Content == CellContent.Ground && entrance.EnclosureId == 0) free.Add((grid.Entrance.x, grid.Entrance.y));
            for (var x = 0; x < grid.Width; x++)
                for (var y = 0; y < grid.Height; y++)
                    if (reachable[x, y] && ParkPaths.IsVisitorWalkable(grid, x, y))
                        foreach (var (nx, ny) in new[] { (x + 1, y), (x, y + 1), (x - 1, y), (x, y - 1) })
                            if (grid.IsInside(nx, ny) && grid.GetCell(nx, ny).Content == CellContent.Ground && grid.GetCell(nx, ny).BridgeId == 0) free.Add((nx, ny));
            cell = free.Count > 0 ? free[random.Next(free.Count)] : default;
            return free.Count > 0;
        }

        [Test]
        public void ThousandsOfRandomActionsKeepTheParkConsistent()
        {
            var catalog = CatalogCsv.Parse(TestData.Read("catalogo.csv"));
            var random = new System.Random(19122026);
            var grid = new ParkGrid(20, 16);
            var wallet = new Wallet(5000);
            var editor = new ParkEditor(grid, wallet, TestData.Gifts);
            // Foto de antes de cada acción que tuvo éxito: deshacer debe volver exactamente a ella.
            var history = new Stack<string>();
            int placed = 0, removed = 0, undone = 0, moved = 0, saves = 0, movedEnclosuresWithContents = 0, bridgesPlaced = 0;
            var byId = catalog.ToDictionary(i => i.Id);
            var settings = new RescueRanch.Animals.AnimalSettings();
            var clock = new GameClock();

            for (var step = 0; step < 5000; step++)
            {
                var roll = random.NextDouble();
                var before = GridSnapshot.Of(grid, wallet);
                var accessBefore = ParkPaths.AccessibleTargets(grid);
                EditError result;
                if (roll < 0.45)
                {
                    var item = catalog[random.Next(catalog.Count)];
                    var x = random.Next(-2, grid.Width);
                    var y = random.Next(-2, grid.Height);
                    // Una de cada 10 veces, un puente sobre una casilla con agua: al azar casi nunca pasaría.
                    if (random.NextDouble() < 0.1 && TryFindWater(grid, random, out var water))
                    {
                        item = byId["PuenteDeMadera"];
                        (x, y) = (water.x, water.y - random.Next(2));
                    }
                    var expected = grid.Validate(item, x, y, wallet.Coins, replacingPaths: true);
                    result = editor.Place(item, x, y);
                    Assert.AreEqual(expected, result, $"Paso {step}: Place no respetó a Validate");
                    if (result == EditError.None) { history.Push(before); placed++; if (item.Kind == ItemKind.Bridge) bridgesPlaced++; }
                    else Assert.AreEqual(before, GridSnapshot.Of(grid, wallet), $"Paso {step}: un Place fallido cambió algo");
                }
                else if (roll < 0.62)
                {
                    // La mitad de las veces, un recinto corrido unas casillas: es el caso difícil (se lleva lo de adentro).
                    var enclosures = grid.Placements.Where(p => p.Item.Kind == ItemKind.Enclosure).ToList();
                    var pickEnclosure = enclosures.Count > 0 && random.NextDouble() < 0.5;
                    var target = pickEnclosure ? enclosures[random.Next(enclosures.Count)] : grid.GetPlacementAt(random.Next(grid.Width), random.Next(grid.Height));
                    var x = pickEnclosure ? target.X + random.Next(-2, 3) : random.Next(-2, grid.Width);
                    var y = pickEnclosure ? target.Y + random.Next(-2, 3) : random.Next(-2, grid.Height);
                    var id = target?.Id ?? 0;
                    var expected = editor.PreviewMove(id, x, y);
                    Assert.AreEqual(before, GridSnapshot.Of(grid, wallet), $"Paso {step}: la vista previa de mover cambió algo");
                    result = editor.Move(id, x, y);
                    Assert.AreEqual(expected, result, $"Paso {step}: Move no respetó a PreviewMove");
                    // Mover al mismo lugar no deja paso en el historial.
                    if (result == EditError.None && (x != target.X || y != target.Y))
                    {
                        history.Push(before);
                        moved++;
                        if (target.Item.Kind == ItemKind.Enclosure && grid.ItemsInEnclosure(id).Any()) movedEnclosuresWithContents++;
                    }
                    else Assert.AreEqual(before, GridSnapshot.Of(grid, wallet), $"Paso {step}: un Move fallido cambió algo");
                }
                else if (roll < 0.8)
                {
                    result = editor.RemoveAt(random.Next(grid.Width), random.Next(grid.Height));
                    if (result == EditError.None) { history.Push(before); removed++; }
                    else Assert.AreEqual(before, GridSnapshot.Of(grid, wallet), $"Paso {step}: un Remove fallido cambió algo");
                }
                else
                {
                    result = EditError.None;
                    accessBefore = null; // deshacer vuelve a un parque que ya existió: no revisa el acceso
                    Assert.AreEqual(history.Count > 0, editor.Undo(), $"Paso {step}: Undo");
                    if (history.Count > 0)
                    {
                        Assert.AreEqual(history.Pop(), GridSnapshot.Of(grid, wallet), $"Paso {step}: deshacer no dejó todo igual");
                        undone++;
                    }
                }

                GridSnapshot.AssertConsistent(grid, wallet, 5000, $"Paso {step}");
                AssertKeepsAccess(grid, accessBefore, $"Paso {step}");

                // Cada 250 pasos: guardar y cargar deja todo igual, sin reparaciones.
                if (step % 250 == 0)
                {
                    var data = RescueRanch.Saving.SaveGame.Capture(wallet, clock, grid, new RescueRanch.Animals.CleaningSystem(settings), new List<RescueRanch.Animals.AnimalState>(), TestData.Reserve(), new RescueRanch.Inventory.Backpack(), new RescueRanch.Inventory.ForageZone(RescueRanch.Animals.Zone.Forest), new RescueRanch.Inventory.ForageZone(RescueRanch.Animals.Zone.Jungle), TestData.Missions, TestData.Neighbors, TestData.Employees, TestData.Gifts);
                    var json = RescueRanch.Saving.SaveGame.ToJson(data);
                    var loaded = RescueRanch.Saving.SaveGame.Restore(RescueRanch.Saving.SaveGame.FromJson(json), id => byId.TryGetValue(id, out var i) ? i : null, settings, TestData.Levels);
                    Assert.IsEmpty(loaded.Repairs, $"Paso {step}: {string.Join("; ", loaded.Repairs)}");
                    Assert.AreEqual(GridSnapshot.Of(grid, wallet), GridSnapshot.Of(loaded.Grid, loaded.Wallet), $"Paso {step}: guardar y cargar cambió el parque");
                    saves++;
                }
            }

            // Que la prueba de verdad haya ejercitado las tres acciones.
            Assert.Greater(placed, 300);
            Assert.Greater(removed, 100);
            Assert.Greater(undone, 100);
            Assert.Greater(moved, 50);
            Assert.AreEqual(20, saves);
            Assert.Greater(movedEnclosuresWithContents, 0, "Ningún recinto con cosas adentro se movió");
            Assert.Greater(bridgesPlaced, 0, "Ningún puente se colocó");
        }

        [Test]
        public void ThousandsOfActionsAroundEnclosuresAndTheClinic_KeepTheDecisions()
        {
            // decisiones.md, 1, 4 y 10, con su propio sorteo (la prueba de siempre casi no llega a estos casos): colocar al azar
            // dentro de los recintos, intentar quitar la clínica, mover, quitar y deshacer. La clínica sigue ahí, nada prohibido
            // queda adentro (AssertConsistent) y los servicios conectados no pierden su camino.
            var catalog = CatalogCsv.Parse(TestData.Read("catalogo.csv"));
            var byId = catalog.ToDictionary(i => i.Id);
            var random = new System.Random(21122026);
            var grid = new ParkGrid(20, 16);
            var wallet = new Wallet(1000000);
            var editor = new ParkEditor(grid, wallet, TestData.Gifts);
            for (var x = 0; x < grid.Width; x++) grid.Place(byId["CaminoDeTierra"], x, 0, 0);
            grid.Place(byId[ParkServices.FoodStallItem], 0, 1, 0);
            grid.Place(byId[ParkServices.BenchItem], 12, 1, 0);
            grid.Place(byId["RecintoGrande"], 2, 2, 0);
            grid.Place(byId["RecintoGrande"], 11, 2, 0);
            grid.Place(byId["RecintoPequeno"], 2, 10, 0);
            var clinicId = grid.Place(byId[ParkServices.ClinicItem], 16, 10, 0).Id;
            editor.EnclosureHasAnimals = _ => true; // los recintos no se quitan: siempre hay dónde probar
            var history = new Stack<string>();
            int refusedInside = 0, placedInside = 0, clinicKept = 0, undone = 0;

            for (var step = 0; step < 2000; step++)
            {
                var roll = random.NextDouble();
                var before = GridSnapshot.Of(grid, wallet);
                var accessBefore = ParkPaths.AccessibleTargets(grid);
                var all = grid.Placements.ToList();
                EditError result;
                if (roll < 0.5)
                {
                    var enclosures = all.Where(p => p.Item.Kind == ItemKind.Enclosure).ToList();
                    var e = enclosures[random.Next(enclosures.Count)];
                    var item = catalog[random.Next(catalog.Count)];
                    var (x, y) = (e.X + random.Next(e.Item.Width), e.Y + random.Next(e.Item.Height));
                    var expected = grid.Validate(item, x, y, wallet.Coins, replacingPaths: true);
                    result = editor.Place(item, x, y);
                    Assert.AreEqual(expected, result, $"Paso {step}: Place no respetó a Validate");
                    if (result == EditError.None) { history.Push(before); placedInside++; }
                    else Assert.AreEqual(before, GridSnapshot.Of(grid, wallet), $"Paso {step}: un Place fallido cambió algo");
                }
                else if (roll < 0.6)
                {
                    var clinic = grid.GetPlacement(clinicId);
                    result = editor.RemoveAt(clinic.X + random.Next(clinic.Item.Width), clinic.Y + random.Next(clinic.Item.Height));
                    Assert.AreEqual(EditError.ClinicCannotBeRemoved, result, $"Paso {step}");
                    Assert.AreEqual(before, GridSnapshot.Of(grid, wallet), $"Paso {step}: quitar la clínica cambió algo");
                    clinicKept++;
                }
                else if (roll < 0.75)
                {
                    var target = all[random.Next(all.Count)];
                    var (x, y) = (random.Next(grid.Width), random.Next(grid.Height));
                    var expected = editor.PreviewMove(target.Id, x, y);
                    result = editor.Move(target.Id, x, y);
                    Assert.AreEqual(expected, result, $"Paso {step}: Move no respetó a PreviewMove");
                    if (result == EditError.None && (x != target.X || y != target.Y)) history.Push(before);
                    else Assert.AreEqual(before, GridSnapshot.Of(grid, wallet), $"Paso {step}: un Move fallido cambió algo");
                }
                else if (roll < 0.85)
                {
                    result = editor.RemoveAt(random.Next(grid.Width), random.Next(grid.Height));
                    if (result == EditError.None) history.Push(before);
                    else Assert.AreEqual(before, GridSnapshot.Of(grid, wallet), $"Paso {step}: un Remove fallido cambió algo");
                }
                else
                {
                    result = EditError.None;
                    accessBefore = null; // deshacer vuelve a un parque que ya existió: no revisa el acceso
                    Assert.AreEqual(history.Count > 0, editor.Undo(), $"Paso {step}: Undo");
                    if (history.Count > 0)
                    {
                        Assert.AreEqual(history.Pop(), GridSnapshot.Of(grid, wallet), $"Paso {step}: deshacer no dejó todo igual");
                        undone++;
                    }
                }

                if (result == EditError.OutsideEnclosuresOnly) refusedInside++;
                GridSnapshot.AssertConsistent(grid, wallet, 1000000, $"Paso {step}");
                AssertKeepsAccess(grid, accessBefore, $"Paso {step}");
                Assert.AreEqual(1, grid.CountOf(ParkServices.ClinicItem), $"Paso {step}: la clínica desapareció");
            }

            Assert.Greater(refusedInside, 20, "Casi nada se rechazó por ir dentro de un recinto");
            Assert.Greater(placedInside, 50);
            Assert.Greater(clinicKept, 20);
            Assert.Greater(undone, 50);
        }

        [Test]
        public void ThousandsOfPathActionsNeverBlockThePark()
        {
            // Lo mismo, pero con una red de caminos desde la entrada y destinos pegados a ella: aquí sí hay mucho que bloquear.
            var catalog = CatalogCsv.Parse(TestData.Read("catalogo.csv")).ToDictionary(i => i.Id);
            var destinations = new[] { catalog["RecintoPequeno"], catalog[ParkServices.ShopItem], catalog[ParkServices.FoodStallItem], catalog["Arbol"] };
            var random = new System.Random(20122026);
            var grid = new ParkGrid(16, 12);
            var wallet = new Wallet(1000000);
            var editor = new ParkEditor(grid, wallet, TestData.Gifts);
            var history = new Stack<string>();
            int blocked = 0, removedPaths = 0, undone = 0;

            for (var step = 0; step < 2000; step++)
            {
                var roll = random.NextDouble();
                var before = GridSnapshot.Of(grid, wallet);
                var accessBefore = ParkPaths.AccessibleTargets(grid);
                EditError result;
                if (roll < 0.3 && TryFindPathEdge(grid, random, out var edge))
                    result = editor.Place(catalog["CaminoDeTierra"], edge.x, edge.y);
                else if (roll < 0.6)
                {
                    // Un destino que toca la red por alguno de sus lados: hasta 10 intentos de un lugar libre.
                    var item = destinations[random.Next(destinations.Length)];
                    result = EditError.Occupied;
                    for (var tries = 0; tries < 10 && result != EditError.None && TryFindPathEdge(grid, random, out var spot); tries++)
                        result = editor.Place(item, spot.x - random.Next(item.Width), spot.y - random.Next(item.Height));
                }
                else if (roll < 0.85)
                {
                    var target = RandomPlacement(grid, random);
                    result = target == null ? EditError.NothingToRemove : editor.Remove(target.Id);
                    if (result == EditError.None && target.Item.Kind == ItemKind.Path) removedPaths++;
                }
                else if (roll < 0.93)
                {
                    var target = RandomPlacement(grid, random);
                    var (x, y) = target == null ? (0, 0) : (target.X + random.Next(-3, 4), target.Y + random.Next(-3, 4));
                    if (target != null && x == target.X && y == target.Y) x++;
                    var expected = target == null ? EditError.NothingToRemove : editor.PreviewMove(target.Id, x, y);
                    result = target == null ? expected : editor.Move(target.Id, x, y);
                    Assert.AreEqual(expected, result, $"Paso {step}: Move no respetó a PreviewMove");
                }
                else
                {
                    result = EditError.None;
                    accessBefore = null; // deshacer vuelve a un parque que ya existió: no revisa el acceso
                    Assert.AreEqual(history.Count > 0, editor.Undo(), $"Paso {step}: Undo");
                    if (history.Count > 0)
                    {
                        Assert.AreEqual(history.Pop(), GridSnapshot.Of(grid, wallet), $"Paso {step}: deshacer no dejó todo igual");
                        undone++;
                    }
                }

                if (accessBefore != null)
                {
                    if (result == EditError.None) history.Push(before);
                    else Assert.AreEqual(before, GridSnapshot.Of(grid, wallet), $"Paso {step}: una acción fallida cambió algo");
                }

                if (result == EditError.BlocksPath) blocked++;
                GridSnapshot.AssertConsistent(grid, wallet, 1000000, $"Paso {step}");
                AssertKeepsAccess(grid, accessBefore, $"Paso {step}");
            }

            Assert.Greater(blocked, 30, "Pocas acciones se rechazaron por bloquear el camino");
            Assert.Greater(removedPaths, 50);
            Assert.Greater(undone, 50);
        }

        [Test]
        public void HundredsOfParksAroundTheEntrance_KeepTheDecoratedEntranceRules()
        {
            // decisiones.md, 16, con su propio sorteo: un parque al azar alrededor de la entrada, la entrada decorada (casi siempre
            // en la esquina) y deshacer todo. Solo queda en (0, 0), reemplaza solo los caminos que tapa enteros, nadie pierde el
            // camino y deshacer devuelve cada paso exactamente.
            var catalog = CatalogCsv.Parse(TestData.Read("catalogo.csv")).ToDictionary(i => i.Id);
            var path = catalog["CaminoDeTierra"];
            var entrance = catalog[EntranceRules.DecoratedEntranceItem];
            var others = new[] { catalog["CaminoDePiedra"], catalog["ArcoDeFlores"], catalog[ParkServices.BenchItem], catalog["Arbol"], catalog["RecintoPequeno"] };
            var random = new System.Random(16122026);
            var grid = new ParkGrid(12, 10);
            var wallet = new Wallet(1000000);
            var editor = new ParkEditor(grid, wallet, TestData.Gifts);
            var empty = GridSnapshot.Of(grid, wallet);
            int overPaths = 0, refusedAway = 0, refusedOverOthers = 0;

            for (var park = 0; park < 300; park++)
            {
                var history = new Stack<string>();
                history.Push(empty);
                Assert.AreEqual(EditError.None, editor.Place(path, 0, 0), $"Parque {park}");
                for (var i = 0; i < 12; i++)
                {
                    var before = GridSnapshot.Of(grid, wallet);
                    var item = random.NextDouble() < 0.6 ? path : others[random.Next(others.Length)];
                    if (TryFindPathEdge(grid, random, out var spot)
                        && editor.Place(item, spot.x - random.Next(item.Width), spot.y - random.Next(item.Height)) == EditError.None)
                        history.Push(before);
                }

                var corner = random.NextDouble() < 0.75;
                var (x, y) = corner ? (0, 0) : (1 + random.Next(grid.Width - 3), random.Next(grid.Height - 1));
                var beforeEntrance = GridSnapshot.Of(grid, wallet);
                var accessBefore = ParkPaths.AccessibleTargets(grid);
                var replaced = EntranceRules.ReplacedBy(grid, entrance, x, y);
                var expected = grid.Validate(entrance, x, y, wallet.Coins, replacingPaths: true);
                var result = editor.Place(entrance, x, y);
                Assert.AreEqual(expected, result, $"Parque {park}: Place no respetó a Validate");
                if (result == EditError.None)
                {
                    history.Push(beforeEntrance);
                    Assert.IsTrue(replaced.All(p => grid.GetPlacement(p.Id) == null), $"Parque {park}: quedó un camino tapado");
                    AssertKeepsAccess(grid, accessBefore, $"Parque {park}");
                    if (replaced.Count > 0) overPaths++;
                }
                else
                {
                    Assert.AreEqual(beforeEntrance, GridSnapshot.Of(grid, wallet), $"Parque {park}: un Place fallido cambió algo");
                    if (result == EditError.EntranceOnly) refusedAway++;
                    else if (corner) refusedOverOthers++;
                }

                GridSnapshot.AssertConsistent(grid, wallet, 1000000, $"Parque {park}");
                while (history.Count > 0)
                {
                    Assert.IsTrue(editor.Undo(), $"Parque {park}: Undo");
                    Assert.AreEqual(history.Pop(), GridSnapshot.Of(grid, wallet), $"Parque {park}: deshacer no dejó todo igual");
                }

                Assert.IsFalse(editor.CanUndo, $"Parque {park}: quedó algo por deshacer");
            }

            var counts = $"sobre caminos {overPaths}, lejos {refusedAway}, sobre otras cosas {refusedOverOthers}";
            Assert.Greater(overPaths, 50, counts);
            Assert.Greater(refusedAway, 30, counts);
            Assert.Greater(refusedOverOthers, 10, counts);
        }

        private static PlacedItem RandomPlacement(ParkGrid grid, System.Random random)
        {
            var all = grid.Placements.ToList();
            return all.Count == 0 ? null : all[random.Next(all.Count)];
        }

        // Nunca se bloquea el parque: lo que tenía camino desde la entrada (y sigue ahí) lo sigue teniendo.
        private static void AssertKeepsAccess(ParkGrid grid, HashSet<int> before, string where)
        {
            if (before == null) return;
            var now = ParkPaths.AccessibleTargets(grid);
            foreach (var id in before)
                if (grid.GetPlacement(id) != null) Assert.IsTrue(now.Contains(id), $"{where}: el destino {id} quedó sin camino");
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
                    parts.Add($"{(int)c.Content}.{c.PlacementId}.{c.EnclosureId}.{c.BridgeId}");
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
            var bridgeOwner = new int[grid.Width, grid.Height];
            foreach (var p in grid.Placements)
            {
                Assert.IsTrue(grid.IsInside(p.X, p.Y) && grid.IsInside(p.X + p.Item.Width - 1, p.Y + p.Item.Height - 1), $"{where}: {p.Item.Id} fuera de la grilla");
                var owner = p.Item.Kind == ItemKind.Enclosure ? enclosureOwner : p.Item.Kind == ItemKind.Bridge ? bridgeOwner : objectOwner;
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
                    Assert.AreEqual(bridgeOwner[x, y], cell.BridgeId, $"{where}: puente en ({x},{y})");
                    Assert.AreEqual(cell.PlacementId == 0, cell.Content == CellContent.Ground, $"{where}: contenido en ({x},{y})");
                    // Un puente solo pisa agua o suelo libre.
                    if (cell.BridgeId != 0) Assert.IsTrue(cell.Content == CellContent.Water || cell.Content == CellContent.Ground, $"{where}: puente sobre algo en ({x},{y})");
                }

            // El conteo por id calza con lo colocado (lo usa "una por parque").
            foreach (var group in grid.Placements.GroupBy(p => p.Item.Id))
                Assert.AreEqual(group.Count(), grid.CountOf(group.Key), $"{where}: conteo de {group.Key}");

            // Todo puente tiene agua debajo.
            foreach (var b in grid.Placements.Where(p => p.Item.Kind == ItemKind.Bridge))
            {
                var hasWater = false;
                for (var x = b.X; x < b.X + b.Item.Width; x++)
                    for (var y = b.Y; y < b.Y + b.Item.Height; y++)
                        hasWater |= grid.GetCell(x, y).Content == CellContent.Water;
                Assert.IsTrue(hasWater, $"{where}: puente #{b.Id} sin agua");
            }

            // Ningún objeto cruza una cerca.
            foreach (var p in grid.Placements.Where(p => p.Item.Kind != ItemKind.Enclosure))
                for (var x = p.X; x < p.X + p.Item.Width; x++)
                    for (var y = p.Y; y < p.Y + p.Item.Height; y++)
                        Assert.AreEqual(enclosureOwner[p.X, p.Y], enclosureOwner[x, y], $"{where}: {p.Item.Id} cruza una cerca");

            // Dentro de un recinto solo va lo permitido (decisiones.md, 4).
            foreach (var p in grid.Placements.Where(p => p.Item.Kind != ItemKind.Enclosure && enclosureOwner[p.X, p.Y] != 0))
                Assert.IsTrue(p.Item.GoesInsideEnclosures, $"{where}: {p.Item.Id} quedó dentro de un recinto");

            // La entrada decorada, solo en la entrada del parque (decisiones.md, 16).
            foreach (var p in grid.Placements.Where(p => p.Item.Id == EntranceRules.DecoratedEntranceItem))
                Assert.IsTrue(p.X == grid.Entrance.x && p.Y == grid.Entrance.y, $"{where}: la entrada decorada quedó en ({p.X},{p.Y})");
        }
    }
}
