using System.Collections;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.Game;
using RescueRanch.Sanctuary;
using UnityEngine;
using UnityEngine.TestTools;

namespace RescueRanch.Tests
{
    /// Capturas del catálogo colocado y de la vista previa del modo edición (tanda del 21, tarea 3), en Logs/capturas/catalogo/.
    [Category("Capturas")]
    public class CatalogCaptureTests
    {
        private const string Task = "catalogo";

        // Lo que está colocado al partir: el camino en x = 0 y en (1, 4), y el recinto de Copito en (2, 4) de 3×3.
        private static readonly (string id, int x, int y)[] Buildings =
        {
            ("MesaDePicnic", 1, 1), ("Mirador", 3, 1), ("Glorieta", 5, 0), ("Estatua", 8, 1), ("Fuente", 10, 1), ("Banca", 12, 2),
            ("Basurero", 12, 0), ("Banderines", 13, 0), ("ArcoDeFlores", 14, 2), ("TiendaDeSouvenirs", 8, 5),
            ("PuestoDeComida", 12, 4), ("Bano", 14, 4)
        };

        private static readonly (string id, int x, int y)[] Garden =
        {
            ("ArbolGrande", 14, 6), ("JardinDeFlores", 6, 2), ("Farol", 9, 2), ("CartelDeMadera", 10, 2), ("Seto", 6, 5), ("Seto", 7, 5),
            ("Seto", 6, 6), ("BancaTallada", 13, 2), ("CarritoDeHelados", 6, 7), ("FuenteParaAves", 10, 3), ("ComederoGrande", 9, 3),
            ("BebederoGrande", 9, 4)
        };

        private static readonly string[] SmallItems =
        {
            "Seto", "Seto", "Seto", "CercaDecorativa", "CercaDecorativa", "CercaDePiedra", "CercaDePiedra", "Hongos", "Pajarera", "RelojDeSol",
            "PlataformaAlta", "CharcoDeBarro", "VegetacionDensa", "Tunel", "PelotaPequena", "LaberintoDeRamas", "TroncoParaTrepar", "CajaSorpresa",
            "Pelota", "PosteRascador", "Hamaca", "Columpio", "PelotaFlotante", "TroncoHueco", "CuerdasParaColgarse", "Campanas",
            "RompecabezasDeComida", "PelotaGrande", "RamasColgantes", "RocaDecorativa"
        };

        [UnityTest]
        public IEnumerator Buildings_Captured()
        {
            yield return LoadPark(new Vector3(8f, 4.5f));
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            foreach (var (id, x, y) in Buildings) Place(scene, id, x, y);
            yield return Settle();
            yield return Captures.Take(Task, "edificios");
        }

        [UnityTest]
        public IEnumerator SmallItems_Captured()
        {
            yield return LoadPark(new Vector3(10f, 4.5f));
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            // Diez por fila; las primeras tres filas llevan piezas que se unen con sus vecinas.
            for (var i = 0; i < SmallItems.Length; i++) Place(scene, SmallItems[i], 6 + i % 10, 7 - i / 10 * 2);
            Place(scene, "TroncoCaido", 6, 1);
            yield return Settle();
            yield return Captures.Take(Task, "objetos");
        }

