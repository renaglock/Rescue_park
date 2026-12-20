using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.Sanctuary;

namespace RescueRanch.Tests
{
    /// Las reglas del editor de docs/decisiones.md: la clínica, lo que va dentro de un recinto y los servicios que necesitan
    /// camino (19 de diciembre), y el aviso del basurero y la entrada decorada (20 de diciembre).
    public class EditorDecisionTests
    {
        private Dictionary<string, ItemDefinition> _catalog;
        private ParkGrid _grid;
        private Wallet _wallet;
        private ParkEditor _editor;
        private EconomySettings _settings;

        [SetUp]
        public void SetUp()
        {
            _catalog = CatalogCsv.Parse(TestData.Read("catalogo.csv")).ToDictionary(i => i.Id);
            _grid = new ParkGrid(20, 16);
            _wallet = new Wallet(100000);
            _editor = new ParkEditor(_grid, _wallet, TestData.Gifts);
            _settings = new EconomySettings();
        }

        private ItemDefinition Item(string id) => _catalog[id];

        // Camino de tierra desde la entrada (0, 0) hasta (toX, 0).
        private void PathAlongTheBottom(int toX)
        {
            for (var x = 0; x <= toX; x++) Assert.AreEqual(EditError.None, _editor.Place(Item("CaminoDeTierra"), x, 0));
        }

        [Test]
        public void RemoveAt_TheClinic_IsRefused()
        {
            // decisiones.md, 1: la clínica no se quita, solo se mueve.
            _editor.Place(Item(ParkServices.ClinicItem), 5, 5);
            Assert.AreEqual(EditError.ClinicCannotBeRemoved, _editor.PreviewRemove(_grid.GetPlacementAt(5, 5).Id));
            Assert.AreEqual(EditError.ClinicCannotBeRemoved, _editor.RemoveAt(6, 6));
            Assert.AreEqual(1, _grid.CountOf(ParkServices.ClinicItem));
        }

        [Test]
        public void Move_TheClinic_IsAllowed()
        {
            _editor.Place(Item(ParkServices.ClinicItem), 5, 5);
            Assert.AreEqual(EditError.None, _editor.Move(_grid.GetPlacementAt(5, 5).Id, 10, 10));
        }

        [Test]
        public void Undo_PlacingTheClinic_TakesItAway()
        {
            // Deshacer vuelve a un parque que ya existió, aunque fuera sin clínica.
            _editor.Place(Item(ParkServices.ClinicItem), 5, 5);
            Assert.IsTrue(_editor.Undo());
            Assert.AreEqual(0, _grid.CountOf(ParkServices.ClinicItem));
        }

        [TestCase("Comedero")]
        [TestCase("Tunel")]
        [TestCase("Arbol")]
        [TestCase("Farol")]
        [TestCase("Estanque")]
        [TestCase("Arroyo")]
        public void Validate_InsideAnEnclosure_CareToysNatureDecorationAndWaterFit(string id)
        {
            // decisiones.md, 4: dentro de un recinto van "Recintos y cuidado", "Juguetes", "Naturaleza", "Decoración" y el agua.
            _editor.Place(Item("RecintoGrande"), 2, 2);
            Assert.AreEqual(EditError.None, _grid.Validate(Item(id), 4, 4, _wallet.Coins));
        }

        [TestCase("CaminoDeTierra")]
        [TestCase("ArcoDeFlores")]
        [TestCase("Banca")]
        [TestCase("PuestoDeComida")]
        [TestCase(ParkServices.ClinicItem)]
        public void Validate_InsideAnEnclosure_PathsServicesAndBusinessesAreRefused(string id)
        {
            // Los caminos, el puente, el arco de flores, los servicios y los negocios van solo afuera.
            _editor.Place(Item("RecintoGrande"), 2, 2);
            Assert.AreEqual(EditError.OutsideEnclosuresOnly, _grid.Validate(Item(id), 4, 4, _wallet.Coins));
        }

        [Test]
        public void Validate_BridgeOverAPondInsideAnEnclosure_IsRefused()
        {
            _editor.Place(Item("RecintoGrande"), 2, 2);
            _editor.Place(Item("Estanque"), 4, 4);
            _editor.Place(Item("Estanque"), 4, 5);
            Assert.AreEqual(EditError.OutsideEnclosuresOnly, _grid.Validate(Item("PuenteDeMadera"), 4, 4, _wallet.Coins));
        }

        [Test]
        public void Count_ServiceWithoutPath_ServesNobody()
        {
            // decisiones.md, 10: los servicios y negocios necesitan un camino que llegue a uno de sus lados.
            _editor.Place(Item("Banca"), 3, 1);
            Assert.AreEqual(0, ParkServices.Count(_grid, _settings).Seats);
        }

