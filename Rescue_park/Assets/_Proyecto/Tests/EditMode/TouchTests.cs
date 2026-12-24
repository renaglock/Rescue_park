using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RescueRanch.Game;
using RescueRanch.UI;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Los dedos en el modo edición y los textos que nombran un control.
    public class TouchTests
    {
        private static readonly Dictionary<string, string> Table = File.ReadAllLines(Path.Combine(Application.dataPath, "_Proyecto/Settings/Localization/textos_ui.tsv"))
            .Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('\t')).ToDictionary(p => p[0], p => p[1]);

        private EditFingers _fingers;

        [SetUp]
        public void SetUp() => _fingers = new EditFingers();

        // Los paneles están a la izquierda de x = 100.
        private void Read(params (int, Vector2)[] touches) => _fingers.Read(touches, p => p.x < 100f);

        [Test]
        public void OneFinger_Points_UntilItLifts()
        {
            Read((1, new Vector2(300f, 200f)));
            Assert.AreEqual(new Vector2(300f, 200f), _fingers.Point);
            Read((1, new Vector2(310f, 200f)));
            Assert.AreEqual(new Vector2(310f, 200f), _fingers.Point);
            Read();
            Assert.IsNull(_fingers.Point);
        }

        [Test]
        public void AFingerThatStartsOnAPanel_NeverPoints_AndLetsTheOtherOne()
        {
            Read((1, new Vector2(50f, 50f)));
            Assert.IsNull(_fingers.Point);
            // Mantiene Colocar con un dedo y arrastra con el otro: así se pinta un camino.
            Read((1, new Vector2(150f, 50f)), (2, new Vector2(400f, 300f)));
            Assert.AreEqual(new Vector2(400f, 300f), _fingers.Point);
            Assert.AreEqual((Vector2.zero, 0), (_fingers.Pan, _fingers.ZoomOut));
            Read();
            Read((1, new Vector2(300f, 50f)));
            Assert.AreEqual(new Vector2(300f, 50f), _fingers.Point, "Al volver a tocar es otro toque");
        }

        [Test]
        public void TwoFingers_PanAndZoom_WithoutPointing()
        {
            Read((1, new Vector2(200f, 200f)), (2, new Vector2(400f, 200f)));
            Assert.AreEqual((Vector2.zero, 0), (_fingers.Pan, _fingers.ZoomOut), "Recién apoyados no mueven nada");
            Read((1, new Vector2(220f, 210f)), (2, new Vector2(420f, 210f)));
            Assert.AreEqual((new Vector2(20f, 10f), 0), (_fingers.Pan, _fingers.ZoomOut));
            Assert.IsNull(_fingers.Point);
            Read((1, new Vector2(260f, 210f)), (2, new Vector2(380f, 210f)));
            Assert.AreEqual((Vector2.zero, 1), (_fingers.Pan, _fingers.ZoomOut), "Juntarlos aleja");
            Read((1, new Vector2(260f, 210f)), (2, new Vector2(380f, 210f)));
            Assert.AreEqual(0, _fingers.ZoomOut, "Un paso por cada tramo");
            Read((1, new Vector2(220f, 210f)), (2, new Vector2(420f, 210f)));
            Assert.AreEqual(-1, _fingers.ZoomOut, "Abrirlos acerca");
            Read((1, new Vector2(220f, 210f)));
            Assert.IsNull(_fingers.Point, "El dedo que queda no mueve el objeto");
            Read();
            Read((3, new Vector2(220f, 210f)));
            Assert.IsNotNull(_fingers.Point);
        }

        [TestCase(ControlScheme.Keyboard, "E: dormir hasta mañana", "Presiona B y ponle algo lindo al parque: un árbol, una banca, unas flores.")]
        [TestCase(ControlScheme.Gamepad, "A: dormir hasta mañana", "Presiona Y y ponle algo lindo al parque: un árbol, una banca, unas flores.")]
        [TestCase(ControlScheme.Touch, "Toca para dormir hasta mañana", "Toca el botón de construir y ponle algo lindo al parque: un árbol, una banca, unas flores.")]
        public void Texts_NameTheControlInUse(ControlScheme scheme, string sleep, string build)
        {
            Assert.AreEqual(sleep, ControlHints.Resolve(Table["parque_Sleep"], scheme, k => Table[k]));
            Assert.AreEqual(build, ControlHints.Resolve(Table["guia_Build"], scheme, k => Table[k]));
        }

        [Test]
        public void EveryControlNamed_HasItsTextForTheThreeSchemes([Values] ControlScheme scheme)
        {
            foreach (var text in Table.Values) StringAssert.DoesNotContain("[", ControlHints.Resolve(text, scheme, k => Table[k]));
        }

        [Test]
        public void NoText_NamesAKeyByHand()
        {
            var key = new Regex(@"\b(presiona|mantén|con) [A-Z]\b|^[A-Z]:|WASD", RegexOptions.IgnoreCase);
            CollectionAssert.IsEmpty(Table.Where(t => !t.Key.StartsWith("control_") && key.IsMatch(t.Value)).Select(t => t.Key));
        }

        [Test]
        public void EveryPromptWithAnAction_HasItsButtonText()
        {
            var acts = Table.Where(t => (t.Key.StartsWith("parque_") || t.Key.StartsWith("campo_")) && (t.Value.Contains("[accion]") || t.Value.Contains("[Manten]"))).Select(t => t.Key).ToList();
            Assert.Greater(acts.Count, 20);
            CollectionAssert.IsSubsetOf(acts.Select(k => "boton_" + k), Table.Keys);
        }
    }
}
