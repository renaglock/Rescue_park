using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.Game;
using RescueRanch.View;
using RescueRanch.Sanctuary;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace RescueRanch.Tests
{
    public class TestSceneSmokeTests
    {
        private const string ScenePath = "Assets/_Proyecto/Escenas/PruebaDiaUno.unity";
        private readonly List<string> _errors = new List<string>();

        private void OnLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _errors.Add($"{type}: {message}");
        }

        [UnityTest]
        public IEnumerator LoadScene_PlaceMoveRemove_NoErrors()
        {
            _errors.Clear();
            Application.logMessageReceived += OnLog;
            try
            {
#if UNITY_EDITOR
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
                Assert.Ignore("Solo corre en el Editor");
#endif
                for (var i = 0; i < 10; i++) yield return null;

                var scene = Object.FindFirstObjectByType<SanctuaryController>();
                var view = Object.FindFirstObjectByType<RescueRanch.View.ParkObjectsView>();
                var editMode = Object.FindFirstObjectByType<EditModeController>();
                Assert.IsNotNull(scene, "Falta SanctuaryController");
                Assert.IsNotEmpty(scene.Session.Animals, "Falta el conejo");
                var placements = scene.Session.Grid.Placements.Count();
                Assert.AreEqual(placements, view.PlacementViewCount, "Se dibujan el recinto del conejo y su camino");
                Assert.AreEqual(EditError.BlocksPath, scene.Session.Editor.PreviewRemove(scene.Session.Grid.GetPlacementAt(0, 0).Id), "El camino de regalo no se corta");

                editMode.SetEditing(true);
                Assert.IsTrue(scene.Session.Clock.IsPaused, "El modo edición pausa el reloj");
                var coins = scene.Session.Wallet.Coins;
                var bush = scene.Session.Content.Item("Arbusto");
                Assert.AreEqual(EditError.None, scene.Session.Editor.Place(bush, 12, 6));
                yield return null;
                Assert.AreEqual(placements + 1, view.PlacementViewCount);
                Assert.AreEqual(coins - bush.Cost, scene.Session.Wallet.Coins);

                var bushId = scene.Session.Grid.GetPlacementAt(12, 6).Id;
                Assert.AreEqual(EditError.None, scene.Session.Editor.Move(bushId, 14, 8));
                yield return null;
                Assert.AreEqual(placements + 1, view.PlacementViewCount);
                Assert.AreEqual(EditError.EnclosureNotEmpty, scene.Session.Editor.Remove(scene.Session.Animals[0].enclosureId), "El recinto del conejo no se quita");

                Assert.AreEqual(EditError.None, scene.Session.Editor.RemoveAt(14, 8));
                yield return null;
                Assert.AreEqual(placements, view.PlacementViewCount);
                Assert.AreEqual(coins, scene.Session.Wallet.Coins);

                editMode.SetEditing(false);
                Assert.IsFalse(scene.Session.Clock.IsPaused);
                for (var i = 0; i < 10; i++) yield return null;

                // La misión 1 ya está hecha (Copito) y ninguna otra se abre en el nivel 1.
                Assert.IsTrue(scene.Session.Missions.IsCompleted(1));
                Assert.IsFalse(scene.Session.Missions.IsOpen(2));
                // Del arbusto salen bayas para la mochila: al cerrar el día, una reemplaza la ración de Copito.
                for (var i = 0; i < 3; i++) scene.Session.Forage.Forest.Gather(RescueRanch.Inventory.Forage.Berry, scene.Session.Forage.Backpack);
                Assert.AreEqual(3, scene.Session.Forage.Backpack.Count(RescueRanch.Inventory.Forage.Berry));

                // El día 1 vienen 3 visitantes: entran por el camino, miran a Copito y se van antes de que cierre el parque.
                Assert.Greater(scene.Session.Today.Attractiveness, 0f, "Copito suma atractivo");
                Assert.AreEqual(3, scene.Session.Crowd.ExpectedToday);
                var visitorView = Object.FindFirstObjectByType<RescueRanch.View.VisitorCrowdView>();
                var sawVisitorOnPath = false;
                var light = Object.FindFirstObjectByType<DayLightView>();
                Color? noon = null;
                // El reloj solo avanza con Tick: así la vista y la prueba ven lo mismo en cada cuadro.
                Time.timeScale = 0f;
                while (scene.Session.Clock.Hour < 22)
                {
                    scene.Session.Clock.Tick(GameClock.SecondsPerHour / 4f);
                    foreach (var visitor in scene.Session.Crowd.Visitors)
                    {
                        var cell = Vector2Int.RoundToInt(visitor.Position);
                        Assert.IsTrue(ParkPaths.IsVisitorWalkable(scene.Session.Grid, cell.x, cell.y), $"Visitante fuera del camino en {cell}");
                        sawVisitorOnPath = true;
                    }

                    yield return null;
                    Assert.AreEqual(scene.Session.Crowd.Visitors.Count, visitorView.ActiveCount);
                    if (scene.Session.Clock.Hour == 12) noon = light.Current;
                }

                Assert.IsTrue(sawVisitorOnPath, "Ningún visitante caminó");
                Assert.AreEqual(3, scene.Session.Crowd.EnteredToday);
                Assert.AreEqual(0, scene.Session.Crowd.Visitors.Count, "A las 22 ya se fueron todos");

                Assert.AreNotEqual(noon, light.Current, "De noche la luz cambia");

                // Duerme: pasa la medianoche, se cierra el día 1 con sus 3 visitantes y la ración de Copito, y despierta
                // a las 6 del día 2 con el recuento abierto y el reloj detenido.
                coins = scene.Session.Wallet.Coins;
                Assert.IsNull(scene.Session.LastDay);
                scene.Sleep();
                Assert.AreEqual(2, scene.Session.Clock.Day);
                Assert.AreEqual(6, scene.Session.Clock.Hour);
                Assert.IsTrue(scene.Session.SummaryOpen, "Al despertar se ve el recuento");
                Assert.IsTrue(scene.Session.Clock.IsPaused);
                Assert.IsNotNull(scene.Session.LastDay, "El día se cierra al dormir");
                Assert.AreEqual(1, scene.Session.LastDay.FreeRations, "Una baya para Copito");
                Assert.AreEqual(2, scene.Session.Forage.Backpack.Count(RescueRanch.Inventory.Forage.Berry));
                Assert.AreEqual(scene.Session.Content.Economy.forestBerries, scene.Session.Forage.Forest.Available(RescueRanch.Inventory.Forage.Berry), "El arbusto se repuso en la mañana");
                scene.Sleep();
                Assert.AreEqual(6, scene.Session.Clock.Hour, "Con el panel abierto no se vuelve a dormir");
                Assert.AreEqual(1, scene.Session.LastDay.Day);
                Assert.AreEqual(3, scene.Session.LastDay.Visitors);
                Assert.IsTrue(scene.Session.LastDay.RationsPaid);
                Assert.IsFalse(scene.Session.LastDay.LeveledUp);
                Assert.AreEqual(coins + scene.Session.LastDay.Income - scene.Session.LastDay.RationCost, scene.Session.Wallet.Coins);
                yield return null;
            }
            finally
            {
                Time.timeScale = 1f;
                Application.logMessageReceived -= OnLog;
            }

            Assert.IsEmpty(_errors, string.Join("\n", _errors));
        }
    }
}