        [Test]
        public void Count_ServiceTouchingAPathFromTheEntrance_Serves()
        {
            PathAlongTheBottom(3);
            _editor.Place(Item("Banca"), 3, 1);
            Assert.AreEqual(_settings.benchSeats, ParkServices.Count(_grid, _settings).Seats);
        }

        [Test]
        public void Count_ServiceTouchingAPathThatDoesNotReachTheEntrance_ServesNobody()
        {
            for (var x = 5; x <= 8; x++) _editor.Place(Item("CaminoDeTierra"), x, 5);
            _editor.Place(Item("Banca"), 5, 6);
            Assert.AreEqual(0, ParkServices.Count(_grid, _settings).Seats);
        }

        [TestCase(2, 4, 1)]
        [TestCase(2, 5, 0)]
        [TestCase(5, 3, 0)]
        public void Count_Bin_ServesUpToFourCellsFromAPathWithoutDiagonals(int x, int y, int bins)
        {
            // El basurero funciona por distancia: un camino a 4 casillas o menos (catálogo y decisiones.md, 10). (5, 3) está a 3
            // en diagonal del camino, pero a 6 casillas sin diagonales.
            PathAlongTheBottom(2);
            _editor.Place(Item(ParkServices.BinItem), x, y);
            Assert.AreEqual(bins, ParkServices.Count(_grid, _settings).Bins);
        }

        [TestCase("Banca", 3, 5)]
        [TestCase("TiendaDeSouvenirs", 10, 10)]
        public void PreviewLacksPath_ServiceAwayFromThePaths_IsTrue(string id, int x, int y)
        {
            PathAlongTheBottom(5);
            Assert.IsTrue(_editor.PreviewLacksPath(Item(id), x, y, _settings));
        }

        [Test]
        public void PreviewLacksPath_ServiceTouchingAPath_IsFalse()
        {
            PathAlongTheBottom(5);
            Assert.IsFalse(_editor.PreviewLacksPath(Item("Banca"), 3, 1, _settings));
        }

        [TestCase(ParkServices.ClinicItem)]
        [TestCase("Arbol")]
        public void PreviewLacksPath_NotAServiceBusinessOrBin_IsFalse(string id)
        {
            // El aviso es para servicios, negocios y el basurero; la clínica no necesita camino (decisiones.md, 10).
            Assert.IsFalse(_editor.PreviewLacksPath(Item(id), 10, 10, _settings));
        }

        [TestCase(4, false)]
        [TestCase(5, true)]
        public void PreviewLacksPath_Bin_WarnsWithoutAPathWithinFourCells(int y, bool warns)
        {
            // decisiones.md, 15: el basurero avisa si no hay camino a 4 casillas o menos, porque ahí nadie lo usaría.
            PathAlongTheBottom(2);
            Assert.AreEqual(warns, _editor.PreviewLacksPath(Item(ParkServices.BinItem), 2, y, _settings));
        }

        [Test]
        public void Place_BinFarFromThePaths_StillSucceeds()
        {
            PathAlongTheBottom(2);
            Assert.AreEqual(EditError.None, _editor.Place(Item(ParkServices.BinItem), 2, 10));
        }

        [Test]
        public void RemoveAt_ThePathOfAConnectedService_IsRefused()
        {
            // Una vez conectados, entran en la regla "nunca se bloquea el parque".
            PathAlongTheBottom(3);
            _editor.Place(Item("Banca"), 3, 1);
            Assert.AreEqual(EditError.BlocksPath, _editor.RemoveAt(3, 0));
        }

        [Test]
        public void Move_AConnectedServiceAwayFromThePaths_IsRefused()
        {
            PathAlongTheBottom(3);
            _editor.Place(Item("Banca"), 3, 1);
            Assert.AreEqual(EditError.BlocksPath, _editor.Move(_grid.GetPlacementAt(3, 1).Id, 10, 10));
        }

        [TestCase(1, 0)]
        [TestCase(0, 1)]
        [TestCase(8, 6)]
        public void Place_DecoratedEntranceAwayFromTheCorner_ReturnsEntranceOnly(int x, int y)
        {
            // decisiones.md, 16: la entrada decorada solo va donde está la entrada del parque, la esquina (0, 0).
            Assert.AreEqual(EditError.EntranceOnly, _editor.Place(Item(EntranceRules.DecoratedEntranceItem), x, y));
        }

        [Test]
        public void Place_DecoratedEntranceAtTheCorner_VisitorsWalkThroughIt()
        {
            // Cuenta como camino: los visitantes entran por ella y llegan a lo que la toca.
            var entrance = Item(EntranceRules.DecoratedEntranceItem);
            Assert.IsTrue(entrance.CountsAsPath);
            Assert.AreEqual(EditError.None, _editor.Place(entrance, 0, 0));
            _editor.Place(Item("Banca"), 3, 1);
            Assert.AreEqual(_settings.benchSeats, ParkServices.Count(_grid, _settings).Seats);
        }

