using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Rosa y los vecinos rodean lo construido.
    public class ParkRouteTests
    {
        private Dictionary<string, ItemDefinition> _catalog;
        private ParkGrid _grid;
        private ParkWalk _walk;

        [SetUp]
        public void SetUp()
        {
            _catalog = CatalogCsv.Parse(TestData.Read("catalogo.csv")).ToDictionary(i => i.Id);
            _grid = new ParkGrid(20, 20);
            _walk = new ParkWalk(_grid);
        }

        // Camina hasta llegar y revisa cada paso.
        private void WalkTo(RouteWalker walker, Vector2 goal)
        {
            for (var i = 0; i < 2000; i++)
            {
                walker.Step(goal, 0.05f);
                Assert.IsFalse(_walk.IsBlocked(walker.Position), $"Atraviesa algo en {walker.Position}");
                if (walker.HasArrived) return;
            }

            Assert.Fail("No llegó nunca");
        }

        [Test]
        public void Route_WithABuildingInTheWay_GoesAround()
        {
            _grid.Place(_catalog["TiendaDeSouvenirs"], 6, 4, 0);
            var walker = new RouteWalker(_walk);
            walker.Appear(new Vector2(4.5f, 5.5f), new Vector2(4.5f, 5.5f));
            var goal = new Vector2(12.2f, 5.7f);
            WalkTo(walker, goal);
            Assert.AreEqual(goal, walker.Position);
        }

        [Test]
        public void Route_AroundYardObstacles_AndThroughTheGate()
        {
            _walk.SetObstacles(new[] { new Rect(3f, -2.9f, 3f, 0.6f) });
            _grid.Place(_catalog["RecintoPequeno"], 5, 5, 0);
            var walker = new RouteWalker(_walk);
            walker.Appear(new Vector2(4.5f, -3.4f), new Vector2(4.5f, -3.4f));
            WalkTo(walker, new Vector2(5.5f, 7.5f));
            Assert.AreEqual(_grid.GetCell(5, 7).EnclosureId, _grid.EnclosureAt(walker.Position), "Entra por la puerta");
        }

        [Test]
        public void Route_ToAPlaceBuiltOver_StopsBesideIt()
        {
            var shop = _grid.Place(_catalog["TiendaDeSouvenirs"], 8, 8, 0);
            var walker = new RouteWalker(_walk);
            walker.Appear(new Vector2(2.5f, 9.5f), new Vector2(2.5f, 9.5f));
            WalkTo(walker, new Vector2(9.5f, 9.5f));
            Assert.LessOrEqual(Vector2.Distance(walker.Position, new Vector2(9.5f, 9.5f)), 2.1f);
            var there = new RouteWalker(_walk);
            there.Appear(new Vector2(2.5f, 9.5f), new Vector2(9.5f, 9.5f));
            Assert.IsFalse(_walk.IsBlocked(there.Position), "Tampoco aparece dentro");
            _grid.Remove(shop.Id);
            WalkTo(walker, new Vector2(9.5f, 9.5f));
            Assert.AreEqual(new Vector2(9.5f, 9.5f), walker.Position, "Si lo quitan, termina de llegar");
        }

        [TestCase("Arbol", 1)]
        [TestCase("Arbol", 2)]
        [TestCase("Arbol", 3)]
        [TestCase("ClinicaVeterinaria", 1)]
        public void Step_WhenSomethingWideIsBuiltOnTop_GetsOut(string item, int count)
        {
            var walker = new RouteWalker(_walk);
            var goal = new Vector2(8.5f, 8.5f);
            walker.Appear(goal, goal);
            var width = _catalog[item].Width;
            for (var i = 0; i < count; i++) _grid.Place(_catalog[item], 8 - width / 2 + i * width - count / 2, 8 - _catalog[item].Height / 2, 0);
            Assert.IsTrue(_walk.IsBlocked(walker.Position));
            for (var i = 0; i < 120; i++) walker.Step(goal, 0.05f);
            Assert.IsFalse(_walk.IsBlocked(walker.Position), $"Sigue adentro en {walker.Position}");
        }

        [Test]
        public void Step_WhenSomethingIsBuiltOnTheWayOrOnTop_FindsAnotherRoute()
        {
            var walker = new RouteWalker(_walk);
            walker.Appear(new Vector2(2.5f, 5.5f), new Vector2(2.5f, 5.5f));
            var goal = new Vector2(12.5f, 5.5f);
            walker.Step(goal, 2f);
            for (var y = 2; y < 9; y++) _grid.Place(_catalog["Seto"], 8, y, 0);
            WalkTo(walker, goal);
            Assert.AreEqual(goal, walker.Position);
            _grid.Place(_catalog["Arbol"], 12, 5, 0);
            for (var i = 0; i < 100; i++) walker.Step(goal, 0.05f);
            Assert.IsFalse(_walk.IsBlocked(walker.Position), "Sale de debajo de lo que le construyeron");
        }
    }
}
