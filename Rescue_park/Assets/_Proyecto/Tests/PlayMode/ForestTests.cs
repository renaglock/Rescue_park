using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Exploration;
using RescueRanch.Game;
using RescueRanch.Inventory;
using RescueRanch.Missions;
using RescueRanch.Sanctuary;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RescueRanch.Tests
{
    /// El bosque jugado con el mando, con capturas en Logs/capturas/bosque/: el ciclo rescatar, cuidar y cobrar (hito de la
    /// semana 5), y las misiones 2 y 3, los rescates del día y la recolección en la escena abierta sola.
    [Category("Capturas")]
    public class ForestTests
    {
        private const string Task = "bosque";
        private string _savePath;
        private Gamepad _pad;

        [SetUp]
        public void SetUp()
        {
            _savePath = Path.Combine(Application.temporaryCachePath, $"bosque-{Guid.NewGuid():N}.json");
            _pad = InputSystem.AddDevice<Gamepad>();
        }

        [TearDown]
        public void TearDown()
        {
            InputSystem.RemoveDevice(_pad);
            if (GameRoot.Instance != null) Object.DestroyImmediate(GameRoot.Instance.gameObject);
            if (File.Exists(_savePath)) File.Delete(_savePath);
        }

        [UnityTest]
        public IEnumerator Copito_RescuedCaredForAndPaysHisWay()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Boot.unity");
            yield return GameFlowTests.WaitForScene(GameRoot.MenuScene);
            var root = GameRoot.Instance;
            root.SavePath = _savePath;
            root.NewGame();
            yield return GameFlowTests.SkipPrologue();
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            CollectionAssert.IsSubsetOf(new[] { "Comedero", "Bebedero" }, scene.Session.Grid.ItemsInEnclosure(1).Select(p => p.Item.Id), "Lo que Rosa dice que trajo");
            Assert.IsEmpty(scene.Session.Animals, "Copito espera en el bosque");
            yield return null;
            Assert.IsTrue(scene.Gate.IsTalking, "Rosa habla al llegar");
            var time = scene.Session.Clock.SecondsIntoDay;
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(time, scene.Session.Clock.SecondsIntoDay, "Mientras habla, el día espera");
            yield return Captures.Take(Task, "01_rosa_en_el_santuario");
            yield return SkipDialog();

            MovePlayer((Vector2)GameObject.Find("Letrero del bosque").transform.position + Vector2.left * 0.8f);
            yield return new WaitForSeconds(1f);
            yield return Captures.Take(Task, "02_letrero");
            yield return Tap();
            Object.FindAnyObjectByType<EditModeController>().SetEditing(true);
            Assert.IsFalse(scene.Session.Clock.IsPaused, "Construir en pleno fundido dejaría el reloj detenido en el bosque");
            yield return GameFlowTests.WaitForScene(GameRoot.ForestScene);
            var forest = Object.FindAnyObjectByType<ForestController>();
            Assert.AreSame(root.Session, forest.Session);
            yield return new WaitForSeconds(0.5f);
            yield return Captures.Take(Task, "03_entrada");

            var site = forest.Sites.Single(s => s.Site.mission == 1);
            MovePlayer((Vector2)site.transform.position + Vector2.left);
            yield return null;
            yield return null;
            Assert.IsTrue(forest.Dialog.IsOpen, "Rosa explica cómo soltarlo");
            yield return SkipDialog();
            yield return new WaitForSeconds(1f);
            yield return Hold(1f);
            Assert.IsNull(root.Session.Rescues.Boxed, "Soltar el botón antes no alcanza");
            InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(GamepadButton.South));
            yield return new WaitForSeconds(1.2f);
            yield return Captures.Take(Task, "04_red");
            // La captura del teléfono prende el mando de la pantalla y eso suelta el botón: se vuelve a apretar.
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return null;
            InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(GamepadButton.South));
            for (var start = Time.realtimeSinceStartup; root.Session.Rescues.Boxed == null && Time.realtimeSinceStartup - start < 10f;) yield return null;
            Assert.AreEqual("Copito", root.Session.Rescues.Boxed.name);
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return new WaitForSeconds(0.5f);
            yield return Captures.Take(Task, "05_copito_libre");
            yield return SkipDialog();
            yield return new WaitForSeconds(0.3f);
            yield return Captures.Take(Task, "05b_nombre");
            time = root.Session.Clock.SecondsIntoDay;
            yield return Name("");
            Assert.IsTrue(Object.FindAnyObjectByType<AnimalNaming>().IsOpen, "Sin nombre no se cierra");
            Assert.AreEqual(time, root.Session.Clock.SecondsIntoDay, "Mientras se elige, el día espera");
            yield return Name("Copito");

            MovePlayer(Entrance(forest) + Vector2.right * 0.5f);
            yield return null;
            yield return Tap();
            yield return GameFlowTests.WaitForScene(GameRoot.SanctuaryScene);
            scene = Object.FindAnyObjectByType<SanctuaryController>();
            yield return null;
            yield return null;
            Assert.IsTrue(root.Session.Missions.IsCompleted(1), "Al volver, Copito va a su recinto");
            Assert.AreEqual(1, scene.Session.Animals[0].enclosureId);
            Assert.IsTrue(scene.Gate.IsTalking);
            yield return SkipDialog();
            yield return new WaitForSeconds(0.5f);
            yield return Captures.Take(Task, "06_en_casa");

            yield return FinishTheFirstDay(scene);
            Assert.IsNotEmpty(root.Session.Rescues.In(Zone.Forest), "Y mañana hay otro que ayudar");
        }

        // Lo que falta del día 1, siguiendo a Rosa: cuidar, recibir a los visitantes, construir y dormir.
        private IEnumerator FinishTheFirstDay(SanctuaryController scene)
        {
            var (session, hud, arrow) = (scene.Session, Object.FindAnyObjectByType<HudView>(), Object.FindAnyObjectByType<GuideArrow>());
            var copito = session.Animals[0];
            Assert.AreEqual(Texts.Get("guia_Care_Food", "Copito"), hud.Goal, "Llega con hambre");
            Assert.IsTrue(arrow.Target.HasValue);
            // Desde su ficha: Rosa espera a que se cierre.
            var card = Object.FindAnyObjectByType<AnimalInspector>();
            card.Open(copito);
            for (var i = 0; i < 10 && session.Care.NeedOf(copito) != AnimalNeed.None; i++) scene.CareFor(copito);
            yield return new WaitForSeconds(3f);
            Assert.IsFalse(Object.FindAnyObjectByType<DialogPlayer>().IsOpen, "Nadie habla encima de la ficha");
            card.Close();
            yield return Told("07_cuidado");
            Assert.AreEqual(Texts.Get("guia_Visitors"), hud.Goal);
            for (var i = 0; i < 200 && session.Crowd.EnteredToday == 0; i++) session.Tick(5);
            yield return Told("08_visitantes");
            Assert.AreEqual(Texts.Get("guia_Build"), hud.Goal);
            Assert.AreEqual(EditError.None, session.Editor.Place(session.Content.Item("Arbol"), 8, 1));
            yield return null;
            Assert.AreEqual(Texts.Get("guia_Free"), hud.Goal);
            var coins = session.Wallet.Coins;
            session.Tick(session.Clock.SecondsUntil(session.Content.Economy.sleepFromHour));
            yield return Told("09_noche");
            Assert.AreEqual(Texts.Get("guia_Sleep"), hud.Goal);
            MovePlayer((Vector2)GameObject.Find("Cama").transform.position + Vector2.down * 0.5f);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(Texts.Get("parque_Sleep"), hud.Prompt);
            yield return Captures.Take(Task, "09b_carpa");
            yield return Tap();
            Assert.AreEqual(2, session.Clock.Day);
            Assert.Greater(session.Wallet.Coins, coins, "Los visitantes pagan");
            Assert.AreEqual("", hud.Goal, "La guía es del primer día");
        }

        // Espera a que Rosa hable, la mira y la salta.
        private static IEnumerator Told(string capture)
        {
            var dialog = Object.FindAnyObjectByType<DialogPlayer>();
            for (var start = Time.realtimeSinceStartup; !dialog.IsOpen && Time.realtimeSinceStartup - start < 8f;) yield return null;
            Assert.IsTrue(dialog.IsOpen, capture);
            yield return new WaitForSeconds(1.5f);
            yield return Captures.Take(Task, capture);
            yield return SkipDialog();
        }

        [UnityTest]
        public IEnumerator FirstRescueWithoutAPen_StillShowsTheWayBack()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Boot.unity");
            yield return GameFlowTests.WaitForScene(GameRoot.MenuScene);
            GameRoot.Instance.SavePath = _savePath;
            GameRoot.Instance.NewGame();
            yield return GameFlowTests.SkipPrologue();
            yield return null;
            yield return SkipDialog();
            var session = GameRoot.Instance.Session;
            var pen = session.Grid.Placements.Single(p => p.Item.Kind == ItemKind.Enclosure);
            foreach (var item in session.Grid.ItemsInEnclosure(pen.Id).ToList()) session.Editor.Remove(item.Id);
            Assert.AreEqual(EditError.None, session.Editor.Remove(pen.Id));
            GameRoot.Instance.EnterForest();
            yield return GameFlowTests.WaitForScene(GameRoot.ForestScene);
            yield return SkipDialog();
            var site = session.Rescues.In(Zone.Forest).Single(s => s.mission == FirstDay.Mission);
            while (session.Rescues.Work(site) == RescueWork.Progress) { }
            yield return null;
            yield return null;
            Assert.AreEqual(FirstDayStep.NeedsPen, session.FirstDay.Step);
            Assert.AreEqual(Texts.Get("guia_campo_Return", "Copito"), Object.FindAnyObjectByType<HudView>().Goal, "El recinto se arma en el parque: hay que volver");

            GameRoot.Instance.EnterSanctuary();
            yield return GameFlowTests.WaitForScene(GameRoot.SanctuaryScene);
            var dialog = Object.FindAnyObjectByType<DialogPlayer>();
            for (var start = Time.realtimeSinceStartup; !dialog.IsOpen && Time.realtimeSinceStartup - start < 10f;) yield return null;
            Assert.IsTrue(dialog.IsOpen, "Rosa se da cuenta");
            yield return new WaitForSeconds(1.5f);
            yield return Captures.Take("primer_dia", "sin_recinto_rosa");
            yield return SkipDialog();
            Assert.AreEqual(Texts.Get("guia_NeedsPen", "Copito"), Object.FindAnyObjectByType<HudView>().Goal);
            yield return Captures.Take("primer_dia", "sin_recinto_ahora");

            Assert.AreEqual(EditError.None, session.Editor.Place(session.Content.Item("RecintoPequeno"), 10, 5));
            yield return null;
            yield return null;
            var goal = Texts.Get("guia_Return", "Copito");
            Assert.AreEqual(goal, Object.FindAnyObjectByType<HudView>().Goal);
            Object.FindAnyObjectByType<RosaGuide>().Talk();
            Assert.IsFalse(dialog.IsOpen, "La carta que manda al bosque ya pasó");
            Assert.AreEqual(goal, Object.FindAnyObjectByType<HudView>().NoticeText);
        }

        [UnityTest]
        public IEnumerator Forest_AloneInTheEditor_MissionsDailyAndForage()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Bosque.unity");
            for (var i = 0; i < 5; i++) yield return null;
            var forest = Object.FindAnyObjectByType<ForestController>();
            var session = forest.Session;
            CollectionAssert.IsSupersetOf(forest.Sites.Select(s => s.Site.mission), new[] { 2, 3 });

            // Recolectar
            var backpack = session.Forage.Backpack;
            var (berries, count) = (backpack.Count(Forage.Berry), forest.Forage.Spots.Count(s => s.IsReady));
            var bush = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).First(r => r.name == "arbusto_bayas");
            MovePlayer((Vector2)bush.transform.position + Vector2.down * 0.5f);
            yield return null;
            yield return null;
            Assert.AreEqual(Texts.Get("campo_recoger_Berry"), Object.FindAnyObjectByType<HudView>().Prompt);
            yield return new WaitForSeconds(0.8f);
            yield return Captures.Take(Task, "10_recolectar");
            yield return Tap();
            Assert.AreEqual(berries + 1, backpack.Count(Forage.Berry));
            Assert.AreEqual(count - 1, forest.Forage.Spots.Count(s => s.IsReady));

            // Misión 2: cinco basuras
            yield return Visit(forest, 2, "11_laguna");
            yield return FreeByTapping(forest, 2, 5);
            Assert.AreEqual("Placa", session.Rescues.Boxed.name);
            yield return SkipDialog();
            yield return Name("Don Pan");
            Assert.AreEqual("Don Pan", session.Rescues.Boxed.name);

            // Con la caja ocupada, el del día espera; en el Editor, la salida lo aloja ahí mismo.
            var daily = forest.Sites.FirstOrDefault(s => s.Site.mission == 0);
            if (daily != null)
            {
                MovePlayer(daily.transform.position);
                yield return new WaitForSeconds(1f);
                Assert.AreEqual(Texts.Get("campo_caja_ocupada"), Object.FindAnyObjectByType<HudView>().Prompt);
                yield return Captures.Take(Task, "12_caja_ocupada");
            }

            Assert.IsTrue(session.Rescues.House());
            Assert.IsTrue(session.Missions.IsCompleted(2));

            // Misión 3: el árbol caído no deja pasar hasta despejarlo
            var greenhouse = forest.Map.Cells('3')[0];
            Assert.IsFalse(session.Rescues.PassageOpen(Zone.Forest));
            yield return Visit(forest, 3, "13_arbol_caido");
            yield return FreeByTapping(forest, 3, 3);
            Assert.IsTrue(session.Rescues.PassageOpen(Zone.Forest));
            yield return SkipDialog();
            yield return Name("Maqui");
            MovePlayer(new Vector2(greenhouse.x + 0.5f, greenhouse.y + 0.3f));
            yield return new WaitForSeconds(1f);
            yield return Captures.Take(Task, "14_invernadero");
        }

        [UnityTest]
        public IEnumerator Forest_InWinter_Captured()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Bosque.unity");
            yield return null;
            var forest = Object.FindAnyObjectByType<ForestController>();
            Assert.IsFalse(forest.Map.Frozen);
            // Del día 3 al 22: la estación cambia con el jugador en el bosque.
            forest.Session.Tick(19 * GameClock.SecondsPerDay);
            yield return null;
            yield return null;
            Assert.AreEqual(Season.Winter, forest.Session.Clock.Season);
            Assert.IsTrue(forest.Map.Frozen, "La laguna se congela");
            if (forest.Dialog.IsOpen) yield return SkipDialog();
            var pond = forest.Map.Cells(ZoneMap.Water)[0];
            MovePlayer(new Vector2(pond.x - 2f, pond.y + 1f));
            yield return null;
            yield return null;
            if (forest.Dialog.IsOpen) yield return SkipDialog();
            yield return new WaitForSeconds(1f);
            yield return Captures.Take(Task, "20_invierno");
        }

        [UnityTest]
        public IEnumerator Forest_NothingUsefulIsHiddenByATree()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Bosque.unity");
            yield return null;
            var forest = Object.FindAnyObjectByType<ForestController>();
            var see = Object.FindAnyObjectByType<SeeThrough>();
            using var cover = new TreeCover();
            var seen = 0;
            for (var day = 0; day < 5; day++)
            {
                see.Settle();
                foreach (var thing in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(IsUseful))
                {
                    seen++;
                    Assert.LessOrEqual(cover.Hidden(thing.sprite, thing.transform.position), MaxHidden, $"{thing.name} en {thing.transform.position}, día {forest.Session.Clock.Day}");
                }

                // El último salto llega al invierno: la nieve agranda los matorrales.
                forest.Session.Tick((day == 3 ? 16 : 1) * GameClock.SecondsPerDay);
                yield return null;
                yield return null;
            }

            Assert.Greater(seen, 100);
            Assert.AreEqual(Season.Winter, forest.Session.Clock.Season);
            // Y el jugador se ve desde cualquier lugar donde se pare.
            var body = Object.FindAnyObjectByType<PlayerMover>().GetComponent<CharacterView>().Body;
            for (var x = 0; x < forest.Map.Width; x++)
                for (var y = 0; y < forest.Map.Height; y++)
                {
                    if (!forest.Map.IsWalkable(x, y, true)) continue;
                    MovePlayer(new Vector2(x + 0.5f, y + 0.4f));
                    see.Settle();
                    Assert.LessOrEqual(cover.Hidden(body.sprite, body.transform.position), MaxHidden, $"El jugador en ({x}, {y})");
                }
        }

        // Cuánto de algo puede quedar detrás de un árbol o de un matorral bajo sin que se deje de entender.
        private const float MaxHidden = 0.2f;

        private static bool IsUseful(SpriteRenderer r) =>
            r.enabled && (r.name is "rama" or "piedra" or "hierba_medicinal" or "arbusto_bayas" or "bolsa" or "botellas" or "ramas_caidas" or "Red" or "Árbol caído"
                || (r.name == "Cuerpo" && r.GetComponentInParent<AnimalView>() != null));

        // Llega junto al animal de la misión, salta lo que dice Rosa y mira.
        private static IEnumerator Visit(ForestController forest, int mission, string capture)
        {
            var site = forest.Sites.Single(s => s.Site.mission == mission);
            MovePlayer(StandBy(forest, site));
            yield return null;
            yield return null;
            Assert.IsTrue(forest.Dialog.IsOpen, $"Rosa habla en la misión {mission}");
            yield return new WaitForSeconds(1f);
            yield return SkipDialog();
            yield return Captures.Take(Task, capture);
        }

        private IEnumerator FreeByTapping(ForestController forest, int mission, int taps)
        {
            for (var i = 0; i < taps; i++)
            {
                var site = forest.Sites.Single(s => s.Site.mission == mission);
                MovePlayer(StandBy(forest, site));
                yield return null;
                yield return Tap();
            }

            Assert.IsFalse(forest.Sites.Any(s => s.Site.mission == mission), "Quedó libre");
        }

        // Una casilla caminable desde donde se alcanza algo de ese rescate, como la encontraría quien juega.
        private static Vector2 StandBy(ForestController forest, RescueSiteView site)
        {
            for (var x = 0; x < forest.Map.Width; x++)
                for (var y = 0; y < forest.Map.Height; y++)
                {
                    var spot = new Vector2(x + 0.5f, y + 0.5f);
                    if (forest.Map.IsWalkable(x, y, false) && site.Distance(spot) <= 1.4f) return spot;
                }

            Assert.Fail($"No se alcanza el rescate de {site.Site.speciesId}");
            return default;
        }

        private static Vector2 Entrance(ForestController forest)
        {
            var cell = forest.Map.Cells(ZoneMap.Entrance)[0];
            return new Vector2(cell.x + 0.5f, cell.y + 0.5f);
        }

        private static void MovePlayer(Vector2 position) => Object.FindAnyObjectByType<PlayerMover>().transform.position = position;

        /// Salta la conversación abierta.
        public static IEnumerator SkipDialog()
        {
            var dialog = Object.FindAnyObjectByType<DialogPlayer>();
            dialog.Skip();
            yield return null;
            yield return null;
            Assert.IsFalse(dialog.IsOpen);
        }

        // Escribe un nombre en la ventana y lo guarda.
        private static IEnumerator Name(string name)
        {
            Object.FindAnyObjectByType<AnimalNaming>().Accept(name);
            yield return null;
        }

        private IEnumerator Tap()
        {
            InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return null;
            yield return null;
        }

        private IEnumerator Hold(float seconds)
        {
            InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(GamepadButton.South));
            yield return new WaitForSeconds(seconds);
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return null;
            yield return null;
        }
    }
}
