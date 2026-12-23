using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Game;
using RescueRanch.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RescueRanch.Tests
{
    /// El prólogo entre el menú y el Santuario: de principio a fin, con su música, y una captura por momento
    /// (Logs/capturas/prologo/).
    [Category("Capturas")]
    public class PrologueTests
    {
        private const string Task = "prologo";
        private string _savePath;

        [SetUp]
        public void SetUp() => _savePath = Path.Combine(Application.temporaryCachePath, $"prologo-{Guid.NewGuid():N}.json");

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            if (GameRoot.Instance != null) Object.DestroyImmediate(GameRoot.Instance.gameObject);
            if (File.Exists(_savePath)) File.Delete(_savePath);
        }

        [UnityTest]
        public IEnumerator Prologue_PlayedToTheEndAndCaptured()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Boot.unity");
            yield return GameFlowTests.WaitForScene(GameRoot.MenuScene);
            var root = GameRoot.Instance;
            root.SavePath = _savePath;
            root.NewGame();
            yield return GameFlowTests.WaitForScene(GameRoot.PrologueScene);
            // Las capturas gastan cuadros: con el tiempo fijo, cada una avanza la escena siempre lo mismo.
            Time.captureFramerate = 60;
            var player = Object.FindAnyObjectByType<PrologueController>().Player;
            Assert.AreEqual("aurora_prologo", root.Music.Manager.State.Scene);

            yield return Until(() => player.PanelTime >= 1f);
            yield return Captures.Take(Task, "1_camion");
            yield return Until(() => player.PanelTime >= 5f);
            yield return Captures.Take(Task, "1_camion_lejos");

            yield return Until(() => player.PanelIndex == 1 && player.VisibleLetters > 20);
            yield return Captures.Take(Task, "2_reja_escribiendo");
            yield return ReadLines(1);
            yield return Until(() => player.PanelIndex == 2 && player.PanelTime >= 1f);
            Assert.IsFalse(root.Music.Manager.State.Silent);
            yield return Captures.Take(Task, "3_candado_abierto");
            yield return Until(() => player.LineIndex == 0);
            Assert.IsTrue(root.Music.Manager.State.Silent, "Al cerrarse el candado se corta la música");
            yield return Until(() => root.Music.Manager.Playing == null);
            yield return ReadLines(2);
            yield return Until(() => player.PanelIndex == 3);
            yield return ReadLines(3);
            yield return Until(() => player.PanelIndex == 4 && player.PanelTime >= 1.2f);
            yield return Captures.Take(Task, "5_ocaso");
            yield return Until(() => player.PanelTime >= 4.5f);
            yield return Captures.Take(Task, "5_ocaso_final");
            yield return Until(() => player.PanelIndex == 5 && player.PanelTime >= 1f);
            yield return Captures.Take(Task, "6_despues");

            Time.captureFramerate = 0;
            yield return GameFlowTests.WaitForScene(GameRoot.SanctuaryScene);
            Assert.IsFalse(root.Music.Manager.State.Silent, "El parque trae su música");

            // Lee todos los globos de la imagen, con una captura de cada uno.
            IEnumerator ReadLines(int panel)
            {
                for (var line = 0; line < player.Panel.lines.Length; line++)
                {
                    var expected = line;
                    yield return Until(() => player.PanelIndex == panel && player.LineIndex == expected && player.VisibleLetters == player.Text.Length);
                    yield return Captures.Take(Task, $"{panel + 1}_globo_{line + 1}");
                    player.Advance();
                }
            }
        }

        // Los toques y las teclas de verdad: la escena abierta sola, sin GameRoot.
        [UnityTest]
        public IEnumerator TouchKeysAndButton_AdvanceAndSkip()
        {
            yield return OpenAlone();
            var player = Object.FindAnyObjectByType<PrologueController>().Player;
            var root = Object.FindAnyObjectByType<StoryDialogView>().GetComponent<UIDocument>().rootVisualElement;
            Click(root.Q("raiz"));
            yield return Until(() => player.PanelIndex == 1);
            Assert.Less(player.PanelTime, 1f, "Un toque pasa la imagen");
            // Con el mando y no con el teclado: sin foco en la Game view, como en modo batch, el teclado no llega al juego.
            var enabled = InputSystem.ListEnabledActions();
            Assert.IsTrue(enabled.Single(a => a.name == "Avanzar").bindings.Any(b => b.path == "<Keyboard>/space"));
            Assert.IsTrue(enabled.Single(a => a.name == "Saltar").bindings.Any(b => b.path == "<Keyboard>/escape"));
            var gamepad = InputSystem.AddDevice<Gamepad>();
            try
            {
                yield return Press(gamepad, GamepadButton.South);
                Assert.AreEqual(0, player.LineIndex, "A trae el primer globo");
                Click(root.Q<Label>("texto"));
                Assert.AreEqual(player.Text.Length, player.VisibleLetters, "Un toque en el globo lo completa");
                yield return Press(gamepad, GamepadButton.East);
                Assert.IsTrue(player.IsFinished, "B salta la escena");
            }
            finally
            {
                InputSystem.RemoveDevice(gamepad);
            }

            yield return OpenAlone();
            player = Object.FindAnyObjectByType<PrologueController>().Player;
            var skip = Object.FindAnyObjectByType<StoryDialogView>().GetComponent<UIDocument>().rootVisualElement.Q<Button>("saltar");
            Assert.IsFalse(skip.focusable, "Con foco, el mando lo pulsaría al avanzar");
            Click(skip);
            Assert.IsTrue(player.IsFinished, "El botón salta la escena");
        }

        private static IEnumerator OpenAlone()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Prologo.unity");
            yield return null;
        }

        private static void Click(VisualElement element)
        {
            // Un botón responde a su gesto completo; lo demás, al ClickEvent. NavigationSubmit es el gesto sin puntero.
            if (element is Button)
            {
                using var submit = NavigationSubmitEvent.GetPooled();
                submit.target = element;
                element.SendEvent(submit);
                return;
            }

            using var click = ClickEvent.GetPooled();
            click.target = element;
            element.SendEvent(click);
        }

        private static IEnumerator Press(Gamepad gamepad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(gamepad, new GamepadState(button));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator Skip_DuringTheFadeIn_StillReachesTheSanctuary()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Boot.unity");
            yield return GameFlowTests.WaitForScene(GameRoot.MenuScene);
            var root = GameRoot.Instance;
            root.SavePath = _savePath;
            root.NewGame();
            PrologueController prologue = null;
            yield return Until(() => (prologue = Object.FindAnyObjectByType<PrologueController>()) != null);
            Assert.IsTrue(root.IsLoading, "Todavía dura el fundido");
            prologue.Player.Skip();
            yield return GameFlowTests.WaitForScene(GameRoot.SanctuaryScene);
        }

        private static IEnumerator Until(Func<bool> done)
        {
            for (var start = Time.realtimeSinceStartup; !done();)
            {
                if (Time.realtimeSinceStartup - start > 60f) Assert.Fail("El prólogo no avanzó");
                yield return null;
            }
        }
    }
}
