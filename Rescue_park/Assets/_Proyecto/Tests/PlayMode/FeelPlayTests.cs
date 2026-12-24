using System.Collections;
using NUnit.Framework;
using RescueRanch.Game;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.TestTools;

namespace RescueRanch.Tests
{
    /// Lo que se siente (tarea 7): polvo al caminar, Copito que pasea y reacciona, el rebote del objeto puesto. Toma
    /// capturas en Logs/capturas/sensaciones/.
    [Category("Capturas")]
    public class FeelPlayTests
    {
        // Camina a la izquierda a velocidad constante, en tiempo real (en modo batch los cuadros duran lo que quieren).
        private sealed class AutoWalk : MonoBehaviour
        {
            private void Update() => transform.position += new Vector3(-3f * Time.deltaTime, 0f, 0f);
        }

        private const string Task = "sensaciones";

        [UnityTest]
        public IEnumerator Walk_Care_Place_FeelAlive()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/PruebaDiaUno.unity");
            for (var i = 0; i < 10; i++) yield return null;
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            var player = Object.FindAnyObjectByType<PlayerFeel>();
            var rabbit = Object.FindAnyObjectByType<AnimalView>();

            // Caminar: el transform se mueve como lo haría PlayerMover.
            var dustSeen = 0;
            for (var i = 0; i < 30; i++)
            {
                player.transform.position += new Vector3(4f / 60f, 0f, 0f);
                yield return null;
                dustSeen = Mathf.Max(dustSeen, player.VisibleDust);
            }

            Assert.Greater(dustSeen, 0, "Al caminar sale polvo");
            // Para la captura sigue caminando mientras se toma.
            // Con cuadros fijos de 1/60 s: en modo batch un cuadro de captura dura tanto que el polvo nace y se apaga en él.
            var walk = player.gameObject.AddComponent<AutoWalk>();
            Time.captureFramerate = 60;
            try
            {
                yield return Captures.Take(Task, "caminar");
            }
            finally
            {
                Time.captureFramerate = 0;
                Object.Destroy(walk);
            }

            // Si va paseando, come al llegar.
            yield return new WaitWhile(() => rabbit.StateName == "Hopping");
            scene.Session.Animals[0].food = 0f;
            Assert.AreEqual(CareKind.Food, scene.CareFor(scene.Session.Animals[0]));
            yield return null;
            Assert.IsTrue(rabbit.IconVisible, "Al darle comida le sale un corazón");
            Assert.AreEqual("Eating", rabbit.StateName);
            yield return new WaitForSeconds(0.3f);
            yield return Captures.Take(Task, "corazon");

            // Con mala suerte come, descansa y vuelve a comer más de 12 s. Semilla fija y cuadros de 1/60 s: sin pasos del
            // jugador, el conejo es el único que usa Random acá, así que hace siempre lo mismo.
            Random.InitState(20261220);
            Time.captureFramerate = 60;
            var start = rabbit.transform.position;
            var moved = false;
            try
            {
                for (var t = 0f; t < 20f && !moved; t += Time.deltaTime)
                {
                    moved = Vector3.Distance(start, rabbit.transform.position) > 0.2f;
                    yield return null;
                }
            }
            finally
            {
                Time.captureFramerate = 0;
            }

            Assert.IsTrue(moved, "Copito pasea por su recinto");

            var bush = scene.Session.Content.Item("Arbusto");
            Assert.AreEqual(Sanctuary.EditError.None, scene.Session.Editor.Place(bush, 12, 6));
            yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<PlaceBounce>(), "Lo recién puesto rebota");
            yield return new WaitForSeconds(0.3f);
            Assert.IsNull(Object.FindAnyObjectByType<PlaceBounce>(), "Y deja de rebotar");
        }
    }
}
