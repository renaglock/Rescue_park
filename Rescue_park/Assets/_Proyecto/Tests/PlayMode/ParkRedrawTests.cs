using System.Collections;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.Game;
using RescueRanch.Sanctuary;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.TestTools;

namespace RescueRanch.Tests
{
    /// Lo que cambia de dibujo por lo que tiene al lado: los setos que se unen y la puerta del recinto, que mira al camino.
    public class ParkRedrawTests
    {
        private SanctuaryController _scene;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/PruebaDiaUno.unity");
            yield return null;
            _scene = Object.FindAnyObjectByType<SanctuaryController>();
            _scene.Session.Wallet.Add(20000);
        }

        [UnityTest]
        public IEnumerator Hedge_PlaceMoveUndoAndRemoveTheNeighbor_JoinsAndSeparates()
        {
            var first = Place("Seto", 8, 5);
            Assert.AreEqual(Hedge(0), SpriteOf(first), "Solo");
            var second = Place("Seto", 9, 5);
            yield return null;
            Assert.AreEqual(Hedge(EnclosureFence.East), SpriteOf(first), "Con uno al este");
            Assert.AreEqual(Hedge(EnclosureFence.West), SpriteOf(second));
            Assert.AreEqual(EditError.None, _scene.Session.Editor.Move(second, 8, 6));
            yield return null;
            Assert.AreEqual(Hedge(EnclosureFence.North), SpriteOf(first), "El otro pasó al norte");
            Assert.IsTrue(_scene.Session.Editor.Undo());
            yield return null;
            Assert.AreEqual(Hedge(EnclosureFence.East), SpriteOf(first), "Al deshacer vuelve al este");
            Assert.AreEqual(EditError.None, _scene.Session.Editor.Remove(second));
            yield return null;
            Assert.AreEqual(Hedge(0), SpriteOf(first), "Otra vez solo");
        }

        [UnityTest]
        public IEnumerator EnclosureWithHedges_Moved_KeepsThemJoined()
        {
            var enclosure = Place("RecintoPequeno", 8, 2);
            var left = Place("Seto", 8, 3);
            var right = Place("Seto", 9, 3);
            Assert.AreEqual(EditError.None, _scene.Session.Editor.Move(enclosure, 12, 5));
            yield return null;
            Assert.AreEqual(Hedge(EnclosureFence.East), SpriteOf(left));
            Assert.AreEqual(Hedge(EnclosureFence.West), SpriteOf(right));
        }

        [UnityTest]
        public IEnumerator Gate_FeederBehindIt_MovesAndUndoBringsItBack()
        {
            var enclosure = Place("RecintoPequeno", 8, 2);
            var before = GateOf(enclosure);
            Place("Comedero", 9, 2);
            yield return null;
            Assert.AreNotEqual(before, GateOf(enclosure), "No queda detrás del comedero");
            Assert.IsTrue(_scene.Session.Editor.Undo());
            yield return null;
            Assert.AreEqual(before, GateOf(enclosure));
        }

        [UnityTest]
        public IEnumerator Gate_PathPlacedAndRemovedNextToTheEnclosure_FollowsThePath()
        {
            var enclosure = Place("RecintoPequeno", 8, 2);
            var before = GateOf(enclosure);
            _scene.Session.Cleaning.SetPoops(enclosure, 2);
            var path = Place("CaminoDeTierra", 7, 3);
            yield return null;
            Assert.AreNotEqual(before, GateOf(enclosure), "La puerta mira al camino nuevo");
            Assert.AreEqual(2, Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Count(r => r.name == "Hez"), "Las heces siguen ahí");
            Assert.AreEqual(EditError.None, _scene.Session.Editor.Remove(path));
            yield return null;
            Assert.AreEqual(before, GateOf(enclosure), "Sin el camino vuelve abajo");
        }

        private int Place(string id, int x, int y)
        {
            Assert.AreEqual(EditError.None, _scene.Session.Editor.Place(_scene.Session.Content.Item(id), x, y), $"{id} en ({x}, {y})");
            return id == "RecintoPequeno" ? _scene.Session.Grid.GetCell(x, y).EnclosureId : _scene.Session.Grid.GetCell(x, y).PlacementId;
        }

        private static string Hedge(int mask) => $"seto_conexiones_{mask}";

        private string SpriteOf(int placementId) => View(placementId).GetComponentsInChildren<SpriteRenderer>().Single().sprite.name;

        private Vector3 GateOf(int placementId) =>
            View(placementId).GetComponentsInChildren<SpriteRenderer>().Single(r => r.name == "Puerta").transform.localPosition;

        private GameObject View(int placementId) => GameObject.Find($"{_scene.Session.Grid.GetPlacement(placementId).Item.Id} #{placementId}");
    }
}