        [UnityTest]
        public IEnumerator PathsAndWater_Captured()
        {
            yield return LoadPark(new Vector3(8f, 4.5f));
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            for (var x = 6; x <= 15; x++) Place(scene, "CaminoDePiedra", x, 1);
            for (var y = 2; y <= 6; y++) Place(scene, "CaminoDePiedra", 8, y);
            Place(scene, "CaminoDePiedra", 9, 6);
            // El arroyo cruza el parque y el puente sigue el camino por arriba.
            for (var x = 10; x <= 15; x++)
                for (var y = 4; y <= 5; y++)
                    Place(scene, "Arroyo", x, y);
            for (var y = 2; y <= 3; y++) Place(scene, "CaminoDePiedra", 12, y);
            Place(scene, "PuenteDeMadera", 12, 4);
            for (var y = 6; y <= 7; y++) Place(scene, "CaminoDePiedra", 12, y);
            foreach (var gift in new[] { "BancaTallada", "CarritoDeHelados", "FuenteParaAves" }) scene.Session.Gifts.Add(gift);
            foreach (var (id, x, y) in Garden) Place(scene, id, x, y);
            yield return Settle();
            yield return Captures.Take(Task, "caminos_y_agua");
            // Día 15 de 28: empieza el otoño. Solo importa cómo se ve, así que se adelanta el reloj y no la partida.
            for (var day = scene.Session.Clock.Day; day < 15; day++) scene.Session.Clock.Tick(GameClock.SecondsPerDay);
            Assert.AreEqual(Season.Autumn, scene.Session.Clock.Season);
            yield return Settle();
            yield return Captures.Take(Task, "caminos_y_agua_otono");
        }

        [UnityTest]
        public IEnumerator DecoratedEntrance_Captured_WithTheOpeningOnThePath()
        {
            yield return LoadPark(new Vector3(2f, 1f));
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            Place(scene, EntranceRules.DecoratedEntranceItem, 0, 0);
            yield return Settle();
            yield return Captures.Take(Task, "entrada_decorada");
        }

        [UnityTest]
        public IEnumerator Preview_Captured_GreenYellowAndRed()
        {
            yield return LoadPark(new Vector3(6f, 3f));
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            var editMode = Object.FindAnyObjectByType<EditModeController>();
            editMode.SetEditing(true);
            yield return Preview(editMode, "Arbol", 7, 3, EditError.None, "vista_previa_verde");
            yield return Preview(editMode, "Banca", 7, 2, EditError.None, "vista_previa_amarilla");
            Assert.IsTrue(editMode.Tool.PreviewLacksPath, "La banca lejos del camino avisa");
            yield return Preview(editMode, "Banca", 3, 5, EditError.OutsideEnclosuresOnly, "vista_previa_roja");
            yield return Preview(editMode, "RecintoPequeno", 7, 2, EditError.None, "vista_previa_recinto");
            editMode.SetEditing(false);
        }

        private static IEnumerator Preview(EditModeController editMode, string itemId, int x, int y, EditError expected, string name)
        {
            editMode.PointAt(itemId, new Vector2Int(x, y));
            yield return null;
            yield return null;
            Assert.AreEqual(expected, editMode.Tool.PreviewResult, name);
            var preview = Object.FindAnyObjectByType<View.PlacementPreview>();
            var tone = expected != EditError.None ? View.PlacementPreview.Tone.Blocked
                : editMode.Tool.PreviewLacksPath ? View.PlacementPreview.Tone.Warning : View.PlacementPreview.Tone.Fits;
            Assert.AreEqual(tone, preview.CurrentTone, name);
            Assert.Greater(preview.GhostSpriteCount, 0, $"{name}: se ve el objeto, no solo la huella");
            yield return Captures.Take(Task, name);
        }

        // La escena de prueba con monedas de sobra, sin la cama ni el arbusto fijos y con la cámara en el punto pedido.
        private static IEnumerator LoadPark(Vector3 center)
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/PruebaDiaUno.unity");
            yield return null;
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            scene.Session.Wallet.Add(20000);
            foreach (var prop in new[] { "Cama", "Arbusto de bayas" }) GameObject.Find(prop).SetActive(false);
            GameObject.Find("Jugador").transform.position = center;
            Object.FindAnyObjectByType<UI.HudView>().SetVisible(false);
            yield return Settle();
        }

        private static void Place(SanctuaryController scene, string id, int x, int y) =>
            Assert.AreEqual(EditError.None, scene.Session.Editor.Place(scene.Session.Content.Item(id), x, y), $"{id} en ({x}, {y})");

        // La cámara llega con suavidad y lo recién colocado rebota: se espera a que todo quede quieto.
        private static IEnumerator Settle()
        {
            yield return new WaitForSecondsRealtime(1.5f);
        }
    }
}
