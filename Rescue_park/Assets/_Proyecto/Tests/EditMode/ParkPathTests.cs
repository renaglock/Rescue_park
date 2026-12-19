using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Rutas de los visitantes y la regla "nunca se bloquea el parque".
    public class ParkPathTests
    {
        private static readonly ItemDefinition Shop = new ItemDefinition(ParkServices.ShopItem, 600, 5f, 4, 4, ItemKind.Object);
        private static readonly ItemDefinition Bridge = new ItemDefinition("PuenteDeMadera", 80, 3f, 1, 2, ItemKind.Bridge, true);
        private static readonly ItemDefinition Stall = new ItemDefinition(ParkServices.FoodStallItem, 200, 3f, 1, 1, ItemKind.Object);
        // Un objeto que se camina sin ser camino (como una alfombra de flores): cuenta como camino.
        private static readonly ItemDefinition WalkableDecoration = new ItemDefinition("Alfombra", 10, 1f, 1, 1, ItemKind.Object, true);

        private ParkGrid _grid;
        private Wallet _wallet;
        private ParkEditor _editor;

        [SetUp]
        public void SetUp()
        {
            _grid = new ParkGrid(20, 12);
            _wallet = new Wallet(100000);
            _editor = new ParkEditor(_grid, _wallet);
        }

        // Camino recto desde la entrada (0, 0) hacia la derecha, de x = 0 a x = last.
        private void PathRow(int last, int y = 0)
        {
            for (var x = 0; x <= last; x++) Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.Path, x, y));
        }

        private int ShopAt(int x, int y)
        {
            Assert.AreEqual(EditError.None, _editor.Place(Shop, x, y));
            return _grid.GetPlacementAt(x, y).Id;
        }

        [Test]
        public void FindPath_AlongThePaths_ShortestRoute()
        {
            PathRow(5);
            var path = ParkPaths.FindPath(_grid, _grid.Entrance, (x, y) => x == 5 && y == 0);
            CollectionAssert.AreEqual(Enumerable.Range(0, 6).Select(x => new Vector2Int(x, 0)), path);
        }

        [Test]
        public void FindPath_NoPathCells_Null()
        {
            PathRow(2);
            Assert.IsNull(ParkPaths.FindPath(_grid, _grid.Entrance, (x, y) => x == 6 && y == 0));
        }

        [Test]
        public void FindPath_PathInsideAnEnclosure_VisitorsDoNotEnter()
        {
            Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.SmallEnclosure, 1, 0));
            for (var x = 1; x <= 3; x++) Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.Path, x, 1));
            Assert.IsNull(ParkPaths.FindPath(_grid, _grid.Entrance, (x, y) => x == 3 && y == 1));
        }

        [Test]
        public void PathTo_Shop_EndsNextToIt()
        {
            PathRow(6);
            var shop = _grid.GetPlacement(ShopAt(3, 1));
            var path = ParkPaths.PathTo(_grid, _grid.Entrance, shop);
            Assert.AreEqual(new Vector2Int(3, 0), path.Last(), "La primera casilla del camino que toca la tienda");
        }

        [Test]
        public void AccessibleTargets_EnclosureTouchingThePath_HasAccess()
        {
            PathRow(4);
            Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.SmallEnclosure, 2, 1));
            Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.SmallEnclosure, 10, 5));
            var access = ParkPaths.AccessibleTargets(_grid);
            Assert.IsTrue(access.Contains(_grid.GetPlacementAt(2, 1).Id));
            Assert.IsFalse(access.Contains(_grid.GetPlacementAt(10, 5).Id));
        }

        [Test]
        public void Remove_PathThatCutsTheShopOff_BlocksPath()
        {
            PathRow(6);
            ShopAt(5, 1);
            var coins = _wallet.Coins;
            Assert.AreEqual(EditError.BlocksPath, _grid.CanRemove(_grid.GetPlacementAt(2, 0).Id));
            Assert.AreEqual(EditError.BlocksPath, _editor.RemoveAt(2, 0));
            Assert.IsNotNull(_grid.GetPlacementAt(2, 0), "Nada cambió");
            Assert.AreEqual(coins, _wallet.Coins);
        }

        [Test]
        public void Remove_PathBeyondTheShop_Allowed()
        {
            PathRow(10);
            ShopAt(2, 1);
            Assert.AreEqual(EditError.None, _editor.RemoveAt(10, 0));
        }

        [Test]
        public void Remove_PathOfAnUnreachedEnclosure_Allowed()
        {
            // El recinto nunca tuvo acceso (está lejos de la entrada): quitar su camino no le quita nada.
            Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.SmallEnclosure, 10, 5));
            Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.Path, 10, 4));
            Assert.AreEqual(EditError.None, _editor.RemoveAt(10, 4));
        }

        [Test]
        public void Remove_BridgeThatCutsTheShopOff_BlocksPath()
        {
            PathRow(1);
            Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.Pond, 2, 0));
            Assert.AreEqual(EditError.None, _editor.Place(Bridge, 2, 0));
            Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.Path, 3, 0));
            ShopAt(4, 0);
            Assert.AreEqual(EditError.BlocksPath, _editor.RemoveAt(2, 0));
        }

        [Test]
        public void AccessibleTargets_OnlyDiagonalToThePath_NoAccess()
        {
            PathRow(2);
            Assert.AreEqual(EditError.None, _editor.Place(Stall, 3, 1));
            Assert.IsEmpty(ParkPaths.AccessibleTargets(_grid));
        }

        [Test]
        public void AccessibleTargets_BigEnclosureTouchedOnItsFarSide_HasAccess()
        {
            // El recinto mediano ocupa (2..6, 1..5); el camino baja por x = 0 y lo toca por arriba, en y = 6.
            var medium = new ItemDefinition("RecintoMediano", 300, 0f, 5, 5, ItemKind.Enclosure);
            Assert.AreEqual(EditError.None, _editor.Place(medium, 2, 1));
            for (var y = 0; y <= 6; y++) Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.Path, 0, y));
            Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.Path, 1, 6));
            Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.Path, 2, 6));
            Assert.IsTrue(ParkPaths.AccessibleTargets(_grid).Contains(_grid.GetPlacementAt(2, 1).Id));
        }

        [Test]
        public void AccessibleTargets_EntranceWithoutPath_NobodyEnters()
        {
            // La entrada tiene que ser camino: un destino junto a ella, sin camino, no tiene acceso.
            Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.Tree, 0, 0));
            Assert.AreEqual(EditError.None, _editor.Place(Stall, 1, 0));
            Assert.IsEmpty(ParkPaths.AccessibleTargets(_grid));
        }

        [Test]
        public void Remove_WalkableDecorationThatCutsTheStallOff_BlocksPath()
        {
            PathRow(1);
            Assert.AreEqual(EditError.None, _editor.Place(WalkableDecoration, 2, 0));
            Assert.AreEqual(EditError.None, _editor.Place(Stall, 3, 0));
            Assert.AreEqual(EditError.BlocksPath, _editor.RemoveAt(2, 0));
        }

        [Test]
        public void PreviewRemove_DoesNotTouchTheGrid_AndMatchesRemove()
        {
            PathRow(6);
            ShopAt(5, 1);
            var id = _grid.GetPlacementAt(2, 0).Id;
            var before = GridSnapshot.Of(_grid, _wallet);
            Assert.AreEqual(EditError.BlocksPath, _editor.PreviewRemove(id));
            Assert.AreEqual(before, GridSnapshot.Of(_grid, _wallet));
            Assert.AreEqual(_editor.PreviewRemove(id), _editor.Remove(id));
        }

        [Test]
        public void Move_PathThatCutsTheStallOff_BlocksPath()
        {
            PathRow(3);
            Assert.AreEqual(EditError.None, _editor.Place(Stall, 4, 0));
            Assert.AreEqual(EditError.BlocksPath, _editor.Move(_grid.GetPlacementAt(2, 0).Id, 2, 5));
            Assert.AreEqual(EditError.None, _editor.Move(_grid.GetPlacementAt(3, 0).Id, 3, 0), "Al mismo lugar no corta nada");
        }

        [Test]
        public void Move_ShopAwayFromThePath_BlocksPath()
        {
            PathRow(6);
            var shop = ShopAt(3, 1);
            Assert.AreEqual(EditError.BlocksPath, _editor.PreviewMove(shop, 12, 6));
            Assert.AreEqual(EditError.BlocksPath, _editor.Move(shop, 12, 6));
            Assert.AreEqual(3, _grid.GetPlacement(shop).X, "Nada cambió");
            Assert.AreEqual(EditError.None, _editor.Move(shop, 1, 1), "Junto al mismo camino sigue con acceso");
        }

        [Test]
        public void Undo_PathThatGaveAccess_AlwaysAllowed()
        {
            Assert.AreEqual(EditError.None, _editor.Place(ParkGridTests.SmallEnclosure, 2, 1));
            PathRow(3);
            Assert.IsTrue(ParkPaths.AccessibleTargets(_grid).Contains(_grid.GetPlacementAt(2, 1).Id));
            for (var i = 0; i < 4; i++) Assert.IsTrue(_editor.Undo(), "Deshacer vuelve a un parque que ya existió");
            Assert.IsEmpty(ParkPaths.AccessibleTargets(_grid));
        }

        [Test]
        public void FindPath_FiftyVisitorsInAFullPark_Fast()
        {
            // RNF-02: 50 visitantes a la vez. Parque de la Reserva (50×34) con una calle cada 3 filas y una vertical.
            var grid = new ParkGrid(50, 34);
            for (var y = 0; y < 34; y += 3)
                for (var x = 0; x < 50; x++) grid.Place(ParkGridTests.Path, x, y, 0);
            for (var y = 0; y < 34; y++)
                if (grid.GetCell(0, y).Content != CellContent.Path) grid.Place(ParkGridTests.Path, 0, y, 0);
            var random = new System.Random(5);
            ParkPaths.FindPath(grid, grid.Entrance, (x, y) => x == 49 && y == 33); // calienta el JIT
            var watch = Stopwatch.StartNew();
            for (var visitor = 0; visitor < 50; visitor++)
            {
                var goal = new Vector2Int(random.Next(50), random.Next(12) * 3 % 34);
                Assert.IsNotNull(ParkPaths.FindPath(grid, grid.Entrance, (x, y) => x == goal.x && y == goal.y));
            }

            watch.Stop();
            // Una ruta por visitante al entrar: 50 rutas deben caber holgadas en un cuadro de 30 fps (33 ms). Hoy tardan unos 3 ms.
            Assert.Less(watch.ElapsedMilliseconds, 33, $"50 rutas tardaron {watch.ElapsedMilliseconds} ms");

            // La vista previa de quitar un camino en el mismo parque, con puestos de comida junto a las calles, también cabe.
            var stalls = 0;
            for (var x = 1; x < 50; x += 3)
                for (var y = 1; y < 34; y += 3)
                    if (grid.Validate(Stall, x, y, int.MaxValue) == EditError.None) { grid.Place(Stall, x, y, 0); stalls++; }
            var editor = new ParkEditor(grid, new Wallet(0));
            watch.Restart();
            Assert.AreEqual(EditError.BlocksPath, editor.PreviewRemove(grid.GetPlacementAt(0, 0).Id), "Sin la entrada nadie llega");
            watch.Stop();
            Assert.Greater(stalls, 100);
            Assert.Less(watch.ElapsedMilliseconds, 33, $"La vista previa de quitar tardó {watch.ElapsedMilliseconds} ms");
        }
    }
}
