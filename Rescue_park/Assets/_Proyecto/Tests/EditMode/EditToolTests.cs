using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.EditorTools;
using RescueRanch.Game;
using RescueRanch.Missions;
using RescueRanch.Neighbors;
using RescueRanch.Sanctuary;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RescueRanch.Tests
{
    /// Lo que el jugador tiene en la mano en el modo edición: elegir, pintar, mover, quitar y deshacer.
    public class EditToolTests
    {
        private static readonly Vector2Int Free = new Vector2Int(12, 6);

        private Dictionary<string, SpeciesData> _species;
        private List<MissionData> _missions;
        private List<NeighborData> _neighbors;
        private SanctuarySession _session;
        private EditTool _tool;

        [SetUp]
        public void SetUp()
        {
            _species = TestData.AllSpecies();
            _missions = MissionData.CreateDefaults();
            _neighbors = NeighborData.CreateDefaults();
            var catalog = SceneParts.Catalog();
            var content = new GameContent(catalog.Items.Select(i => i.Definition), _species.Values, new AnimalSettings(), new EconomySettings(), TestData.Levels, _missions, _neighbors);
            _session = SanctuarySession.NewGame(content, new NewGameOptions());
            _tool = new EditTool(_session, catalog.ForSale);
            _tool.Begin(Free);
        }

        [TearDown]
        public void TearDown()
        {
            TestData.DestroySpecies(_species);
            foreach (var mission in _missions) Object.DestroyImmediate(mission);
            foreach (var neighbor in _neighbors) Object.DestroyImmediate(neighbor);
        }

        private string At(int x, int y) => _session.Grid.GetPlacementAt(x, y)?.Item.Id;

        [Test]
        public void Happened_EachActionTellsOnce()
        {
            var heard = new List<EditFeedback>();
            _tool.Happened += heard.Add;
            _tool.Undo();
            CollectionAssert.IsEmpty(heard, "Sin nada que deshacer no suena");
            _tool.Select("CaminoDeTierra");
            _tool.Press();
            _tool.Release();
            _tool.Press();
            _tool.Release();
            _tool.TakeOrDrop();
            _tool.MoveTo(Free + Vector2Int.right);
            _tool.TakeOrDrop();
            _tool.Remove();
            _tool.Undo();
            CollectionAssert.AreEqual(new[]
            {
                EditFeedback.Placed, EditFeedback.Rejected, EditFeedback.Taken, EditFeedback.Placed, EditFeedback.Removed, EditFeedback.Undone
            }, heard);
        }

        [Test]
        public void Press_PlacesTheSelectedItemAndCharges()
        {
            var coins = _session.Wallet.Coins;
            _tool.Select("Arbusto");
            _tool.Press();
            Assert.AreEqual("Arbusto", At(Free.x, Free.y));
            Assert.AreEqual(coins - _tool.Selected.Cost, _session.Wallet.Coins);
        }

        [Test]
        public void Hold_PaintsPathsCellByCellUntilReleased()
        {
            _tool.Select("CaminoDeTierra");
            _tool.Press();
            _tool.Step(Vector2Int.right);
            _tool.Hold();
            _tool.Release();
            _tool.Step(Vector2Int.right);
            _tool.Hold();
            Assert.AreEqual("CaminoDeTierra", At(Free.x + 1, Free.y));
            Assert.IsNull(At(Free.x + 2, Free.y), "Soltó antes de llegar");
        }

        [Test]
        public void Hold_DoesNotRepeatObjectsThatAreNotPainted()
        {
            _tool.Select("Arbusto");
            _tool.Press();
            _tool.Step(Vector2Int.right);
            _tool.Hold();
            Assert.IsNull(At(Free.x + 1, Free.y));
        }

        [Test]
        public void Hold_AfterDroppingSomething_PaintsNothing()
        {
            _tool.Select("Arbusto");
            _tool.Press();
            _tool.Release();
            _tool.Select("CaminoDeTierra");
            _tool.TakeOrDrop();
            _tool.Step(Vector2Int.right);
            _tool.Press();
            Assert.IsNull(_tool.Carrying);
            _tool.Step(Vector2Int.right);
            _tool.Hold();
            Assert.IsNull(At(Free.x + 2, Free.y));
        }

        [Test]
        public void TakeOrDrop_MovesTheObjectWithoutCharging()
        {
            _tool.Select("Arbusto");
            _tool.Press();
            var coins = _session.Wallet.Coins;
            _tool.TakeOrDrop();
            Assert.AreEqual("Arbusto", _tool.InHand.Id);
            _tool.Step(new Vector2Int(2, 1));
            _tool.TakeOrDrop();
            Assert.IsNull(_tool.Carrying);
            Assert.AreEqual("Arbusto", At(Free.x + 2, Free.y + 1));
            Assert.AreEqual(coins, _session.Wallet.Coins);
        }

        [Test]
        public void Drop_WhereItDoesNotFit_KeepsCarrying()
        {
            _tool.Select("Arbusto");
            _tool.Press();
            _tool.TakeOrDrop();
            _tool.MoveTo(Vector2Int.zero);
            _tool.Press();
            Assert.AreEqual(EditError.Occupied, _tool.LastResult);
            Assert.IsNotNull(_tool.Carrying);
        }

        [Test]
        public void LastResult_IsForgottenWhenTheCursorMoves()
        {
            _tool.Select("Arbusto");
            _tool.MoveTo(Vector2Int.zero);
            _tool.Press();
            Assert.AreNotEqual(EditError.None, _tool.LastResult);
            _tool.MoveTo(Vector2Int.zero);
            Assert.AreNotEqual(EditError.None, _tool.LastResult, "Quieto en la misma casilla, el motivo se sigue leyendo");
            _tool.Step(Vector2Int.up);
            Assert.AreEqual(EditError.None, _tool.LastResult);
        }

        [Test]
        public void Undo_FirstLetsGo_AndThenRestoresTheCoins()
        {
            var coins = _session.Wallet.Coins;
            _tool.Select("Arbusto");
            _tool.Press();
            _tool.TakeOrDrop();
            _tool.Undo();
            Assert.IsNull(_tool.Carrying);
            Assert.AreEqual("Arbusto", At(Free.x, Free.y), "Arrepentirse de mover no quita nada");
            _tool.Undo();
            Assert.IsNull(At(Free.x, Free.y));
            Assert.AreEqual(coins, _session.Wallet.Coins);
        }

        [Test]
        public void Remove_TakesTheObjectUnderTheCursor()
        {
            _tool.Select("Arbusto");
            _tool.Press();
            _tool.Remove();
            Assert.IsNull(At(Free.x, Free.y));
        }

        [Test]
        public void End_MakesTheChangesFinal()
        {
            _tool.Select("Arbusto");
            _tool.Press();
            _tool.End();
            Assert.IsFalse(_session.Editor.CanUndo);
        }

        [Test]
        public void SelectNext_SkipsWhatIsStillLocked()
        {
            var seen = new HashSet<string>();
            for (var i = 0; i < 80; i++)
            {
                _tool.SelectNext(1);
                Assert.IsTrue(_tool.IsUnlocked(_tool.Selected), _tool.Selected.Id);
                seen.Add(_tool.Selected.Id);
            }

            Assert.Greater(seen.Count, 5);
            var first = _tool.SelectedIndex;
            _tool.SelectNext(1);
            _tool.SelectNext(-1);
            Assert.AreEqual(first, _tool.SelectedIndex);
        }

        [Test]
        public void Select_UnknownItem_Throws() => Assert.Throws<ArgumentException>(() => _tool.Select("Dragon"));

        [Test]
        public void Step_StaysInsideTheGrid()
        {
            _tool.MoveTo(Vector2Int.zero);
            _tool.Step(new Vector2Int(-1, -1));
            Assert.AreEqual(Vector2Int.zero, _tool.Cursor);
        }

        [Test]
        public void RefreshPreview_OnlyWhenSomethingChanged()
        {
            _tool.Select("Arbusto");
            Assert.IsTrue(_tool.RefreshPreview());
            Assert.AreEqual(EditError.None, _tool.PreviewResult);
            Assert.IsFalse(_tool.RefreshPreview());
            _tool.ParkChanged();
            Assert.IsTrue(_tool.RefreshPreview());
            _tool.MoveTo(Vector2Int.zero);
            Assert.IsTrue(_tool.RefreshPreview());
            Assert.AreEqual(EditError.Occupied, _tool.PreviewResult);
        }
    }
}
