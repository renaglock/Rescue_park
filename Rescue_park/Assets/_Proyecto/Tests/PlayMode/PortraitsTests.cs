using System.Collections;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.Game;
using RescueRanch.Story;
using RescueRanch.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RescueRanch.Tests
{
    /// Los retratos de Rosa, Ana y Tito en el cuadro de diálogo. Capturas en Logs/capturas/retratos/.
    [Category("Capturas")]
    public class PortraitsTests
    {
        private DialogPlayer _dialog;
        private VisualElement _portrait;

        private bool IsShown => _portrait.resolvedStyle.display == DisplayStyle.Flex;

        private IEnumerator Open(string story)
        {
            _dialog.Play(AssetDatabase.LoadAssetAtPath<StoryData>($"Assets/_Proyecto/Datos/Historia/{story}.asset"), "Copito");
            yield return null;
            yield return null;
        }

        // Pasa globos hasta llegar a ese y espera a que se escriba entero.
        private IEnumerator GoTo(string key)
        {
            var root = _dialog.GetComponent<UIDocument>().rootVisualElement;
            for (var i = 0; root.Q<Label>("texto").text.Replace("<alpha=#00>", "") != Texts.Get(key, "Copito"); i++)
            {
                Assert.Less(i, 30, $"No llega a {key}");
                using (var click = ClickEvent.GetPooled())
                {
                    click.target = root.Q("raiz");
                    root.Q("raiz").SendEvent(click);
                }

                yield return null;
            }

            while (root.Q<Label>("texto").text.Contains("<alpha=#00>")) yield return null;
        }

        [UnityTest]
        public IEnumerator WhoSpeaks_ShowsTheirFace_InTheSamePixelsAsTheWorld()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Prueba.unity");
            for (var i = 0; i < 5; i++) yield return null;
            Object.FindAnyObjectByType<ForestGate>().Muted = true;
            _dialog = Object.FindAnyObjectByType<DialogPlayer>();
            _portrait = _dialog.GetComponent<UIDocument>().rootVisualElement.Q("retrato");

            yield return Open("Mision1_letter");
            Assert.IsTrue(IsShown, "Rosa habla con su retrato");
            Assert.AreEqual(72f * PixelFit.For(Screen.width, Screen.height).zoom, _portrait.worldBound.width * _portrait.scaledPixelsPerPoint, 1f, "Un píxel del retrato mide lo mismo que uno del mundo");
            yield return GoTo("mision_1_letter_2");
            yield return Captures.Take("retratos", "01_rosa_enojo");
            yield return GoTo("mision_1_letter_4");
            yield return Captures.Take("retratos", "02_rosa_llave");
            _dialog.Skip();
            yield return null;
            yield return null;

            yield return Open("Mision2_home");
            yield return GoTo("mision_2_home_2");
            yield return Captures.Take("retratos", "03_ana_duda");
            _dialog.Skip();
            yield return null;
            yield return null;

            yield return Open("Mision3_home");
            yield return GoTo("mision_3_home_4");
            yield return Captures.Take("retratos", "04_tito_pena");
            yield return GoTo("mision_3_home_5");
            var face = _portrait.resolvedStyle.backgroundImage.sprite.name;
            StringAssert.StartsWith("rosa_duda", face, "Le toca a Rosa");
            StringAssert.DoesNotEndWith(TalkingFace.Talking, face, "Con el texto entero, la boca se cierra");
            _dialog.Skip();
            yield return null;
            yield return null;

            yield return Open("Mision1_visitors");
            Assert.IsFalse(IsShown, "Un visitante no lleva retrato");
            yield return Captures.Take("retratos", "05_visitante");
            yield return GoTo("mision_1_visitors_2");
            Assert.IsTrue(IsShown);
            _dialog.Skip();
        }
    }
}
