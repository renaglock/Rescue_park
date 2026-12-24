using System.Collections;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Game;
using RescueRanch.Sanctuary;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RescueRanch.Tests
{
    /// El juego solo con el dedo: toques simulados en la pantalla, como los del teléfono.
    [Category("Capturas")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Lo cierra TearDown")]
    public class TouchPlayTests
    {
        private Touchscreen _screen;
        private InputWithoutFocus _anyFocus;
        private SanctuaryController _scene;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Prueba.unity");
            _anyFocus = new InputWithoutFocus();
            _screen = InputSystem.AddDevice<Touchscreen>();
            for (var i = 0; i < 5; i++) yield return null;
            _scene = Object.FindAnyObjectByType<SanctuaryController>();
            // El primer toque muestra los controles.
            yield return Finger(1, UnityEngine.InputSystem.TouchPhase.Began, new Vector2(Screen.width / 2f, Screen.height * 0.75f));
            yield return Finger(1, UnityEngine.InputSystem.TouchPhase.Ended, new Vector2(Screen.width / 2f, Screen.height * 0.75f));
            Assert.AreEqual(ControlScheme.Touch, ControlHints.Current);
            // Si tocó a un animal, su ficha se cierra.
            Object.FindAnyObjectByType<AnimalInspector>().Close();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            InputSystem.RemoveDevice(_screen);
            _anyFocus.Dispose();
            ControlHints.Current = ControlScheme.Keyboard;
        }

        // El toque llega al Input System y a la UI. En modo batch la ventana no tiene foco y UI Toolkit descarta los toques: se le entregan.
        private IEnumerator Finger(int id, UnityEngine.InputSystem.TouchPhase phase, Vector2 position)
        {
            InputSystem.QueueStateEvent(_screen, new TouchState { touchId = id, phase = phase, position = position });
            var panel = Element("joystick").panel;
            var point = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(position.x, Screen.height - position.y));
            var touch = new Touch { fingerId = id, position = point };
            var target = panel.GetCapturingElement(PointerId.touchPointerIdBase + id) as VisualElement ?? panel.Pick(point);
            if (target != null)
            {
                using EventBase pointer = phase switch
                {
                    UnityEngine.InputSystem.TouchPhase.Began => PointerDownEvent.GetPooled(touch),
                    UnityEngine.InputSystem.TouchPhase.Moved => PointerMoveEvent.GetPooled(touch),
                    _ => PointerUpEvent.GetPooled(touch)
                };
                pointer.target = target;
                target.SendEvent(pointer);
            }

            for (var i = 0; i < 3; i++) yield return null;
        }

        private static VisualElement Element(string name) =>
            Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None).Select(d => d.rootVisualElement.Q(name)).First(e => e != null);

        // El centro de ese elemento, en píxeles desde abajo.
        private static Vector2 At(string name)
        {
            var element = Element(name);
            var (point, panel) = (element.worldBound.center, element.panel.visualTree.layout.size);
            return new Vector2(point.x / panel.x * Screen.width, Screen.height - point.y / panel.y * Screen.height);
        }

        [UnityTest]
        public IEnumerator Joystick_Walks_AndStopsWhenReleased()
        {
            var player = Object.FindAnyObjectByType<PlayerMover>().transform;
            player.position = new Vector3(10f, 5f);
            var center = At("joystick");
            yield return Finger(2, UnityEngine.InputSystem.TouchPhase.Began, center);
            yield return Finger(2, UnityEngine.InputSystem.TouchPhase.Moved, center + Vector2.right * (Screen.width * 0.1f));
            yield return new WaitForSeconds(0.4f);
            Assert.Greater(player.position.x, 10.5f, "Camina a la derecha");
            Assert.AreEqual(5f, player.position.y, 0.05f);
            Assert.AreEqual(ControlScheme.Touch, ControlHints.Current, "El joystick no cuenta como mando");
            yield return Captures.Take("toque", "01_joystick");
            yield return Finger(2, UnityEngine.InputSystem.TouchPhase.Ended, center);
            var stopped = player.position;
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(stopped, player.position, "Al soltarlo se detiene");
        }

        [UnityTest]
        public IEnumerator ActionButton_CaresForTheAnimal()
        {
            var animal = _scene.Session.Animals.First(a => !a.isSick && a.speciesId == "PandaRojo");
            foreach (var other in _scene.Session.Animals.Where(a => a.enclosureId == animal.enclosureId)) (other.food, other.water, other.fun) = (100f, 100f, 100f);
            animal.food = 20f;
            Object.FindAnyObjectByType<PlayerMover>().transform.position = Object.FindAnyObjectByType<AnimalsView>().ViewOf(animal).transform.position;
            yield return null;
            yield return null;
            Assert.AreEqual(Texts.Get("boton_parque_Care_Food"), ((Label)Element("accion")).text);
            StringAssert.StartsWith("Toca para", Object.FindAnyObjectByType<HudView>().Prompt);
            yield return Finger(2, UnityEngine.InputSystem.TouchPhase.Began, At("accion"));
            yield return Finger(2, UnityEngine.InputSystem.TouchPhase.Ended, At("accion"));
            Assert.Greater(animal.food, 50f);
            Assert.IsFalse(Object.FindAnyObjectByType<AnimalInspector>().IsOpen, "El botón no abre la ficha del que está detrás");
        }

        [UnityTest]
        public IEnumerator Building_PointsWithAFinger_AndPaysOnlyOnConfirm()
        {
            var edit = Object.FindAnyObjectByType<EditModeController>();
            yield return Finger(2, UnityEngine.InputSystem.TouchPhase.Began, At("construir"));
            yield return Finger(2, UnityEngine.InputSystem.TouchPhase.Ended, At("construir"));
            Assert.IsTrue(edit.IsEditing);
            Object.FindAnyObjectByType<CameraFollow>().Focus = new Vector2(12f, 28f);
            edit.Tool.Select("Estatua");
            yield return new WaitForSecondsRealtime(1f);
            var wallet = _scene.Session.Wallet;
            var (coins, count) = (wallet.Coins, _scene.Session.Grid.Placements.Count());

            var cell = new Vector2Int(9, 29);
            var finger = (Vector2)Camera.main.WorldToScreenPoint(new Vector3(cell.x + 0.5f, cell.y + 0.5f - 1.5f));
            yield return Finger(3, UnityEngine.InputSystem.TouchPhase.Began, finger + Vector2.left * 60f);
            yield return Finger(3, UnityEngine.InputSystem.TouchPhase.Moved, finger);
            yield return Finger(3, UnityEngine.InputSystem.TouchPhase.Ended, finger);
            Assert.AreEqual(cell, edit.Tool.Cursor, "Apunta un poco arriba del dedo, y se queda ahí al soltar");
            Assert.AreEqual((coins, count), (wallet.Coins, _scene.Session.Grid.Placements.Count()), "Arrastrar no cobra");
            yield return Captures.Take("toque", "02_construir");

            yield return Finger(4, UnityEngine.InputSystem.TouchPhase.Began, At("colocar"));
            yield return Finger(4, UnityEngine.InputSystem.TouchPhase.Ended, At("colocar"));
            Assert.AreEqual("Estatua", _scene.Session.Grid.GetPlacementAt(cell.x, cell.y)?.Item.Id);
            Assert.AreEqual(coins - _scene.Session.Content.Item("Estatua").Cost, wallet.Coins);
            yield return Finger(5, UnityEngine.InputSystem.TouchPhase.Began, At("quitar"));
            yield return Finger(5, UnityEngine.InputSystem.TouchPhase.Ended, At("quitar"));
            Assert.AreEqual(coins, wallet.Coins, "Quitar devuelve todo");
        }
    }
}
