using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Game;
using RescueRanch.Sanctuary;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RescueRanch.Tests
{
    /// Los 3 primeros días con las escenas del juego: cada mañana al bosque por un animal, su recinto, cuidarlo, dormir, el recuento y
    /// seguir. Con una captura de cada momento en PC y en móvil (Logs/capturas/tres_dias/).
    [Category("Capturas")]
    public class ThreeDaysTests
    {
        private const string Task = "tres_dias";
        private const int Days = 3;
        private const float CareAmount = 40f;

        private string _savePath;

        [SetUp]
        public void SetUp() => _savePath = Path.Combine(Application.temporaryCachePath, $"tres-dias-{Guid.NewGuid():N}.json");

        [TearDown]
        public void TearDown()
        {
            if (GameRoot.Instance != null) Object.DestroyImmediate(GameRoot.Instance.gameObject);
            if (File.Exists(_savePath)) File.Delete(_savePath);
        }

        private static SanctuarySession Session => GameRoot.Instance.Session;

        [UnityTest]
        public IEnumerator NewGame_ThreeDays_RescuesCaresSleepsAndContinues()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Boot.unity");
            yield return GameFlowTests.WaitForScene(GameRoot.MenuScene);
            GameRoot.Instance.SavePath = _savePath;
            GameRoot.Instance.NewGame();
            yield return GameFlowTests.SkipPrologue();
            for (var day = 1; day <= Days; day++) yield return PlayDay(day);

            Assert.AreEqual(Days, Session.Animals.Count, "Un animal por día");
            Assert.IsTrue(Session.Animals.All(a => a.enclosureId != 0 && !a.isSick), "Todos en su recinto y sanos");
            var (coins, names) = (Session.Wallet.Coins, Session.Animals.Select(a => a.name).ToList());
            Object.FindAnyObjectByType<SanctuaryController>().BackToMenu();
            yield return GameFlowTests.WaitForScene(GameRoot.MenuScene);
            GameRoot.Instance.Continue();
            yield return GameFlowTests.WaitForScene(GameRoot.SanctuaryScene);
            Assert.AreEqual((Days + 1, coins), (Session.Clock.Day, Session.Wallet.Coins), "Continuar sigue donde quedó");
            CollectionAssert.AreEqual(names, Session.Animals.Select(a => a.name));
        }

        private static IEnumerator PlayDay(int day)
        {
            Assert.AreEqual(day, Session.Clock.Day);
            yield return CloseDialogs();
            GameRoot.Instance.EnterForest();
            yield return GameFlowTests.WaitForScene(GameRoot.ForestScene);
            var site = Session.Rescues.In(Zone.Forest).First(s => !s.done && (day > 1 || s.mission == 1));
            while (!site.done) Session.Rescues.Work(site);
            var animal = Session.Rescues.Boxed;
            Assert.IsNotNull(animal);
            if (string.IsNullOrEmpty(animal.name)) animal.name = $"Rescate {day}";
            yield return CloseDialogs();

            GameRoot.Instance.EnterSanctuary();
            yield return GameFlowTests.WaitForScene(GameRoot.SanctuaryScene);
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            yield return CloseDialogs();
            if (animal.enclosureId == 0)
            {
                // Sin lugar para esa especie: se construye uno y se lo lleva desde la caja.
                var item = Session.Content.Item(EnclosureRules.SmallestItem(Session.Content.Species(animal.speciesId).MinEnclosure));
                Assert.AreEqual(EditError.None, Session.Editor.Place(item, 3 + day * 5, 4), item.Id);
                scene.Gate.House();
            }

            Assert.AreNotEqual(0, animal.enclosureId, $"Día {day}: {animal.speciesId} llega a su recinto");
            yield return CloseDialogs();
            foreach (var resident in Session.Animals)
                for (var i = 0; i < 6; i++) Session.Care.Give(resident, CareAmount);
            scene.CareFor(animal);
            var pen = Session.Grid.GetPlacement(animal.enclosureId);
            Object.FindAnyObjectByType<PlayerMover>().transform.position = new Vector3(pen.X + pen.Item.Width / 2f, pen.Y - 1f);
            yield return new WaitForSeconds(0.3f);
            yield return CloseDialogs();
            yield return Captures.Take(Task, $"dia_{day}_parque");

            Session.Tick(Session.Clock.SecondsUntil(Session.Content.Economy.sleepFromHour));
            yield return CloseDialogs();
            Assert.AreEqual(SleepResult.Slept, scene.Sleep());
            yield return new WaitForSeconds(SummaryView.EntrySeconds + 0.3f);
            Assert.GreaterOrEqual(Session.Wallet.Coins, 0);
            Assert.Greater(Session.LastDay.Visitors, 0, $"Día {day}: vino gente");
            yield return Captures.Take(Task, $"dia_{day}_recuento");
            Session.CloseSummary();
            yield return null;
        }

        // Rosa habla cuando pasa algo: se salta todo lo que quede por decir ahora.
        private static IEnumerator CloseDialogs()
        {
            for (var i = 0; i < 3; i++)
            {
                yield return null;
                var dialog = Object.FindAnyObjectByType<DialogPlayer>();
                if (dialog.IsOpen) dialog.Skip();
            }
        }
    }
}
