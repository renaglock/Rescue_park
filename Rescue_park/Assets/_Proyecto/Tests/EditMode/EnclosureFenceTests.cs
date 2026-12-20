using System.Linq;
using NUnit.Framework;
using RescueRanch.Sanctuary;
using RescueRanch.View;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class EnclosureFenceTests
    {
        private ParkGrid _grid;
        private PlacedItem _enclosure;
        private ItemDefinition _path;

        [SetUp]
        public void SetUp()
        {
            var catalog = CatalogCsv.Parse(TestData.Read("catalogo.csv")).ToDictionary(i => i.Id);
            _grid = new ParkGrid(12, 12);
            _enclosure = _grid.Place(catalog["RecintoPequeno"], 4, 4, 0);
            _path = catalog["CaminoDeTierra"];
        }

        [Test]
        public void Posts_GoAroundTheEdgeOfTheEnclosure()
        {
            var gate = EnclosureFence.Gate(_grid, _enclosure);
            var posts = EnclosureFence.Posts(_enclosure, gate).ToList();
            // Un recinto de 3×3 tiene 4 postes por lado, con las esquinas compartidas: 12.
            Assert.AreEqual(12, posts.Count);
            Assert.AreEqual(EnclosureFence.North | EnclosureFence.East, posts.Single(p => p.point == new Vector2Int(4, 4)).mask, "Esquina de abajo a la izquierda");
            Assert.AreEqual(EnclosureFence.South | EnclosureFence.West, posts.Single(p => p.point == new Vector2Int(7, 7)).mask, "Esquina de arriba a la derecha");
        }

        [Test]
        public void Gate_FacesThePathAndItsPostsAreNotJoined()
        {
            _grid.Place(_path, 3, 5, 0);
            var gate = EnclosureFence.Gate(_grid, _enclosure);
            Assert.IsFalse(gate.Horizontal, "El camino llega por la izquierda");
            Assert.AreEqual(new Vector2(4f, 5.5f), gate.Center);
            var posts = EnclosureFence.Posts(_enclosure, gate).ToDictionary(p => p.point, p => p.mask);
            Assert.AreEqual(0, posts[new Vector2Int(4, 5)] & EnclosureFence.North);
            Assert.AreEqual(0, posts[new Vector2Int(4, 6)] & EnclosureFence.South);
        }

        [Test]
        public void Gate_WithoutAPath_IsAtTheBottomMiddle()
        {
            var gate = EnclosureFence.Gate(_grid, _enclosure);
            Assert.IsTrue(gate.Horizontal);
            Assert.AreEqual(new Vector2(5.5f, 4f), gate.Center);
        }
    }
}
