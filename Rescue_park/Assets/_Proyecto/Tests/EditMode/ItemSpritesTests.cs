using System.Linq;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.EditorTools;
using RescueRanch.Sanctuary;
using RescueRanch.View;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// El dibujo de cada objeto del catálogo: todos tienen el suyo, los setos y las cercas se unen y los caminos eligen su hoja.
    public class ItemSpritesTests
    {
        private ArtLibrary _art;
        private ParkGrid _grid;

        [SetUp]
        public void SetUp()
        {
            _art = AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtGenerator.LibraryPath);
            Assume.That(_art, Is.Not.Null, "Corre Rescue Ranch > Generar arte");
            _grid = new ParkGrid(12, 12);
        }

        private static ItemDefinition Item(string id) =>
            AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Proyecto/Datos/Catalogo.asset").Items.First(i => i.Id == id).Definition;

        [Test]
        public void EveryCatalogItem_HasItsOwnArt()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Proyecto/Datos/Catalogo.asset");
            var withArt = _art.ItemsWithArt.ToHashSet();
            var missing = catalog.Items.Where(i => i.Definition.Kind == ItemKind.Object || i.Definition.Kind == ItemKind.Bridge || i.Definition.Kind == ItemKind.Path)
                .Select(i => i.Id).Where(id => !withArt.Contains(id)).ToList();
            Assert.IsEmpty(missing, "Se verían como el cartel de reemplazo: " + string.Join(" ", missing));
        }

        [Test]
        public void Water_InWinter_IsFrozenInTheParkAndInThePreview()
        {
            var water = new PlacedItem(1, Item("Arroyo"), 2, 2, 0);
            var root = new GameObject("Agua");
            try
            {
                ItemDrawing.Draw(root.transform, _art, _grid, water, Season.Winter);
                Assert.AreSame(_art.At("tiles/agua_0_invierno", 0), root.GetComponentInChildren<SpriteRenderer>().sprite);
                Assert.AreEqual("tiles/agua_centro_0_invierno", _art.ForSeason("tiles/agua_centro_0", Season.Winter));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void EveryItemAndCategory_HasItsIcon()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Proyecto/Datos/Catalogo.asset");
            foreach (var item in catalog.Items) Assert.IsNotNull(_art.Get("iconos/catalogo", item.Id), item.Id);
            foreach (var category in System.Enum.GetNames(typeof(ItemCategory))) Assert.IsNotNull(_art.Get("iconos/categorias", category), category);
        }

        [Test]
        public void ForItem_InEverySeason_FindsTheSprite()
        {
            foreach (var id in _art.ItemsWithArt.Where(id => !_art.IsPathSheet(id)))
                foreach (Season season in System.Enum.GetValues(typeof(Season)))
                    for (var mask = 0; mask < (_art.Connects(id) ? 16 : 1); mask++)
                        Assert.IsNotNull(_art.ForItem(id, season, mask), $"{id} {season} {mask}");
        }

        [Test]
        public void Draw_EveryCatalogItemInEverySeason_LeavesNoEmptySprite()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Proyecto/Datos/Catalogo.asset");
            foreach (var item in catalog.Items.Select(i => i.Definition))
                foreach (Season season in System.Enum.GetValues(typeof(Season)))
                {
                    var root = new GameObject(item.Id);
                    try
                    {
                        ItemDrawing.Draw(root.transform, _art, _grid, new PlacedItem(1, item, 2, 2, 0), season);
                        var renderers = root.GetComponentsInChildren<SpriteRenderer>();
                        Assert.IsNotEmpty(renderers, $"{item.Id} {season}");
                        foreach (var renderer in renderers) Assert.IsNotNull(renderer.sprite, $"{item.Id} {season} {renderer.name}");
                    }
                    finally
                    {
                        Object.DestroyImmediate(root);
                    }
                }
        }

        [Test]
        public void PathSheets_EveryPathInEverySeason_HasTheEdgesAndTheCenters()
        {
            foreach (var id in new[] { "CaminoDeTierra", "CaminoDePiedra", "PuenteDeMadera", "ArcoDeFlores", "EntradaDecorada" })
                foreach (Season season in System.Enum.GetValues(typeof(Season)))
                {
                    var (edges, centers) = _art.PathSheets(id);
                    Assert.AreEqual(47, _art.Count(_art.ForSeason(edges, season)), $"{id} {season}");
                    Assert.Greater(_art.Count(_art.ForSeason(centers, season)), 0, $"{id} {season}");
                }
        }

        [Test]
        public void ForItem_TreeInAutumn_UsesTheAutumnSheet()
        {
            Assert.AreSame(_art.Get("objetos/arbol_otono", "arbol"), _art.ForItem("Arbol", Season.Autumn));
            Assert.AreSame(_art.Get("objetos/arbol", "arbol"), _art.ForItem("Arbol", Season.Spring));
        }

        [Test]
        public void ForItem_UnknownItem_UsesTheSign()
        {
            Assert.AreSame(_art.Get("objetos/objetos", "cartel"), _art.ForItem("NoExiste", Season.Spring));
        }

        [Test]
        public void Connections_HedgeRow_JoinsOnlyWithOtherHedges()
        {
            var middle = _grid.Place(Item("Seto"), 5, 5, 0);
            _grid.Place(Item("Seto"), 6, 5, 0);
            _grid.Place(Item("Seto"), 5, 6, 0);
            _grid.Place(Item("CercaDePiedra"), 4, 5, 0);
            Assert.AreEqual(EnclosureFence.North | EnclosureFence.East, ItemDrawing.Connections(_grid, middle));
        }

        [Test]
        public void Connections_MovingThePiece_DoesNotJoinItsOldPlace()
        {
            var hedge = _grid.Place(Item("Seto"), 5, 5, 0);
            Assert.AreEqual(0, ItemDrawing.Connections(_grid, new PlacedItem(hedge.Id, hedge.Item, 6, 5, 0)));
            Assert.AreEqual(EnclosureFence.West, ItemDrawing.Connections(_grid, new PlacedItem(0, hedge.Item, 6, 5, 0)), "Una pieza nueva sí se une");
        }

        [Test]
        public void Connections_ThroughTheFenceOfAnEnclosure_DoesNotJoin()
        {
            _grid.Place(Item("RecintoPequeno"), 2, 2, 0);
            var inside = _grid.Place(Item("Seto"), 2, 3, 0);
            _grid.Place(Item("Seto"), 1, 3, 0);
            Assert.AreEqual(0, ItemDrawing.Connections(_grid, inside));
        }

        [Test]
        public void Connections_AtTheCornerOfTheGrid_DoesNotLookOutside()
        {
            var corner = _grid.Place(Item("Seto"), 11, 11, 0);
            Assert.AreEqual(0, ItemDrawing.Connections(_grid, corner));
        }

        [Test]
        public void PathSheets_StoneAndDirt_AreDifferent()
        {
            Assert.AreEqual(("tiles/camino", "tiles/camino_centro"), _art.PathSheets("CaminoDeTierra"));
            Assert.AreEqual(("tiles/camino_de_piedra", "tiles/camino_de_piedra_centro"), _art.PathSheets("CaminoDePiedra"));
        }

        [Test]
        public void PathSheets_WalkableObjectWithoutItsOwnPath_UsesDirt()
        {
            Assert.AreEqual(("tiles/camino", "tiles/camino_centro"), _art.PathSheets("ArcoDeFlores"));
            Assert.AreEqual(("tiles/camino", "tiles/camino_centro"), _art.PathSheets(null));
        }
    }
}
