using System.Linq;
using NUnit.Framework;
using RescueRanch.Sanctuary;

namespace RescueRanch.Tests
{
    public class CatalogCsvTests
    {
        [Test]
        public void ReadsAll63ItemsWithValidSizes()
        {
            var items = CatalogCsv.Parse(TestData.Read("catalogo.csv"));
            Assert.AreEqual(63, items.Count);
            Assert.IsTrue(items.All(i => i.Width >= 1 && i.Height >= 1 && i.Cost >= 0));
            Assert.AreEqual(63, items.Select(i => i.Id).Distinct().Count(), "Los id deben ser únicos");
        }

        [Test]
        public void SizesAndKindsMatchTheCatalog()
        {
            var items = CatalogCsv.Parse(TestData.Read("catalogo.csv")).ToDictionary(i => i.Id);

            AssertItem(items["RecintoPequeno"], 3, 3, 150, ItemKind.Enclosure);
            AssertItem(items["RecintoMediano"], 6, 4, 400, ItemKind.Enclosure);
            AssertItem(items["AviarioMediano"], 5, 4, 600, ItemKind.Enclosure);
            AssertItem(items["PuenteDeMadera"], 1, 2, 80, ItemKind.Object);
            AssertItem(items["TiendaDeSouvenirs"], 4, 4, 600, ItemKind.Object);
            AssertItem(items["EntradaDecorada"], 3, 2, 960, ItemKind.Object);
            AssertItem(items["CaminoDeTierra"], 1, 1, 2, ItemKind.Path);
            AssertItem(items["CaminoDePiedra"], 1, 1, 8, ItemKind.Path);
            AssertItem(items["Arroyo"], 1, 1, 15, ItemKind.Water);
            AssertItem(items["Estanque"], 1, 1, 15, ItemKind.Water);
            Assert.AreEqual(0.25f, items["CercaDePiedra"].Attractiveness);
        }

        [Test]
        public void ParsesSizeText()
        {
            Assert.AreEqual((2, 1), CatalogCsv.ParseSize("2x1"));
            Assert.Throws<System.FormatException>(() => CatalogCsv.ParseSize("2por1"));
        }

        private static void AssertItem(ItemDefinition item, int width, int height, int cost, ItemKind kind)
        {
            Assert.AreEqual(width, item.Width, item.Id);
            Assert.AreEqual(height, item.Height, item.Id);
            Assert.AreEqual(cost, item.Cost, item.Id);
            Assert.AreEqual(kind, item.Kind, item.Id);
        }
    }
}
