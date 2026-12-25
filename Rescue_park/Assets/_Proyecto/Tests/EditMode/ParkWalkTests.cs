using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Por dónde camina el jugador en el parque: nada de lo construido se atraviesa y a los recintos se entra por su puerta.
    public class ParkWalkTests
    {
        private const float Step = 0.1f;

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

        // Camina en línea recta, paso a paso, como con el joystick apretado.
        private Vector2 Walk(Vector2 from, Vector2 direction, float distance)
        {
            for (var done = 0f; done < distance; done += Step) from = _walk.Slide(from, from + direction * Step, false);
            return from;
        }

        [Test]
        public void Slide_AgainstAnEnclosure_StopsAtItsFenceOnEverySide()
        {
            // Sin caminos, la puerta queda abajo al centro: se prueba por otra columna.
            _grid.Place(_catalog["RecintoPequeno"], 5, 5, 0);
            Assert.Less(Walk(new Vector2(3f, 6.5f), Vector2.right, 6f).x, 5f, "Desde la izquierda");
            Assert.Greater(Walk(new Vector2(10f, 6.5f), Vector2.left, 6f).x, 8f, "Desde la derecha");
            Assert.Less(Walk(new Vector2(5.5f, 3f), Vector2.up, 6f).y, 5f, "Desde abajo");
            Assert.GreaterOrEqual(Walk(new Vector2(6.5f, 10f), Vector2.down, 6f).y, 8f, "Desde arriba");
        }

        [Test]
        public void Slide_InsideAnEnclosure_OnlyTheGateLetsOut()
        {
            _grid.Place(_catalog["RecintoPequeno"], 5, 5, 0);
            var inside = new Vector2(6.5f, 6.5f);
            Assert.Less(Walk(inside, Vector2.right, 6f).x, 8f);
            Assert.Greater(Walk(inside, Vector2.left, 6f).x, 5f);
            Assert.Less(Walk(inside, Vector2.up, 6f).y, 8f);
            Assert.Less(Walk(inside, Vector2.down, 4f).y, 4f, "Por la puerta, abajo al centro, sí se sale");
        }

        [Test]
        public void Slide_StandingInTheGate_DoesNotSlipAlongTheFence()
        {
            _grid.Place(_catalog["RecintoPequeno"], 5, 5, 0);
            _grid.Place(_catalog["CaminoDeTierra"], 4, 6, 0);
            var inTheGate = Walk(new Vector2(4.5f, 6.5f), Vector2.right, 0.5f);
            Assert.AreEqual(5f, inTheGate.x, 0.01f, "Un pie a cada lado de la puerta");
            Assert.Less(Walk(inTheGate, Vector2.up, 3f).y, 7f);
            Assert.GreaterOrEqual(Walk(inTheGate, Vector2.down, 3f).y, 6f);
        }

        [Test]
        public void Slide_BetweenTwoEnclosures_NeitherLetsThrough()
        {
            _grid.Place(_catalog["RecintoPequeno"], 5, 5, 0);
            _grid.Place(_catalog["RecintoPequeno"], 8, 5, 0);
            Assert.Less(Walk(new Vector2(6.5f, 6.5f), Vector2.right, 6f).x, 8f);
        }

        [Test]
        public void Slide_EveryCatalogObject_IsSolidUnlessItIsWalkedOn()
        {
            foreach (var item in _catalog.Values.Where(i => i.Kind == ItemKind.Object && i.Id != EntranceRules.DecoratedEntranceItem))
            {
                var placed = _grid.Place(item, 8, 8, 0);
                var end = Walk(new Vector2(6f, 8.5f), Vector2.right, 8f).x;
                if (item.CountsAsPath || ParkWalk.IsWalkedOver(item)) Assert.Greater(end, 13f, item.Id);
                else Assert.Less(end, 8f, item.Id);
                _grid.Remove(placed.Id, false);
            }
        }

        [Test]
        public void Slide_TheDecoratedEntrance_IsWalkedThrough()
        {
            _grid.Place(_catalog[EntranceRules.DecoratedEntranceItem], 0, 0, 0);
            Assert.Greater(Walk(new Vector2(1f, -1f), Vector2.up, 5f).y, 3f);
        }

        [Test]
        public void Slide_Water_StopsUnlessThereIsABridgeOrIce()
        {
            for (var y = 0; y < 20; y++) _grid.Place(_catalog["Arroyo"], 8, y, 0);
            Assert.Less(Walk(new Vector2(6f, 8.5f), Vector2.right, 6f).x, 8f);
            Assert.Greater(_walk.Slide(new Vector2(7.7f, 8.5f), new Vector2(8f, 8.5f), true).x, 7.9f, "El hielo se camina");
            _grid.Place(_catalog["PuenteDeMadera"], 8, 8, 0);
            Assert.Greater(Walk(new Vector2(6f, 8.5f), Vector2.right, 6f).x, 11f, "Por el puente");
        }

        [Test]
        public void Slide_AgainstAWall_KeepsGoingSideways()
        {
            _grid.Place(_catalog["ClinicaVeterinaria"], 8, 8, 0);
            var end = Walk(new Vector2(7f, 8.2f), new Vector2(1f, 1f), 2f);
            Assert.Less(end.x, 8f);
            Assert.Greater(end.y, 9.5f);
        }

        [Test]
        public void Slide_AHugeStep_DoesNotJumpOverTheFence()
        {
            _grid.Place(_catalog["RecintoPequeno"], 5, 5, 0);
            Assert.Less(_walk.Slide(new Vector2(4f, 6.5f), new Vector2(12f, 6.5f), false).x, 5f, "Un cuadro muy largo");
        }

        [Test]
        public void Slide_StuckUnderSomethingJustBuilt_WalksOut()
        {
            _grid.Place(_catalog["ClinicaVeterinaria"], 8, 8, 0);
            Assert.Less(Walk(new Vector2(9.5f, 9.5f), Vector2.left, 4f).x, 7f);
        }

        [Test]
        public void Slide_OnAPondThatThawed_WalksOutButNotOverTheFence()
        {
            _grid.Place(_catalog["RecintoPequeno"], 5, 5, 0);
            _grid.Place(_catalog["Estanque"], 7, 6, 0);
            var onTheWater = new Vector2(7.5f, 6.5f);
            Assert.Less(Walk(onTheWater, Vector2.right, 4f).x, 8f, "La cerca lo detiene");
            Assert.Less(Walk(onTheWater, Vector2.left, 1.5f).x, 6.5f, "Hacia el pasto sale");
        }

        [Test]
        public void Slide_FenceBuiltBetweenTheFeet_LetsOut()
        {
            _grid.Place(_catalog["RecintoPequeno"], 5, 5, 0);
            Assert.Less(Walk(new Vector2(5f, 7.5f), Vector2.left, 2f).x, 4f);
        }

        [Test]
        public void Slide_ObstacleInTheYard_IsSolid()
        {
            _walk.SetObstacles(new[] { new Rect(5f, -3f, 2f, 0.5f) });
            Assert.Less(Walk(new Vector2(3f, -2.8f), Vector2.right, 6f).x, 5f);
            Assert.Greater(Walk(new Vector2(3f, -1.5f), Vector2.right, 6f).x, 8f, "Por detrás se pasa");
        }

        [Test]
        public void Slide_AtTheEdge_StaysOnTheOpenLand()
        {
            _grid.SetOpenArea(10, 10);
            Assert.AreEqual(9.5f, Walk(new Vector2(8f, 3f), Vector2.right, 6f).x, 0.01f);
            Assert.AreEqual(0.5f - ParkGrid.YardDepth, Walk(new Vector2(3f, 1f), Vector2.down, 9f).y, 0.01f);
        }

        [Test]
        public void Gate_WithTheFeederBehindThePath_MovesToAFreeCell()
        {
            var enclosure = _grid.Place(_catalog["RecintoPequeno"], 5, 5, 0);
            for (var x = 5; x < 8; x++) _grid.Place(_catalog["CaminoDeTierra"], x, 4, 0);
            Assert.AreEqual(5, EnclosureFence.Gate(_grid, enclosure).From.x);
            _grid.Place(_catalog["Comedero"], 5, 5, 0);
            var gate = EnclosureFence.Gate(_grid, enclosure);
            Assert.AreEqual(6, gate.From.x, "La casilla de al lado también da al camino");
            Assert.Greater(Walk(new Vector2(6.5f, 3f), Vector2.up, 3f).y, 5.5f, "Y se entra");
        }

        [Test]
        public void Gate_WhenEveryPathSideIsBlockedInside_OpensOnAnotherSide()
        {
            var enclosure = _grid.Place(_catalog["RecintoPequeno"], 5, 5, 0);
            _grid.Place(_catalog["CaminoDeTierra"], 5, 4, 0);
            _grid.Place(_catalog["Comedero"], 5, 5, 0);
            var gate = EnclosureFence.Gate(_grid, enclosure);
            Assert.AreEqual(new Vector2(6.5f, 5f), gate.Center, "Abajo al centro, que está libre");
        }
    }
}
