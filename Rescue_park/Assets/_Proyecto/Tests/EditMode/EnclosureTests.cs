using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Recintos y especies: tamaño mínimo, aviario, capacidad, objetos que exige cada una y mover animales (RF-10).
    public class EnclosureTests
    {
        private readonly List<SpeciesData> _created = new List<SpeciesData>();
        private Dictionary<string, ItemDefinition> _catalog;
        private ParkGrid _grid;
        private ParkEditor _editor;

        [SetUp]
        public void SetUp()
        {
            _catalog = CatalogCsv.Parse(TestData.Read("catalogo.csv")).ToDictionary(i => i.Id);
            _grid = new ParkGrid(30, 20);
            _editor = new ParkEditor(_grid, new Wallet(100000), TestData.Gifts);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var s in _created) Object.DestroyImmediate(s);
            _created.Clear();
        }

        private SpeciesData Species(string id)
        {
            var row = CsvParser.ParseWithHeader(TestData.Read("especies.csv")).Single(r => IdUtil.ToId(r["especie"]) == id);
            var species = ScriptableObject.CreateInstance<SpeciesData>();
            species.ApplyCsvRow(row);
            _created.Add(species);
            return species;
        }

        private PlacedItem Enclosure(string itemId, int x, int y)
        {
            Assert.AreEqual(EditError.None, _editor.Place(_catalog[itemId], x, y));
            return _grid.GetPlacementAt(x, y);
        }

        private List<PlacedItem> Inside(PlacedItem enclosure) => _grid.ItemsInEnclosure(enclosure.Id).ToList();

        private static AnimalState Animal(int id, string species, int enclosureId = 0) => new AnimalState { id = id, speciesId = species, enclosureId = enclosureId };

        [Test]
        public void CatalogParse_Enclosures_HaveSizeAndCapacity()
        {
            Assert.AreEqual((EnclosureSize.Small, 3), (_catalog["RecintoPequeno"].EnclosureSize, _catalog["RecintoPequeno"].Capacity));
            Assert.AreEqual((EnclosureSize.Medium, 5), (_catalog["RecintoMediano"].EnclosureSize, _catalog["RecintoMediano"].Capacity));
            Assert.AreEqual((EnclosureSize.Large, 6), (_catalog["RecintoGrande"].EnclosureSize, _catalog["RecintoGrande"].Capacity));
            Assert.AreEqual((EnclosureSize.Aviary, 5), (_catalog["AviarioMediano"].EnclosureSize, _catalog["AviarioMediano"].Capacity));
            Assert.AreEqual(0, _catalog["Banca"].Capacity);
        }

        [Test]
        public void SpeciesParse_TraitText_GivesRequirementsAndTraits()
        {
            CollectionAssert.AreEqual(new[] { "TierraBlanda" }, Species("Conejo").RequiredItems);
            CollectionAssert.AreEqual(new[] { "RocaParaAsolearse" }, Species("Tortuga").RequiredItems);
            Assert.IsTrue(Species("Tortuga").NeedsWater);
            CollectionAssert.AreEqual(new[] { "CharcoDeBarro" }, Species("Tapir").RequiredItems);
            CollectionAssert.AreEqual(new[] { "PlataformaAlta" }, Species("PandaRojo").RequiredItems);
            CollectionAssert.AreEqual(new[] { "VegetacionDensa" }, Species("Okapi").RequiredItems);
            CollectionAssert.IsEmpty(Species("Erizo").RequiredItems);
            Assert.IsTrue(Species("Erizo").Hibernates && Species("Erizo").Nocturnal);
            Assert.IsTrue(Species("Tortuga").Hibernates);
            Assert.IsTrue(Species("Capibara").SadAlone);
            Assert.IsFalse(Species("Conejo").Hibernates || Species("Conejo").Nocturnal || Species("Conejo").SadAlone);
        }

        [TestCase(EnclosureSize.Small, EnclosureSize.Small, true)]
        [TestCase(EnclosureSize.Small, EnclosureSize.Large, true)]
        [TestCase(EnclosureSize.Medium, EnclosureSize.Small, false)]
        [TestCase(EnclosureSize.Large, EnclosureSize.Medium, false)]
        [TestCase(EnclosureSize.Aviary, EnclosureSize.Aviary, true)]
        [TestCase(EnclosureSize.Aviary, EnclosureSize.Large, false)]
        [TestCase(EnclosureSize.Small, EnclosureSize.Aviary, false)]
        public void SizeFits_MinimumAndAviary_FollowTheGdd(EnclosureSize minimum, EnclosureSize enclosure, bool fits)
        {
            Assert.AreEqual(fits, EnclosureRules.SizeFits(minimum, enclosure));
        }

        [Test]
        public void CanHouse_WrongSizeOrType_ExplainsWhy()
        {
            var small = Enclosure("RecintoPequeno", 0, 0);
            var aviary = Enclosure("AviarioMediano", 10, 0);
            var none = new List<AnimalState>();
            Assert.AreEqual(HousingError.TooSmall, EnclosureRules.CanHouse(Species("ZorroRojo"), small, none, Inside(small)));
            Assert.AreEqual(HousingError.WrongType, EnclosureRules.CanHouse(Species("Tucan"), small, none, Inside(small)));
            Assert.AreEqual(HousingError.WrongType, EnclosureRules.CanHouse(Species("Erizo"), aviary, none, Inside(aviary)));
            Assert.AreEqual(HousingError.None, EnclosureRules.CanHouse(Species("Tucan"), aviary, none, Inside(aviary)));
            Assert.AreEqual(HousingError.NotAnEnclosure, EnclosureRules.CanHouse(Species("Erizo"), null, none, new List<PlacedItem>()));
        }

        private static List<AnimalState> Erizos(int count, int enclosureId)
        {
            var list = new List<AnimalState>();
            for (var i = 1; i <= count; i++) list.Add(Animal(i, "Erizo", enclosureId));
            return list;
        }

        [Test]
        public void CanHouse_FullEnclosure_ReturnsFull()
        {
            var small = Enclosure("RecintoPequeno", 0, 0);
            Assert.AreEqual(HousingError.Full, EnclosureRules.CanHouse(Species("Erizo"), small, Erizos(3, small.Id), Inside(small)));
        }

        [Test]
        public void CanHouse_OneSpaceLeft_Accepts()
        {
            var small = Enclosure("RecintoPequeno", 0, 0);
            Assert.AreEqual(HousingError.None, EnclosureRules.CanHouse(Species("Erizo"), small, Erizos(2, small.Id), Inside(small)));
        }

        [Test]
        public void CanHouse_AnotherSpeciesInside_ReturnsOtherSpecies()
        {
            var small = Enclosure("RecintoPequeno", 0, 0);
            var others = new List<AnimalState> { Animal(9, "Ardilla", small.Id) };
            Assert.AreEqual(HousingError.OtherSpecies, EnclosureRules.CanHouse(Species("Erizo"), small, others, Inside(small)));
        }

        [Test]
        public void FreeSpaces_TwoOfThree_ReturnsOne()
        {
            Assert.AreEqual(1, EnclosureRules.FreeSpaces(Enclosure("RecintoPequeno", 0, 0), 2));
        }

        [Test]
        public void MissingItems_TortoiseInEmptyEnclosure_ListsRockAndPond()
        {
            var small = Enclosure("RecintoPequeno", 0, 0);
            CollectionAssert.AreEquivalent(new[] { "RocaParaAsolearse", EnclosureRules.WaterItem }, EnclosureRules.MissingItems(Species("Tortuga"), Inside(small)));
        }

        [Test]
        public void SpeciesParse_DecisionRequirements_PondAndTree()
        {
            // decisiones.md, 2: estanque para la capibara y el tapir (que sigue pidiendo su charco) y un árbol para cuatro especies.
            Assert.IsTrue(Species("Capibara").NeedsWater && Species("Tapir").NeedsWater);
            foreach (var id in new[] { "Ardilla", "PandaRojo", "Perezoso", "MonoCapuchino" }) Assert.IsTrue(Species(id).NeedsTree, id);
            Assert.IsFalse(Species("Conejo").NeedsTree || Species("Capibara").NeedsTree);
        }

        [Test]
        public void SpeciesParse_Raccoon_HasNoPlacementRule()
        {
            // decisiones.md, 3: el mapache lava su comida solo como animación.
            var raccoon = Species("Mapache");
            Assert.IsFalse(raccoon.NeedsWater || raccoon.NeedsTree);
            CollectionAssert.IsEmpty(raccoon.RequiredItems);
        }

        [Test]
        public void MissingItems_SquirrelWithoutTree_ListsTheTree()
        {
            var small = Enclosure("RecintoPequeno", 0, 0);
            CollectionAssert.AreEqual(new[] { EnclosureRules.TreeItem }, EnclosureRules.MissingItems(Species("Ardilla"), Inside(small)));
        }

        [TestCase("Arbol")]
        [TestCase("ArbolGrande")]
        public void MissingItems_SquirrelWithATreeOrABigTree_ReturnsEmpty(string tree)
        {
            var small = Enclosure("RecintoPequeno", 0, 0);
            Assert.AreEqual(EditError.None, _editor.Place(_catalog[tree], 1, 1));
            CollectionAssert.IsEmpty(EnclosureRules.MissingItems(Species("Ardilla"), Inside(small)));
        }

        [Test]
        public void MissingItems_RockAndPondPlaced_ReturnsEmpty()
        {
            var small = Enclosure("RecintoPequeno", 0, 0);
            Assert.AreEqual(EditError.None, _editor.Place(_catalog["Estanque"], 1, 1));
            Assert.AreEqual(EditError.None, _editor.Place(_catalog["RocaParaAsolearse"], 2, 2));
            CollectionAssert.IsEmpty(EnclosureRules.MissingItems(Species("Tortuga"), Inside(small)));
        }

        [Test]
        public void MissingItems_StreamInsteadOfPond_StillMissesThePond()
        {
            var small = Enclosure("RecintoPequeno", 0, 0);
            Assert.AreEqual(EditError.None, _editor.Place(_catalog["Arroyo"], 1, 1));
            CollectionAssert.Contains(EnclosureRules.MissingItems(Species("Tortuga"), Inside(small)), EnclosureRules.WaterItem);
        }

        [Test]
        public void CanHouse_MissingRequiredItems_StillHouses()
        {
            var small = Enclosure("RecintoPequeno", 0, 0);
            Assert.AreEqual(HousingError.None, EnclosureRules.CanHouse(Species("Conejo"), small, new List<AnimalState>(), Inside(small)));
        }

        [Test]
        public void House_ToAnotherEnclosureOfItsSpecies_MovesTheAnimal()
        {
            var first = Enclosure("RecintoPequeno", 0, 0);
            var second = Enclosure("RecintoPequeno", 5, 0);
            Assert.AreEqual(EditError.None, _editor.Place(_catalog["TierraBlanda"], 1, 1));
            Assert.AreEqual(EditError.None, _editor.Place(_catalog["TierraBlanda"], 6, 1));
            var conejo = Species("Conejo");
            var copito = Animal(1, "Conejo");
            Assert.AreEqual(HousingError.None, EnclosureRules.House(copito, conejo, first, new List<AnimalState>(), Inside(first)));
            Assert.AreEqual(first.Id, copito.enclosureId);
            Assert.AreEqual(HousingError.None, EnclosureRules.House(copito, conejo, second, new List<AnimalState> { Animal(2, "Conejo", second.Id) }, Inside(second)));
            Assert.AreEqual(second.Id, copito.enclosureId);
        }

        [Test]
        public void House_TargetWithAnotherSpecies_LeavesTheAnimalWhereItWas()
        {
            var first = Enclosure("RecintoPequeno", 0, 0);
            var second = Enclosure("RecintoPequeno", 5, 0);
            var erizo = Animal(1, "Erizo", first.Id);
            var result = EnclosureRules.House(erizo, Species("Erizo"), second, new List<AnimalState> { Animal(2, "Ardilla", second.Id) }, Inside(second));
            Assert.AreEqual(HousingError.OtherSpecies, result);
            Assert.AreEqual(first.Id, erizo.enclosureId);
        }
    }
}
