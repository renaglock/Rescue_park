using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Inventory;
using RescueRanch.Saving;
using RescueRanch.Sanctuary;
using RescueRanch.EditorTools;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Los regalos de amistad de 4 corazones (decisiones.md, 12): no se venden, se colocan sin pagar y, al quitarlos,
    /// vuelven al inventario sin dar monedas.
    public class GiftTests
    {
        private List<ItemData> _giftAssets;
        private Dictionary<string, ItemDefinition> _gifts;
        private ParkGrid _grid;
        private Wallet _wallet;
        private GiftInventory _inventory;
        private ParkEditor _editor;

        [SetUp]
        public void SetUp()
        {
            _giftAssets = ItemData.CreateGifts();
            _gifts = _giftAssets.ToDictionary(g => g.Id, g => g.Definition);
            _grid = new ParkGrid(12, 8);
            _wallet = new Wallet(500);
            _inventory = new GiftInventory();
            _editor = new ParkEditor(_grid, _wallet, _inventory);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var gift in _giftAssets) Object.DestroyImmediate(gift);
        }

        private ItemDefinition Bench => _gifts["BancaTallada"];

        private SaveData Capture() => SaveGame.Capture(_wallet, new GameClock(), _grid, new CleaningSystem(new AnimalSettings()), new List<AnimalState>(),
            TestData.Reserve(), new Backpack(), new ForageZone(Zone.Forest), new ForageZone(Zone.Jungle), TestData.Missions, TestData.Neighbors,
            TestData.Employees, _inventory);

        // Lo que no es regalo y usan las pruebas, para que la carga lo encuentre.
        private static readonly ItemDefinition[] Others = { ParkGridTests.Tree, ParkGridTests.Bench, ParkGridTests.SmallEnclosure };

        private ItemDefinition FindItem(string id) => _gifts.TryGetValue(id, out var gift) ? gift : Others.FirstOrDefault(i => i.Id == id);

        private LoadedGame Restore(SaveData data) => SaveGame.Restore(data, FindItem, new AnimalSettings(), TestData.Levels);

        [Test]
        public void CreateGifts_AreTheExclusiveItemsOfTheNeighbors()
        {
            var neighbors = RescueRanch.Neighbors.NeighborData.CreateDefaults();
            CollectionAssert.AreEquivalent(neighbors.Select(n => n.ExclusiveItem), _gifts.Keys);
            foreach (var n in neighbors) Object.DestroyImmediate(n);
        }

        [Test]
        public void CreateGifts_EachGift_IsFreeDecorationOnePerPark()
        {
            Assert.IsTrue(_gifts.Values.All(g => g.IsGift && g.Cost == 0 && g.MaxPerPark == 1 && g.Category == ItemCategory.Decoration));
        }

        [Test]
        public void Definition_GiftWithACost_StillCostsNothing()
        {
            Assert.AreEqual(0, new ItemDefinition("BancaTallada", 300, 8f, 2, 1, ItemKind.Object, isGift: true).Cost);
        }

        [Test]
        public void ForSale_CatalogWithGifts_LeavesThemOut()
        {
            var (catalog, bench) = CatalogWithBenchAndGifts();
            CollectionAssert.AreEqual(new[] { "Banca" }, catalog.ForSale.Select(i => i.Id));
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(bench);
        }

        [Test]
        public void Find_AGift_StillFindsItToLoadTheGame()
        {
            var (catalog, bench) = CatalogWithBenchAndGifts();
            Assert.IsTrue(catalog.Find("BancaTallada").IsGift);
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(bench);
        }

        private (ItemCatalog catalog, ItemData bench) CatalogWithBenchAndGifts()
        {
            var bench = ScriptableObject.CreateInstance<ItemData>();
            bench.ApplyCsvRow(CsvParser.ParseWithHeader(TestData.Read("catalogo.csv")).Single(r => r["objeto"] == "Banca"));
            var catalog = ScriptableObject.CreateInstance<ItemCatalog>();
            catalog.SetItems(new[] { bench }.Concat(_giftAssets));
            return (catalog, bench);
        }

        [Test]
        public void CatalogAsset_AfterImport_HasTheThreeGifts()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogImporter.CatalogPath);
            Assert.IsNotNull(catalog, "Falta Datos/Catalogo.asset: corre Rescue Ranch > Importar catálogo");
            CollectionAssert.AreEquivalent(_gifts.Keys, catalog.Items.Where(i => i.IsGift).Select(i => i.Id));
        }

        [Test]
        public void NeighborAssets_EachExclusiveItem_IsAGiftOfTheCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogImporter.CatalogPath);
            Assert.IsNotNull(catalog, "Falta Datos/Catalogo.asset: corre Rescue Ranch > Importar catálogo");
            var neighbors = AssetDatabase.FindAssets("t:NeighborData", new[] { NeighborAssetCreator.Folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<RescueRanch.Neighbors.NeighborData>(AssetDatabase.GUIDToAssetPath(guid))).ToList();
            Assert.AreEqual(3, neighbors.Count, "Corre Rescue Ranch > Crear vecinos");
            foreach (var n in neighbors)
            {
                var item = catalog.Find(n.ExclusiveItem);
                Assert.IsTrue(item != null && item.IsGift, n.name);
            }
        }

        [Test]
        public void Validate_GiftWithNoneInTheInventory_ReturnsNoGiftLeft()
        {
            // La regla vive en la validación única: el editor pasa cuántos quedan; mover y cargar no los cuentan.
            Assert.AreEqual(EditError.NoGiftLeft, _grid.Validate(Bench, 2, 2, 500, giftsInHand: 0));
            Assert.AreEqual(EditError.None, _grid.Validate(Bench, 2, 2, 500));
        }

        [Test]
        public void Place_GiftInTheInventory_CostsNothing()
        {
            _inventory.Add(Bench.Id);
            Assert.AreEqual(EditError.None, _editor.Place(Bench, 2, 2));
            Assert.AreEqual(500, _wallet.Coins);
        }

        [Test]
        public void Place_GiftInTheInventory_TakesItFromTheInventory()
        {
            _inventory.Add(Bench.Id);
            _editor.Place(Bench, 2, 2);
            Assert.AreEqual(0, _inventory.Count(Bench.Id));
        }

        [Test]
        public void Place_GiftNotInTheInventory_ReturnsNoGiftLeft()
        {
            Assert.AreEqual(EditError.NoGiftLeft, _editor.Preview(Bench, 2, 2));
            Assert.AreEqual(EditError.NoGiftLeft, _editor.Place(Bench, 2, 2));
            Assert.AreEqual(0, _grid.CountOf(Bench.Id));
        }

        [Test]
        public void Remove_PlacedGift_GoesBackToTheInventoryWithoutCoins()
        {
            _inventory.Add(Bench.Id);
            _editor.Place(Bench, 2, 2);
            Assert.AreEqual(EditError.None, _editor.RemoveAt(2, 2));
            Assert.AreEqual((500, 1), (_wallet.Coins, _inventory.Count(Bench.Id)));
        }

        [Test]
        public void Undo_PlacingAGift_ReturnsItToTheInventory()
        {
            _inventory.Add(Bench.Id);
            _editor.Place(Bench, 2, 2);
            Assert.IsTrue(_editor.Undo());
            Assert.AreEqual((0, 1), (_grid.CountOf(Bench.Id), _inventory.Count(Bench.Id)));
        }

        [Test]
        public void Undo_RemovingAGift_PlacesItAgainFromTheInventory()
        {
            _inventory.Add(Bench.Id);
            _editor.Place(Bench, 2, 2);
            _editor.RemoveAt(2, 2);
            Assert.IsTrue(_editor.Undo());
            Assert.AreEqual((1, 0), (_grid.CountOf(Bench.Id), _inventory.Count(Bench.Id)));
        }

        [Test]
        public void RoundTrip_GiftsInTheInventory_AreKept()
        {
            _inventory.Add(Bench.Id);
            _inventory.Add("CarritoDeHelados");
            CollectionAssert.AreEqual(_inventory.ToArray(), Restore(SaveGame.FromJson(SaveGame.ToJson(Capture()))).Gifts.ToArray());
        }

        [Test]
        public void Restore_SomethingThatIsNotAGiftInTheInventory_IsDropped()
        {
            var data = Capture();
            data.gifts = new[] { "Banca" };
            var loaded = Restore(data);
            CollectionAssert.IsEmpty(loaded.Gifts.ToArray());
            Assert.AreEqual(1, loaded.Repairs.Count);
        }

        [Test]
        public void Restore_UnknownIdInTheInventory_IsDropped()
        {
            var data = Capture();
            data.gifts = new[] { "Teletransportador" };
            CollectionAssert.IsEmpty(Restore(data).Gifts.ToArray());
        }

        [Test]
        public void Restore_GiftPlacedAndInTheInventory_KeepsOnlyThePlacedOne()
        {
            // Cada vecino da su regalo una vez: entre el parque y el inventario hay uno.
            var data = Capture();
            data.placements.Add(new PlacedItemSave { id = 90, itemId = Bench.Id, x = 2, y = 2, paidCost = 0 });
            data.gifts = new[] { Bench.Id };
            var loaded = Restore(data);
            Assert.AreEqual((1, 0), (loaded.Grid.CountOf(Bench.Id), loaded.Gifts.Count(Bench.Id)));
        }

        [Test]
        public void Restore_TwoCopiesOfAGiftWithDifferentIds_KeepsOne()
        {
            var data = Capture();
            data.placements.Add(new PlacedItemSave { id = 90, itemId = Bench.Id, x = 2, y = 2, paidCost = 0 });
            data.placements.Add(new PlacedItemSave { id = 91, itemId = Bench.Id, x = 6, y = 2, paidCost = 0 });
            var loaded = Restore(data);
            Assert.AreEqual((1, 0), (loaded.Grid.CountOf(Bench.Id), loaded.Gifts.Count(Bench.Id)));
        }

        [Test]
        public void Restore_DuplicatedIdWhoseFirstCopyDoesNotFit_KeepsTheGiftOnce()
        {
            var data = Capture();
            data.placements.Add(new PlacedItemSave { id = 90, itemId = Bench.Id, x = 11, y = 0, paidCost = 0 });
            data.placements.Add(new PlacedItemSave { id = 90, itemId = Bench.Id, x = 2, y = 2, paidCost = 0 });
            var loaded = Restore(data);
            Assert.AreEqual((1, 0), (loaded.Grid.CountOf(Bench.Id), loaded.Gifts.Count(Bench.Id)));
        }

        [Test]
        public void Restore_Version8_HasAnEmptyInventoryAndNoRepairs()
        {
            // Antes de la versión 9 no había regalos. No hay partidas reales de antes (ninguna escena guarda todavía), así que
            // no se reparte el regalo de un vecino que ya pasó la recompensa 4.
            var data = Capture();
            data.version = 8;
            data.gifts = null;
            var loaded = Restore(data);
            CollectionAssert.IsEmpty(loaded.Gifts.ToArray());
            CollectionAssert.IsEmpty(loaded.Repairs);
        }

        [Test]
        public void Restore_PlacedGiftThatNoLongerFits_GoesBackToTheInventory()
        {
            var data = Capture();
            data.placements.Add(new PlacedItemSave { id = 90, itemId = Bench.Id, x = 11, y = 0, paidCost = 300 });
            var loaded = Restore(data);
            Assert.AreEqual((0, 1), (loaded.Grid.CountOf(Bench.Id), loaded.Gifts.Count(Bench.Id)));
            Assert.AreEqual(500, loaded.Wallet.Coins);
        }

        [Test]
        public void Restore_PlacedGiftWithAPaidCost_KeepsItFree()
        {
            // Un regalo nunca se pagó: quitarlo después de cargar no puede dar monedas.
            var data = Capture();
            data.placements.Add(new PlacedItemSave { id = 90, itemId = Bench.Id, x = 2, y = 2, paidCost = 300 });
            Assert.AreEqual(0, Restore(data).Grid.GetPlacement(90).PaidCost);
        }

        [Test]
        public void ThousandsOfGiftActions_EachGiftStaysOnce()
        {
            // Colocar, mover (también un recinto con un regalo adentro), quitar, deshacer y guardar al azar: cada regalo está o en
            // el parque o en el inventario, una sola vez, y las monedas cuadran.
            foreach (var id in _gifts.Keys) _inventory.Add(id);
            var items = _gifts.Values.Concat(Others).ToList();
            var random = new System.Random(22122026);
            var history = new Stack<string>();
            int giftsPlaced = 0, giftsRemoved = 0, undone = 0;
            string Snapshot() => GridSnapshot.Of(_grid, _wallet) + "|" + string.Join(",", _inventory.ToArray());

            for (var step = 0; step < 2000; step++)
            {
                var roll = random.NextDouble();
                var before = Snapshot();
                if (roll < 0.4)
                {
                    var item = items[random.Next(items.Count)];
                    var result = _editor.Place(item, random.Next(_grid.Width), random.Next(_grid.Height));
                    if (result == EditError.None) { history.Push(before); if (item.IsGift) giftsPlaced++; }
                    else Assert.AreEqual(before, Snapshot(), $"Paso {step}: un Place fallido cambió algo");
                }
                else if (roll < 0.6 && _grid.Placements.Any())
                {
                    var all = _grid.Placements.ToList();
                    var target = all[random.Next(all.Count)];
                    var (x, y) = (random.Next(_grid.Width), random.Next(_grid.Height));
                    if (_editor.Move(target.Id, x, y) == EditError.None && (x != target.X || y != target.Y)) history.Push(before);
                    else Assert.AreEqual(before, Snapshot(), $"Paso {step}: un Move fallido cambió algo");
                }
                else if (roll < 0.8)
                {
                    // La mitad de las veces, un regalo colocado: al azar casi nunca vuelven al inventario.
                    var placedGifts = _grid.Placements.Where(p => p.Item.IsGift).ToList();
                    var removed = placedGifts.Count > 0 && random.NextDouble() < 0.5 ? placedGifts[random.Next(placedGifts.Count)]
                        : _grid.GetPlacementAt(random.Next(_grid.Width), random.Next(_grid.Height));
                    if (removed != null && _editor.Remove(removed.Id) == EditError.None)
                    {
                        history.Push(before);
                        if (removed.Item.IsGift) giftsRemoved++;
                    }
                    else Assert.AreEqual(before, Snapshot(), $"Paso {step}: un Remove fallido cambió algo");
                }
                else
                {
                    Assert.AreEqual(history.Count > 0, _editor.Undo(), $"Paso {step}: Undo");
                    if (history.Count > 0)
                    {
                        Assert.AreEqual(history.Pop(), Snapshot(), $"Paso {step}: deshacer no dejó todo igual");
                        undone++;
                    }
                }

                foreach (var id in _gifts.Keys) Assert.AreEqual(1, _inventory.Count(id) + _grid.CountOf(id), $"Paso {step}: {id}");
                GridSnapshot.AssertConsistent(_grid, _wallet, 500, $"Paso {step}");
                if (step % 250 == 0)
                {
                    var loaded = Restore(SaveGame.FromJson(SaveGame.ToJson(Capture())));
                    Assert.IsEmpty(loaded.Repairs, $"Paso {step}: {string.Join("; ", loaded.Repairs)}");
                    Assert.AreEqual(Snapshot(), GridSnapshot.Of(loaded.Grid, loaded.Wallet) + "|" + string.Join(",", loaded.Gifts.ToArray()), $"Paso {step}");
                }
            }

            Assert.Greater(giftsPlaced, 50, $"colocados {giftsPlaced}, quitados {giftsRemoved}, deshechos {undone}");
            Assert.Greater(giftsRemoved, 20);
            Assert.Greater(undone, 50);
        }
    }
}
