using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.Sanctuary;

namespace RescueRanch.Tests
{
    /// Las reglas del editor de docs/decisiones.md (19 de diciembre): la clínica, lo que va dentro de un recinto y los
    /// servicios que necesitan camino.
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
            _editor = new ParkEditor(_grid, _wallet);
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
            Assert.IsTrue(_editor.PreviewLacksPath(Item(id), x, y));
        }

        [Test]
        public void PreviewLacksPath_ServiceTouchingAPath_IsFalse()
        {
            PathAlongTheBottom(5);
            Assert.IsFalse(_editor.PreviewLacksPath(Item("Banca"), 3, 1));
        }

        [TestCase(ParkServices.BinItem)]
        [TestCase(ParkServices.ClinicItem)]
        [TestCase("Arbol")]
        public void PreviewLacksPath_NotAServiceOrBusiness_IsFalse(string id)
        {
            // El aviso es para servicios y negocios; la clínica no necesita camino (decisiones.md, 10).
            Assert.IsFalse(_editor.PreviewLacksPath(Item(id), 10, 10));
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
    }
}
