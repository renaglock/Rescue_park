using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Exploration;
using RescueRanch.Game;
using RescueRanch.Inventory;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Las reglas de andar por el parque y por el bosque: qué hace el botón, qué se recoge y mantenerlo apretado.
    public class FieldRulesTests
    {
        private const float Reach = 1.5f, Far = float.PositiveInfinity;

        private static ZoneMap Forest() => ZoneMap.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "_Proyecto", "Datos", "Mapas", "Bosque.txt")));

        private static ForageZone FullZone()
        {
            var zone = new ForageZone(Zone.Forest);
            zone.Replenish(new EconomySettings());
            return zone;
        }

        [Test]
        public void Choose_PicksOneThingInOrder()
        {
            var near = new Surroundings { Bed = 1f, Bush = 1f, Animal = 1f, Litter = 1f, EnclosureId = 5, Box = 1f, Sign = 1f, Rosa = 1f, OldGate = 1.5f };
            Assert.AreEqual(SanctuaryAction.Sleep, SanctuaryActions.Choose(Reach, near));
            near.Bed = Far;
            Assert.AreEqual(SanctuaryAction.Gather, SanctuaryActions.Choose(Reach, near));
            near.Bush = Far;
            Assert.AreEqual(SanctuaryAction.Care, SanctuaryActions.Choose(Reach, near));
            near.Animal = Far;
            Assert.AreEqual(SanctuaryAction.Shovel, SanctuaryActions.Choose(Reach, near));
            near.EnclosureId = 0;
            Assert.AreEqual(SanctuaryAction.Litter, SanctuaryActions.Choose(Reach, near));
            (near.Animal, near.AnimalNeeds) = (1f, true);
            Assert.AreEqual(SanctuaryAction.Care, SanctuaryActions.Choose(Reach, near), "El que pide algo va antes que la basura");
            near.AnimalNeeds = false;
            Assert.AreEqual(SanctuaryAction.Litter, SanctuaryActions.Choose(Reach, near), "Regalonear puede esperar");
            (near.Animal, near.Litter) = (Far, Far);
            Assert.AreEqual(SanctuaryAction.Box, SanctuaryActions.Choose(Reach, near));
            near.Box = Far;
            Assert.AreEqual(SanctuaryAction.Forest, SanctuaryActions.Choose(Reach, near));
            near.Sign = Far;
            Assert.AreEqual(SanctuaryAction.Rosa, SanctuaryActions.Choose(Reach, near));
            near.Rosa = Far;
            Assert.AreEqual(SanctuaryAction.OldGate, SanctuaryActions.Choose(Reach, near));
            near.OldGate = 1.6f;
            Assert.AreEqual(SanctuaryAction.None, SanctuaryActions.Choose(Reach, near));
            Assert.AreEqual(SanctuaryAction.None, SanctuaryActions.Choose(Reach, Surroundings.Empty));
        }

        [Test]
        public void HoldTimer_CompletesOnceAndStartsOver()
        {
            var hold = new HoldTimer(1f);
            Assert.IsFalse(hold.Advance(true, 0.6f));
            Assert.AreEqual(0.6f, hold.Progress, 0.001f);
            Assert.IsTrue(hold.Advance(true, 0.6f));
            Assert.AreEqual(0f, hold.Progress);
        }

        [Test]
        public void HoldTimer_ReleasedEarly_StartsOver()
        {
            var hold = new HoldTimer(1f);
            hold.Advance(true, 0.9f);
            hold.Advance(false, 0.1f);
            Assert.IsFalse(hold.Advance(true, 0.9f));
            hold.Reset();
            Assert.AreEqual(0f, hold.Progress);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new HoldTimer(0f));
        }

        [Test]
        public void Forage_ShowsWhatTheZoneHas()
        {
            var zone = FullZone();
            var layout = new ForageLayout(Forest(), zone, 1);
            foreach (var kind in new[] { Forage.Berry, Forage.Herb, Forage.Branch, Forage.Stone })
                Assert.AreEqual(zone.Available(kind), layout.Spots.Count(s => s.Forage == kind && s.IsReady), kind.ToString());
        }

        [Test]
        public void Forage_GatherEmptiesTheSpotAndFillsTheBackpack()
        {
            var layout = new ForageLayout(Forest(), FullZone(), 1);
            var backpack = new Backpack();
            var spot = layout.Spots.First(s => s.IsReady && s.Forage == Forage.Berry);
            Assert.AreSame(spot, layout.Nearest(spot.Position, 0.1f));
            Assert.IsTrue(layout.Gather(spot, backpack));
            Assert.AreEqual(1, backpack.Count(Forage.Berry));
            Assert.IsNull(layout.Nearest(spot.Position, 0.1f));
            Assert.IsFalse(layout.Gather(spot, backpack), "Ya estaba vacío");
        }

        [Test]
        public void Forage_ComingBackTheSameDay_KeepsTheSamePlacesEmpty()
        {
            var zone = FullZone();
            var layout = new ForageLayout(Forest(), zone, 1);
            foreach (var kind in new[] { Forage.Branch, Forage.Berry })
                Assert.IsTrue(layout.Gather(layout.Spots.Last(s => s.IsReady && s.Forage == kind), new Backpack()));
            var left = layout.Spots.Where(s => s.IsReady).Select(s => s.Position).ToList();
            CollectionAssert.AreEquivalent(left, new ForageLayout(Forest(), zone, 1).Spots.Where(s => s.IsReady).Select(s => s.Position));
            // Y las bayas del arbusto del parque salen del mismo total.
            zone.Gather(Forage.Berry, new Backpack());
            Assert.AreEqual(zone.Available(Forage.Berry), new ForageLayout(Forest(), zone, 1).Spots.Count(s => s.IsReady && s.Forage == Forage.Berry));
            zone.Replenish(new EconomySettings());
            Assert.IsEmpty(zone.Taken, "En la mañana vuelve a crecer todo");
        }

        [Test]
        public void Forage_AnotherDay_GrowsInOtherPlaces()
        {
            var layout = new ForageLayout(Forest(), FullZone(), 1);
            var before = layout.Spots.Where(s => s.IsReady).Select(s => s.Position).ToList();
            layout.Refill(2);
            CollectionAssert.AreNotEquivalent(before, layout.Spots.Where(s => s.IsReady).Select(s => s.Position));
        }

        [Test]
        public void DailyCells_AreDifferentEachDayAndFromEachOther()
        {
            var map = Forest();
            for (var day = 1; day <= 28; day++)
            {
                Assert.AreNotEqual(map.DailyCell(day, 0), map.DailyCell(day, 1), $"Día {day}");
                Assert.AreNotEqual(map.DailyCell(day, 0), map.DailyCell(day + 1, 0), $"Día {day}");
            }
        }

        [Test]
        public void PickName_SkipsTheUsedOnesAndThenAddsANumber()
        {
            Assert.AreEqual("Lila", RescueTexts.PickName("Lila, Nube", System.Array.Empty<string>(), 0));
            Assert.AreEqual("Nube", RescueTexts.PickName("Lila, Nube", new[] { "Lila" }, 0));
            Assert.AreEqual("Lila 2", RescueTexts.PickName("Lila, Nube", new[] { "Lila", "Nube" }, 0));
            Assert.Throws<System.ArgumentException>(() => RescueTexts.PickName(" , ", System.Array.Empty<string>(), 0));
        }

        [Test]
        public void Cells_GoToTheWorldAndBack()
        {
            Assert.AreEqual(new Vector2Int(3, -1), Cells.At(new Vector2(3.9f, -0.1f)));
            Assert.AreEqual(new Vector2Int(3, 4), Cells.At(Cells.Center(3, 4)));
        }

        [Test]
        public void Grid_ClampsToTheOpenLandAndFindsTheEnclosure()
        {
            var grid = new ParkGrid(20, 12);
            var pen = grid.Place(new ItemDefinition("RecintoPequeno", 150, 0f, 3, 3, ItemKind.Enclosure, capacity: 3), 5, 5, 0);
            Assert.AreEqual(new Vector2(19.5f, -3f), grid.ClampToOpenLand(new Vector2(50f, -3f)), "El patio se camina");
            Assert.AreEqual(new Vector2(0.5f, 0.5f - ParkGrid.YardDepth), grid.ClampToOpenLand(new Vector2(-2f, -9f)));
            Assert.AreEqual(pen.Id, grid.EnclosureAt(new Vector2(6.5f, 6.5f)));
            Assert.AreEqual(0, grid.EnclosureAt(new Vector2(-1f, 0f)));
        }
    }
}
