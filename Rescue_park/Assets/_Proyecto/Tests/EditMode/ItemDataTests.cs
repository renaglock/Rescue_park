using System.Linq;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.EditorTools;
using RescueRanch.Sanctuary;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// El catálogo como ScriptableObject: un asset por fila de catalogo.csv y la grilla usando sus definiciones.
    public class ItemDataTests
    {
        private static ItemData FromRow(string name)
        {
            var row = CsvParser.ParseWithHeader(TestData.Read("catalogo.csv")).Single(r => r["objeto"] == name);
            var item = ScriptableObject.CreateInstance<ItemData>();
            item.ApplyCsvRow(row);
            return item;
        }

        [Test]
        public void ApplyCsvRow_Bench_CopiesEveryColumn()
        {
            var bench = FromRow("Banca");
            Assert.AreEqual("Banca", bench.Id);
            Assert.AreEqual(ItemCategory.Services, bench.Category);
            Assert.AreEqual(2, bench.Level);
            Assert.AreEqual(120, bench.Cost);
            Assert.AreEqual(4f, bench.Attractiveness);
            Assert.IsFalse(bench.PaintedPerCell);
            Assert.AreEqual(2, bench.Definition.Width);
            Assert.AreEqual(1, bench.Definition.Height);
            Assert.AreEqual(ItemKind.Object, bench.Definition.Kind);
            Assert.AreEqual(2, bench.Definition.Level);
            Assert.IsFalse(bench.Definition.CountsAsPath);
            Assert.AreEqual(0, bench.Definition.MaxPerPark);
            Assert.AreEqual("Descanso para 2 visitantes.", bench.RuleNote);
        }

        [Test]
        public void ApplyCsvRow_SpecialRows_GetTheirRules()
        {
            Assert.AreEqual(1, FromRow("Clínica veterinaria").Definition.MaxPerPark);
            Assert.AreEqual(1, FromRow("Entrada decorada").Definition.MaxPerPark);
            Assert.AreEqual(0, FromRow("Banca").Definition.MaxPerPark);
            Assert.IsTrue(FromRow("Camino de tierra").PaintedPerCell);
            Assert.AreEqual(ItemKind.Bridge, FromRow("Puente de madera").Definition.Kind);
            Assert.IsTrue(FromRow("Arco de flores").Definition.CountsAsPath);
            Assert.AreEqual(ItemKind.Enclosure, FromRow("Aviario mediano").Definition.Kind);
        }

        [Test]
        public void ImportedCatalog_Assets_MatchTheCsv()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogImporter.CatalogPath);
            Assert.IsNotNull(catalog, "Corre Rescue Ranch > Importar catálogo");
            var csv = CatalogCsv.Parse(TestData.Read("catalogo.csv"));
            // Lo que se vende es el CSV; los regalos de amistad van aparte (GiftTests).
            var forSale = catalog.ForSale.ToList();
            Assert.AreEqual(csv.Count, forSale.Count);
            Assert.AreEqual(63, forSale.Count);
            foreach (var expected in csv)
            {
                var item = catalog.Find(expected.Id);
                Assert.IsNotNull(item, expected.Id);
                var d = item.Definition;
                Assert.AreEqual(expected.Cost, d.Cost, expected.Id);
                Assert.AreEqual(expected.Width, d.Width, expected.Id);
                Assert.AreEqual(expected.Height, d.Height, expected.Id);
                Assert.AreEqual(expected.Category, d.Category, expected.Id);
                Assert.AreEqual(expected.Kind, d.Kind, expected.Id);
                Assert.AreEqual(expected.CountsAsPath, d.CountsAsPath, expected.Id);
                Assert.AreEqual(expected.MaxPerPark, d.MaxPerPark, expected.Id);
                Assert.AreEqual(expected.Level, d.Level, expected.Id);
            }

            Assert.IsNull(catalog.Find("Teletransportador"));
        }

        [Test]
        public void Place_DefinitionFromAsset_WorksInTheGrid()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogImporter.CatalogPath);
            Assert.IsNotNull(catalog, "Corre Rescue Ranch > Importar catálogo");
            var grid = new ParkGrid(10, 10);
            var wallet = new Wallet(1000);
            var editor = new ParkEditor(grid, wallet, TestData.Gifts);
            Assert.AreEqual(EditError.None, editor.Place(catalog.FindDefinition("Banca"), 0, 0));
            Assert.AreEqual(880, wallet.Coins);
            Assert.AreEqual("Banca", grid.GetPlacementAt(1, 0).Item.Id);
        }

        // Una grilla con un objeto "una por parque" en (0, 0): la clínica, que viene colocada, o la entrada decorada.
        private static (ParkGrid grid, ParkEditor editor, ItemDefinition item, Wallet wallet) GridWithOnePerPark(string row = "Clínica veterinaria")
        {
            var item = FromRow(row).Definition;
            var grid = new ParkGrid(12, 8);
            var wallet = new Wallet(2 * item.Cost);
            var editor = new ParkEditor(grid, wallet, TestData.Gifts);
            editor.Place(item, 0, 0);
            return (grid, editor, item, wallet);
        }

        [Test]
        public void Validate_SecondClinic_ReturnsOnePerPark()
        {
            var (_, editor, clinic, _) = GridWithOnePerPark();
            Assert.AreEqual(EditError.OnePerPark, editor.Preview(clinic, 5, 0));
            Assert.AreEqual(EditError.OnePerPark, editor.Place(clinic, 5, 0));
        }

        [Test]
        public void Move_OnePerParkItem_Succeeds()
        {
            var (grid, editor, _, _) = GridWithOnePerPark();
            Assert.AreEqual(EditError.None, editor.Move(grid.GetPlacementAt(0, 0).Id, 5, 0));
        }

        [Test]
        public void Place_AfterRemovingTheDecoratedEntrance_Succeeds()
        {
            // La clínica no se quita (decisiones.md, 1); la otra "una por parque" es la entrada decorada.
            var (_, editor, entrance, _) = GridWithOnePerPark("Entrada decorada");
            editor.RemoveAt(0, 0);
            Assert.AreEqual(EditError.None, editor.Place(entrance, 0, 0));
        }

        [Test]
        public void Undo_RemoveDecoratedEntranceThenPlaceAnother_RestoresExactly()
        {
            var (grid, editor, entrance, wallet) = GridWithOnePerPark("Entrada decorada");
            var before = GridSnapshot.Of(grid, wallet);
            editor.RemoveAt(0, 0);
            Assert.AreEqual(EditError.None, editor.Place(entrance, 0, 0)); // solo va en la esquina (decisiones.md, 16)
            Assert.IsTrue(editor.Undo());
            Assert.IsTrue(editor.Undo());
            Assert.AreEqual(before, GridSnapshot.Of(grid, wallet));
            Assert.AreEqual(1, grid.CountOf(entrance.Id));
        }

        [Test]
        public void Restore_TwoClinics_RemovesTheSecondWithARepair()
        {
            var clinic = FromRow("Clínica veterinaria").Definition;
            var data = new RescueRanch.Saving.SaveData { version = RescueRanch.Saving.SaveData.CurrentVersion, day = 1, level = 5, gridWidth = 12, gridHeight = 8 };
            data.placements.Add(new RescueRanch.Saving.PlacedItemSave { id = 1, itemId = clinic.Id, x = 0, y = 0 });
            data.placements.Add(new RescueRanch.Saving.PlacedItemSave { id = 2, itemId = clinic.Id, x = 6, y = 0 });
            var loaded = RescueRanch.Saving.SaveGame.Restore(data, id => id == clinic.Id ? clinic : null, new RescueRanch.Animals.AnimalSettings(), TestData.Levels);
            Assert.AreEqual(1, loaded.Grid.CountOf(clinic.Id));
            Assert.AreEqual(1, loaded.Repairs.Count);
            StringAssert.Contains("OnePerPark", loaded.Repairs[0]);
        }
    }
}
