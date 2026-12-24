using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.Exploration;
using RescueRanch.Sanctuary;
using RescueRanch.View;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// El mapa del bosque: se lee bien, se llega a todo y nadie atraviesa los árboles.
    public class ZoneMapTests
    {
        private static ZoneMap Forest() => ZoneMap.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "_Proyecto", "Datos", "Mapas", "Bosque.txt")));

        private static HashSet<Vector2Int> Reachable(ZoneMap map, bool passageOpen)
        {
            var seen = new HashSet<Vector2Int> { map.Cells(ZoneMap.Entrance)[0] };
            var queue = new Queue<Vector2Int>(seen);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (map.IsWalkable(cell.x + step.x, cell.y + step.y, passageOpen) && seen.Add(cell + step)) queue.Enqueue(cell + step);
            }

            return seen;
        }

        [Test]
        public void Forest_EverythingIsReachable()
        {
            var map = Forest();
            var reachable = Reachable(map, false);
            foreach (var kind in new[] { ZoneMap.Berry, ZoneMap.Herb, ZoneMap.Branch, ZoneMap.Stone, ZoneMap.Daily, '1', '2' })
                CollectionAssert.IsSubsetOf(map.Cells(kind), reachable, $"No se llega a {kind}");
        }

        [Test]
        public void Forest_TheLitterAroundAnAnimalFallsOnOpenGround()
        {
            // Si cayera dentro del bosque cerrado, un matorral la taparía.
            var map = Forest();
            foreach (var cell in map.Cells(ZoneMap.Daily).Append(map.MissionCell(2)))
                foreach (var offset in RescueSiteView.Around)
                {
                    var spot = Cells.At(new Vector2(cell.x + 0.5f, cell.y + 0.2f) + offset);
                    Assert.AreNotEqual(ZoneMap.Tree, map[spot.x, spot.y], $"Rescate en {cell}, pieza en {spot}");
                }
        }

        [Test]
        public void Forest_NoRescueWaitsNextToForage()
        {
            // El botón hace una sola cosa: al lado de un rescate no se podría recoger.
            var map = Forest();
            foreach (var cell in map.Cells(ZoneMap.Daily).Append(map.MissionCell(2)))
                foreach (var forage in "bhlp".SelectMany(c => map.Cells(c)))
                    Assert.GreaterOrEqual(Vector2.Distance(cell, forage), 2f, $"Rescate en {cell}, recolección en {forage}");
        }

        [Test]
        public void Forest_TheGreenhouseOpensWhenTheFallenTreeIsCleared()
        {
            var map = Forest();
            var greenhouse = map.Cells('3').Single();
            Assert.IsFalse(Reachable(map, false).Contains(greenhouse));
            Assert.IsTrue(Reachable(map, true).Contains(greenhouse));
        }

        [Test]
        public void Forest_HasRoomForWhatGrowsEachMorning()
        {
            var (map, s) = (Forest(), new EconomySettings());
            Assert.GreaterOrEqual(map.Cells(ZoneMap.Berry).Count, s.forestBerries);
            Assert.GreaterOrEqual(map.Cells(ZoneMap.Herb).Count, s.forestHerbs);
            Assert.GreaterOrEqual(map.Cells(ZoneMap.Branch).Count, s.forestBranches);
            Assert.GreaterOrEqual(map.Cells(ZoneMap.Stone).Count, s.forestStones);
            Assert.GreaterOrEqual(map.Cells(ZoneMap.Daily).Count, 2, "Un lugar para cada rescate del día");
        }

        [Test]
        public void Slide_AgainstATree_FollowsTheEdge()
        {
            var map = ZoneMap.Parse("...\n.#.\nI..");
            Assert.AreEqual(new Vector2(0.5f, 1.6f), map.Slide(new Vector2(0.5f, 1.5f), new Vector2(0.9f, 1.6f), false));
            Assert.AreEqual(new Vector2(0.5f, 0.5f), map.Slide(new Vector2(0.5f, 0.5f), new Vector2(0.1f, -0.2f), false), "No sale del mapa");
        }

        [Test]
        public void Pond_IsCrossedOnlyWhenFrozen()
        {
            var map = ZoneMap.Parse("I~.");
            Assert.IsFalse(map.IsWalkable(1, 0, false));
            map.Frozen = true;
            Assert.IsTrue(map.IsWalkable(1, 0, false));
        }

        [TestCase("")]
        [TestCase("..\nI")]
        [TestCase("..\n..")]
        public void Parse_BrokenMap_Throws(string text) => Assert.Throws<FormatException>(() => ZoneMap.Parse(text));
    }
}