        [Test]
        public void Place_DecoratedEntranceOverThePaths_ReplacesThemAndRefundsThem()
        {
            // Reemplaza a la entrada simple: los caminos que tapa se quitan con su devolución; los de afuera siguen.
            var path = Item("CaminoDeTierra");
            var entrance = Item(EntranceRules.DecoratedEntranceItem);
            PathAlongTheBottom(4);
            _editor.Place(path, 0, 1);
            var coins = _wallet.Coins;
            Assert.AreEqual(EditError.None, _editor.Place(entrance, 0, 0));
            Assert.AreEqual(2, _grid.CountOf(path.Id), "Quedan los caminos de (3, 0) y (4, 0)");
            Assert.AreEqual(coins + 4 * path.Cost - entrance.Cost, _wallet.Coins);
        }

        [Test]
        public void Undo_DecoratedEntranceOverThePaths_RestoresThePathsAndCoins()
        {
            PathAlongTheBottom(4);
            var before = GridSnapshot.Of(_grid, _wallet);
            _editor.Place(Item(EntranceRules.DecoratedEntranceItem), 0, 0);
            Assert.IsTrue(_editor.Undo());
            Assert.AreEqual(before, GridSnapshot.Of(_grid, _wallet));
        }

        [Test]
        public void Place_DecoratedEntranceOverABench_ReturnsOccupied()
        {
            // Solo reemplaza lo que se camina: lo demás hay que sacarlo antes.
            PathAlongTheBottom(4);
            _editor.Place(Item("Banca"), 1, 1);
            Assert.AreEqual(EditError.Occupied, _editor.Place(Item(EntranceRules.DecoratedEntranceItem), 0, 0));
        }

        [Test]
        public void Place_DecoratedEntranceOverAnArchHalfOutside_ReturnsOccupied()
        {
            // Lo que se camina pero queda a medias afuera tampoco se reemplaza.
            PathAlongTheBottom(4);
            _editor.Place(Item("ArcoDeFlores"), 2, 1);
            Assert.AreEqual(EditError.Occupied, _editor.Place(Item(EntranceRules.DecoratedEntranceItem), 0, 0));
        }

        [Test]
        public void Place_DecoratedEntranceOverAnArchInside_ReturnsOccupied()
        {
            // El arco cuenta como camino, pero es decoración comprada: no se reemplaza sin avisar.
            PathAlongTheBottom(4);
            _editor.Place(Item("ArcoDeFlores"), 0, 1);
            Assert.AreEqual(EditError.Occupied, _editor.Place(Item(EntranceRules.DecoratedEntranceItem), 0, 0));
        }

        [Test]
        public void Place_DecoratedEntranceWithTheRefundCoveringTheCost_Succeeds()
        {
            // Lo que devuelven los caminos tapados alcanza para pagar, como si se hubieran quitado antes a mano.
            var path = Item("CaminoDeTierra");
            var entrance = Item(EntranceRules.DecoratedEntranceItem);
            PathAlongTheBottom(2);
            _wallet.TrySpend(_wallet.Coins - (entrance.Cost - 3 * path.Cost));
            Assert.AreEqual(EditError.None, _editor.Place(entrance, 0, 0));
            Assert.AreEqual(0, _wallet.Coins);
        }

        [Test]
        public void Place_DecoratedEntranceOverThePaths_NotifiesWithTheEntranceAlreadyPlaced()
        {
            // Quien escucha nunca ve el parque sin entrada, ni al colocar ni al deshacer.
            PathAlongTheBottom(2);
            var seen = new List<bool>();
            _editor.ItemRemoved += _ => seen.Add(_grid.GetCell(0, 0).Content == CellContent.Path);
            _editor.ItemPlaced += _ => seen.Add(_grid.GetCell(0, 0).Content == CellContent.Path);
            _editor.Place(Item(EntranceRules.DecoratedEntranceItem), 0, 0);
            Assert.IsTrue(_editor.Undo());
            Assert.AreEqual(8, seen.Count, "3 caminos y la entrada al colocar; la entrada y 3 caminos al deshacer");
            CollectionAssert.DoesNotContain(seen, false);
        }

        [Test]
        public void Place_DecoratedEntranceInsideAnEnclosure_ReturnsOutsideEnclosuresOnly()
        {
            // Nunca va dentro de un recinto, aunque el recinto tome la esquina.
            _editor.Place(Item("RecintoGrande"), 0, 0);
            Assert.AreEqual(EditError.OutsideEnclosuresOnly, _editor.Place(Item(EntranceRules.DecoratedEntranceItem), 0, 0));
        }

        [Test]
        public void Move_DecoratedEntranceAwayFromTheCorner_ReturnsEntranceOnly()
        {
            _editor.Place(Item(EntranceRules.DecoratedEntranceItem), 0, 0);
            Assert.AreEqual(EditError.EntranceOnly, _editor.Move(_grid.GetPlacementAt(0, 0).Id, 5, 5));
        }
    }
}
