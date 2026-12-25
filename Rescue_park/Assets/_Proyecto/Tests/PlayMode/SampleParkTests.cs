using System.Collections;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Audio;
using RescueRanch.Core;
using RescueRanch.Game;
using RescueRanch.Playtest;
using RescueRanch.Sanctuary;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// El parque de muestra, el modo edición con monedas ilimitadas y la partida que se juega sola, con sus capturas en
    /// Logs/capturas/muestra/.
    [Category("Capturas")]
    public class SampleParkTests
    {
        private const string Task = "muestra";
        private const string ParkPath = "Assets/_Proyecto/Escenas/Prueba.unity";
        private const string DayOnePath = "Assets/_Proyecto/Escenas/PruebaDiaUno.unity";

        private SanctuaryController _scene;
        private EditModeController _editMode;

        private IEnumerator Load(string path)
        {
            yield return CaptureTests.Load(path);
            for (var i = 0; i < 5; i++) yield return null;
            _scene = Object.FindAnyObjectByType<SanctuaryController>();
            _editMode = Object.FindAnyObjectByType<EditModeController>();
        }

        private static IEnumerator Look(float x, float y, string name)
        {
            Object.FindAnyObjectByType<PlayerMover>().transform.position = new Vector3(x, y);
            yield return new WaitForSecondsRealtime(1f);
            yield return Captures.Take(Task, name);
        }

        [UnityTest]
        public IEnumerator AnimalCard_OpensWithItsButton_CaresAndRenames()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Prueba.unity");
            for (var i = 0; i < 5; i++) yield return null;
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                var scene = Object.FindAnyObjectByType<SanctuaryController>();
                var inspector = Object.FindAnyObjectByType<AnimalInspector>();
                var animal = scene.Session.Animals.First(a => !a.isSick && a.speciesId == "PandaRojo");
                (animal.food, animal.water) = (20f, 90f);
                var view = Object.FindAnyObjectByType<AnimalsView>().ViewOf(animal);
                Object.FindAnyObjectByType<PlayerMover>().transform.position = view.transform.position;
                yield return new WaitForSeconds(0.8f);
                yield return Captures.Take("ficha", "01_burbujas");
                foreach (var other in scene.Session.Animals.Where(a => a.enclosureId == animal.enclosureId && a != animal))
                {
                    // Lejos y quietos: así tocar y cuidar cae siempre en el mismo.
                    (other.food, other.water, other.fun) = (90f, 90f, 90f);
                    var otherView = Object.FindAnyObjectByType<AnimalsView>().ViewOf(other);
                    otherView.enabled = false;
                    otherView.transform.position += Vector3.right * 50f;
                }

                Object.FindAnyObjectByType<PlayerMover>().transform.position = view.transform.position;
                yield return null;
                yield return null;
                Assert.AreEqual(Texts.Get("parque_Care_Food", animal.name), Object.FindAnyObjectByType<HudView>().Prompt, "Primero el que pide algo");
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.RightShoulder));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                Assert.IsTrue(inspector.IsOpen, "El botón de la ficha la abre");
                yield return Press(pad, new GamepadState().WithButton(GamepadButton.East));
                Assert.IsFalse(inspector.IsOpen, "B la cierra");
                yield return Press(pad, new GamepadState());
                yield return Touch(view.transform.position + Vector3.up * 1.2f);
                Assert.IsTrue(inspector.IsOpen, "Tocar al animal también la abre");
                var time = scene.Session.Clock.SecondsIntoDay;
                yield return new WaitForSeconds(0.3f);
                Assert.AreEqual(time, scene.Session.Clock.SecondsIntoDay, "Mientras se lee, el día espera");
                yield return Captures.Take("ficha", "02_ficha");
                Click("cuidar");
                Assert.Greater(animal.food, 20f, "Se cuida desde la ficha");
                Click("renombrar");
                yield return null;
                yield return Captures.Take("ficha", "03_nombre");
                Object.FindAnyObjectByType<AnimalNaming>().Accept("Wenceslao");
                yield return null;
                Assert.AreEqual("Wenceslao", animal.name);
                Assert.IsTrue(inspector.IsOpen, "Vuelve a la ficha");
                Click("renombrar");
                yield return null;
                yield return Press(pad, new GamepadState().WithButton(GamepadButton.East));
                Assert.IsTrue(inspector.IsOpen, "Un paso atrás por vez: del nombre a la ficha");
                Assert.IsFalse(Object.FindAnyObjectByType<AnimalNaming>().IsOpen);
                yield return Press(pad, new GamepadState());
                Click("cerrar");
                yield return null;
                yield return new WaitForSeconds(0.2f);
                Assert.IsFalse(inspector.IsOpen);
                Assert.Greater(scene.Session.Clock.SecondsIntoDay, time, "El día sigue");
                // Los animales pasean: el más cercano puede ser otro.
                Object.FindAnyObjectByType<PlayerMover>().transform.position = view.transform.position;
                yield return null;
                yield return null;
                StringAssert.Contains("Wenceslao", Object.FindAnyObjectByType<HudView>().Prompt, "El letrero ya dice el nombre nuevo");
                Assert.IsTrue(scene.Controls.FindActionMap("Jugador").enabled);
                Assert.IsFalse(scene.Controls.FindActionMap("Historia").enabled);
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
        }

        [UnityTest]
        public IEnumerator Fences_StopThePlayer_AndTheGateOpens()
        {
            yield return Load(ParkPath);
            var grid = _scene.Session.Grid;
            var player = Object.FindAnyObjectByType<PlayerMover>().transform;
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                // Copito y los suyos: contra la cerca de la izquierda, que no tiene puerta.
                var pen = grid.GetPlacement(grid.EnclosureAt(new Vector2(3.5f, 6.5f)));
                player.position = new Vector3(1.4f, 6.5f);
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.right });
                yield return new WaitForSeconds(1.5f);
                Assert.Less(player.position.x, pen.X, "La cerca lo detiene");
                Assert.Greater(player.position.x, 1.5f, "Pero sí caminó hasta ella");

                var gate = EnclosureFence.Gate(grid, pen);
                var door = Object.FindObjectsByType<GateDoor>(FindObjectsSortMode.None).OrderBy(d => Vector2.Distance(d.transform.position, gate.Center)).First();
                Assert.IsFalse(door.IsOpen, "De lejos, cerrada");
                var outside = gate.Horizontal ? (gate.Center.y > pen.Y ? Vector2.up : Vector2.down) : gate.Center.x > pen.X ? Vector2.right : Vector2.left;
                player.position = gate.Center + outside * 0.7f;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
                yield return null;
                Assert.IsTrue(door.IsOpen, "Al lado, abierta");
                yield return Captures.Take(Task, "16_puerta_abierta");
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = -outside });
                yield return new WaitForSeconds(0.4f);
                Assert.AreEqual(pen.Id, grid.EnclosureAt(player.position), "Por la puerta se entra");

                // La clínica está en (3, 1) y mide 3×3.
                player.position = new Vector3(1.5f, 2.5f);
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.right });
                yield return new WaitForSeconds(1.5f);
                Assert.Less(player.position.x, 3f, "La clínica no se atraviesa");
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
        }

        [UnityTest]
        public IEnumerator Ambience_BirdsByDay_WaterByTheStream_CricketsByNight()
        {
            yield return Load(ParkPath);
            var ambience = Object.FindAnyObjectByType<Ambience>();
            var player = Object.FindAnyObjectByType<PlayerMover>().transform;
            player.position = new Vector3(10f, 5f);
            yield return new WaitForSecondsRealtime(3f);
            Assert.AreEqual(1f, ambience.Playing.Birds, 0.01f);
            Assert.AreEqual(0f, ambience.Playing.Water, 0.01f, "Lejos del arroyo");
            // El arroyo va de (38, 14) a (46, 15).
            player.position = new Vector3(44.5f, 13.6f);
            yield return new WaitForSecondsRealtime(3f);
            Assert.Greater(ambience.Playing.Water, 0.5f, "Junto al arroyo");
            _scene.Session.Tick(_scene.Session.Clock.SecondsUntil(22f));
            yield return new WaitForSecondsRealtime(3f);
            Assert.AreEqual((0f, 1f), (ambience.Playing.Birds, Mathf.Round(ambience.Playing.Crickets)), "De noche, grillos");
        }

        [UnityTest]
        public IEnumerator LitterAndVisitors_AreSeenAndPickedUp()
        {
            yield return Load(ParkPath);
            var session = _scene.Session;
            foreach (var bin in session.Grid.Placements.Where(p => p.Item.Id == ParkServices.BinItem).ToList()) session.Editor.Remove(bin.Id);
            session.Tick(session.Clock.SecondsUntil(20f));
            session.TrySleep();
            session.CloseSummary();
            session.Tick(session.Clock.SecondsUntil(14f));
            Assert.Greater(session.Litter.Count, 0);
            var crowd = Object.FindAnyObjectByType<VisitorCrowdView>();
            for (var start = Time.realtimeSinceStartup; crowd.VisibleIcons < 4 && Time.realtimeSinceStartup - start < 20f;) yield return null;
            yield return Look(12.5f, 8.5f, "14_basura_y_burbujas");
            Assert.AreEqual(session.Litter.Count, Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Count(r => r.name == "Basura"));

            var pad = InputSystem.AddDevice<Gamepad>();
            // Lejos de los animales y de lo demás: en la calle de arriba.
            var cell = session.Litter.Pieces.First(c => c.y == 26 || c.y == 0);
            Object.FindAnyObjectByType<PlayerMover>().transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.3f);
            yield return null;
            yield return null;
            Assert.AreEqual(Texts.Get("parque_Litter"), Object.FindAnyObjectByType<HudView>().Prompt);
            yield return Look(cell.x + 0.5f, cell.y + 0.3f, "15_recoger_basura");
            yield return Press(pad, new GamepadState().WithButton(GamepadButton.South));
            InputSystem.RemoveDevice(pad);
            CollectionAssert.DoesNotContain(session.Litter.Pieces, cell);
        }

        private static IEnumerator Touch(Vector3 world)
        {
            using var anyFocus = new InputWithoutFocus();
            var mouse = InputSystem.AddDevice<Mouse>();
            var screen = (Vector2)Camera.main.WorldToScreenPoint(world);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.RemoveDevice(mouse);
        }

        private static void Click(string button)
        {
            var target = Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None).Select(d => d.rootVisualElement.Q<Button>(button)).First(b => b != null);
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = target;
            target.SendEvent(submit);
        }

        [UnityTest]
        public IEnumerator Winter_CoversTheParkAndKeepsFootprints()
        {
            yield return Load(ParkPath);
            var session = _scene.Session;
            while (session.Clock.Season != Season.Winter)
            {
                session.Tick(GameClock.SecondsPerDay);
                if (session.SummaryOpen) session.CloseSummary();
            }

            session.Tick(session.Clock.SecondsUntil(10f));
            foreach (var animal in session.Animals) (animal.isSick, animal.food, animal.water, animal.fun) = (false, 100f, 100f, 100f);
            foreach (var enclosure in session.Animals.Select(a => a.enclosureId).Distinct())
                while (session.Cleaning.Shovel(enclosure)) { }
            yield return Look(10f, 5f, "invierno_entrada");
            yield return Look(34f, 5f, "invierno_plaza");
            var (trail, mover) = (Object.FindAnyObjectByType<SnowTrail>(), Object.FindAnyObjectByType<PlayerMover>());
            mover.transform.position = new Vector3(3f, -2f);
            yield return new WaitForSeconds(1f);
            for (var x = 3f; x < 8f; x += 0.1f)
            {
                mover.transform.position = new Vector3(x, -1.5f + 0.4f * Mathf.Sin(x));
                yield return null;
            }

            Assert.Greater(trail.Visible, 5, "Las huellas quedan un rato");
            yield return Captures.Take(Task, "invierno_huellas");
            mover.transform.position = new Vector3(0.5f, -3f);
            yield return new WaitForSeconds(1f);
            var before = trail.Visible;
            for (var y = -3f; y < 0f; y += 0.1f)
            {
                mover.transform.position = new Vector3(0.5f, y);
                yield return null;
            }

            Assert.LessOrEqual(trail.Visible, before, "En el camino no hay nieve");
        }

        [UnityTest]
        public IEnumerator Park_ShowsEveryAnimal_AndTheSickOneGoesToTheClinic()
        {
            yield return Load(ParkPath);
            var animals = Object.FindAnyObjectByType<AnimalsView>();
            Assert.AreEqual(_scene.Session.Animals.Count, animals.Count);
            Assert.AreEqual(UnlimitedCoins.Amount, _scene.Session.Wallet.Coins);
            yield return Look(10f, 5f, "parque_entrada");
            yield return Look(34f, 5f, "parque_plaza");
            yield return Look(12f, 13f, "parque_ciervos");
            yield return Look(38f, 13f, "parque_selva");
            yield return Look(12f, 21f, "parque_jardin");

            var sick = _scene.Session.Animals.Single(a => a.isSick);
            Assert.IsTrue(animals.ViewOf(sick).IconVisible, "El enfermo pide ayuda");
            Assert.AreEqual(Game.CareKind.NeedsClinic, _scene.CareFor(sick));
            Assert.IsNull(animals.ViewOf(sick), "En la clínica no se ve en su recinto");
            _scene.Session.Tick(GameClock.SecondsPerDay * 1.1);
            yield return null;
            Assert.IsNotNull(animals.ViewOf(sick), "Vuelve curado");
        }

        [UnityTest]
        public IEnumerator EditMode_CatalogPicksPlacesAndExplains()
        {
            yield return Load(ParkPath);
            var hud = Object.FindAnyObjectByType<HudView>().GetComponent<UIDocument>().rootVisualElement;
            var view = Object.FindAnyObjectByType<EditView>();
            _editMode.SetEditing(true);
            yield return null;
            yield return null;
            Assert.IsTrue(view.IsOpen);
            Assert.AreEqual(DisplayStyle.None, hud.resolvedStyle.display, "El HUD se esconde");
            var root = view.GetComponent<UIDocument>().rootVisualElement;

            // Un clic en la tarjeta elige el objeto, y su categoría se abre.
            _editMode.Tool.Select("Fuente");
            yield return null;
            yield return null;
            Click(root.Q<Button>("objeto-Estatua"));
            yield return null;
            Assert.AreEqual("Estatua", _editMode.Tool.Selected.Id);
            Click(root.Q<Button>("pestana-Toys"));
            Assert.IsNotNull(root.Q<Button>("objeto-Hamaca"));

            Object.FindAnyObjectByType<CameraFollow>().Focus = new Vector2(12f, 28f);
            yield return Point("Estatua", 8, 28, EditError.None, "edicion_cabe");
            yield return Point("Banca", 8, 30, EditError.None, "edicion_sin_camino");
            yield return Point("RecintoGrande", 8, 24, EditError.Occupied, "edicion_no_cabe");
            var coins = _scene.Session.Wallet.Coins;
            Assert.AreEqual(EditError.None, _scene.Session.Editor.Place(_scene.Session.Content.Item("RecintoGrande"), 8, 27));
            Assert.AreEqual(coins - 900, _scene.Session.Wallet.Coins);
            _editMode.Tool.Undo();
            Assert.AreEqual(coins, _scene.Session.Wallet.Coins, "Deshacer devuelve las monedas");

            Object.FindAnyObjectByType<PixelPerfectFit>().ZoomOut = 2;
            Object.FindAnyObjectByType<CameraFollow>().Focus = new Vector2(24f, 14f);
            yield return new WaitForSecondsRealtime(1f);
            yield return Captures.Take(Task, "edicion_lejos");
            Click(root.Q<Button>("listo"));
            yield return null;
            Assert.IsFalse(_editMode.IsEditing);
            Assert.IsFalse(view.IsOpen);
        }

        // El mando de verdad: A mantenido pinta el camino, X quita y el stick derecho recorre el parque.
        [UnityTest]
        public IEnumerator EditMode_Gamepad_PaintsRemovesAndPans()
        {
            yield return Load(ParkPath);
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                _editMode.SetEditing(true);
                yield return null;
                _editMode.PointAt("CaminoDeTierra", new Vector2Int(10, 30));
                yield return Press(pad, new GamepadState().WithButton(GamepadButton.South));
                for (var i = 0; i < 3; i++)
                {
                    yield return Press(pad, new GamepadState().WithButton(GamepadButton.South).WithButton(GamepadButton.DpadRight));
                    yield return Press(pad, new GamepadState().WithButton(GamepadButton.South));
                }

                yield return Press(pad, new GamepadState());
                for (var x = 10; x <= 13; x++) Assert.IsTrue(_scene.Session.Grid.IsWalkable(x, 30), $"Pintó hasta {_editMode.Tool.Cursor}, falta {x}");
                yield return Press(pad, new GamepadState().WithButton(GamepadButton.West));
                Assert.IsFalse(_scene.Session.Grid.IsWalkable(13, 30), "X quita");

                var follow = Object.FindAnyObjectByType<CameraFollow>();
                var before = follow.Focus.Value;
                yield return Press(pad, new GamepadState { rightStick = Vector2.right });
                Assert.Greater(follow.Focus.Value.x, before.x, "El stick derecho recorre el parque");
                _editMode.SetEditing(false);
                Assert.IsNull(follow.Focus, "Al salir, la cámara vuelve al personaje");
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
        }

        // El recuento detiene el reloj y al cerrarse lo suelta: editar encima dejaría correr el día.
        [UnityTest]
        public IEnumerator EditMode_WithTheSummaryOpen_DoesNotOpen()
        {
            yield return Load(DayOnePath);
            _scene.Session.Tick(_scene.Session.Clock.SecondsUntil(_scene.Session.Content.Economy.sleepFromHour));
            _scene.Sleep();
            Assert.IsTrue(_scene.Session.SummaryOpen);
            _editMode.SetEditing(true);
            Assert.IsFalse(_editMode.IsEditing);
            _scene.Session.CloseSummary();
            Assert.IsFalse(_scene.Session.Clock.IsPaused);
        }

        [UnityTest]
        public IEnumerator Catalog_BrowsedTab_StaysWhenThePreviewChanges()
        {
            yield return Load(ParkPath);
            _editMode.SetEditing(true);
            _editMode.PointAt("CaminoDeTierra", new Vector2Int(10, 30));
            yield return null;
            yield return null;
            var root = Object.FindAnyObjectByType<EditView>().GetComponent<UIDocument>().rootVisualElement;
            Click(root.Q<Button>("pestana-Nature"));
            _editMode.PointAt("CaminoDeTierra", new Vector2Int(0, 5));
            yield return null;
            yield return null;
            Assert.AreEqual(EditError.Occupied, _editMode.Tool.PreviewResult);
            Assert.IsNotNull(root.Q<Button>("objeto-Flores"), "Sigue en la pestaña que se abrió");
            Click(root.Q<Button>("pestana-PathsAndWater"));
            Assert.IsTrue(root.Q<Button>("objeto-CaminoDeTierra").ClassListContains("elegido"), "Al volver, lo elegido sigue marcado");
        }

        // Soltar algo que se movía, o apretar en el panel y salir al parque, no pinta.
        [UnityTest]
        public IEnumerator EditMode_HoldingAfterDroppingAMove_DoesNotPaint()
        {
            yield return Load(ParkPath);
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                _editMode.SetEditing(true);
                yield return null;
                Assert.AreEqual(EditError.None, _scene.Session.Editor.Place(_scene.Session.Content.Item("Flores"), 10, 30));
                _editMode.PointAt("CaminoDeTierra", new Vector2Int(10, 30));
                yield return Press(pad, new GamepadState().WithButton(GamepadButton.RightStick));
                Assert.IsNotNull(_editMode.Tool.Carrying);
                yield return Press(pad, new GamepadState().WithButton(GamepadButton.DpadRight));
                yield return Press(pad, new GamepadState().WithButton(GamepadButton.South));
                Assert.IsNull(_editMode.Tool.Carrying);
                yield return Press(pad, new GamepadState().WithButton(GamepadButton.South).WithButton(GamepadButton.DpadRight));
                Assert.IsNull(_scene.Session.Grid.GetPlacementAt(_editMode.Tool.Cursor.x, _editMode.Tool.Cursor.y), "No pintó un camino");
                // Un rechazo no se queda pegado al elegir otra cosa.
                yield return Press(pad, new GamepadState());
                _editMode.PointAt("Fuente", new Vector2Int(0, 5));
                yield return Press(pad, new GamepadState().WithButton(GamepadButton.South));
                Assert.AreNotEqual(EditError.None, _editMode.Tool.LastResult);
                _editMode.Tool.Select("Flores");
                Assert.AreEqual(EditError.None, _editMode.Tool.LastResult);
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
        }

        private static IEnumerator Press(Gamepad pad, GamepadState state)
        {
            InputSystem.QueueStateEvent(pad, state);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator DayOne_LockedItemsAreShownButNotPicked()
        {
            yield return Load(DayOnePath);
            _editMode.SetEditing(true);
            yield return null;
            yield return null;
            _editMode.Tool.Select("Flores");
            yield return null;
            var root = Object.FindAnyObjectByType<EditView>().GetComponent<UIDocument>().rootVisualElement;
            Assert.IsTrue(root.Q<Button>("objeto-Flores").enabledSelf);
            Assert.IsFalse(root.Q<Button>("objeto-ArbolGrande").enabledSelf);
            yield return Captures.Take(Task, "edicion_dia_uno");
        }

        // La partida desde el día 1 con el piloto automático: el parque crece solo y se ve.
        [UnityTest]
        public IEnumerator Autopilot_PlaysTheSceneAndTheParkGrows()
        {
            yield return Load(DayOnePath);
            var runner = Object.FindAnyObjectByType<AutopilotRunner>();
            runner.Toggle();
            Assert.IsTrue(runner.IsOn);
            foreach (var (day, x, y) in new[] { (2, 8f, 5f), (6, 10f, 6f), (14, 12f, 12f), (24, 14f, 12f) })
            {
                while (_scene.Session.Clock.Day < day || _scene.Session.Clock.Hour < 13)
                {
                    _scene.Session.CloseSummary();
                    _scene.Session.Tick(GameClock.SecondsPerHour / 2f);
                    yield return null;
                }

                _scene.Session.CloseSummary();
                yield return Look(x, y, $"simulada_dia_{day:00}");
            }

            Assert.AreEqual(_scene.Session.Animals.Count(a => a.enclosureId != 0 && !a.inClinic), Object.FindAnyObjectByType<AnimalsView>().Count);
            Assert.GreaterOrEqual(_scene.Session.Level.Level, 4);
            Object.FindAnyObjectByType<HudView>().SetVisible(false);
            Object.FindAnyObjectByType<PixelPerfectFit>().ZoomOut = 2;
            yield return Look(20f, 12f, "simulada_lejos");
        }

        private IEnumerator Point(string itemId, int x, int y, EditError expected, string name)
        {
            _editMode.PointAt(itemId, new Vector2Int(x, y));
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(expected, _editMode.Tool.PreviewResult, name);
            yield return Captures.Take(Task, name);
        }

        private static void Click(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }
    }
}
