using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Game;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class AnimalNamesTests
    {
        private const string Banned = "culo, puta, coño, nazi, pene, violad*";

        private readonly AnimalState _copito = new AnimalState { id = 1, name = "Copito" };
        private readonly AnimalState _pinon = new AnimalState { id = 2, name = "Piñón" };
        private List<AnimalState> _all;

        [SetUp]
        public void SetUp()
        {
            (_copito.name, _pinon.name) = ("Copito", "Piñón");
            _all = new List<AnimalState> { _copito, _pinon };
        }

        [TestCase("Nube", NameError.None)]
        [TestCase("Copito", NameError.None, Description = "El que ya tiene se puede dejar")]
        [TestCase("Doce letras.", NameError.None)]
        [TestCase("Trece letras.", NameError.TooLong)]
        [TestCase("", NameError.Empty)]
        [TestCase("   ", NameError.Empty)]
        [TestCase(null, NameError.Empty)]
        [TestCase("Piñón", NameError.Repeated)]
        [TestCase(" PINON ", NameError.Repeated)]
        [TestCase("...", NameError.Empty)]
        [TestCase("<<>>", NameError.Empty)]
        [TestCase("Cúlo", NameError.Rude)]
        [TestCase("Don Culos", NameError.Rude)]
        [TestCase("Coño", NameError.Rude)]
        [TestCase("Violador", NameError.Rude)]
        [TestCase("Penélope", NameError.None, Description = "La palabra está adentro, no es la palabra")]
        [TestCase("Ignazio", NameError.None)]
        [TestCase("Cono", NameError.None, Description = "La ñ importa")]
        [TestCase("p u t a", NameError.Rude)]
        public void Check_FollowsTheRules(string name, NameError expected) => Assert.AreEqual(expected, AnimalNames.Check(name, _copito, _all, Banned));

        [Test]
        public void Rename_CleansTheSpaces_AndKeepsTheOldNameWhenItDoesNotFit()
        {
            Assert.AreEqual(NameError.None, AnimalNames.Rename(_copito, "  Don   Pan ", _all, Banned));
            Assert.AreEqual("Don Pan", _copito.name);
            Assert.AreEqual(NameError.Repeated, AnimalNames.Rename(_copito, "piñón", _all, Banned));
            Assert.AreEqual("Don Pan", _copito.name);
        }

        [Test]
        public void Rename_DropsFormatTags()
        {
            Assert.AreEqual(NameError.None, AnimalNames.Rename(_copito, "<b>Nube", _all, Banned));
            Assert.AreEqual("b Nube", _copito.name);
        }

        [Test]
        public void TheNameItAlreadyHas_IsAlwaysFine()
        {
            _copito.name = "Piñón";
            Assert.AreEqual(NameError.None, AnimalNames.Check("Piñón", _copito, _all, Banned));
        }

        [Test]
        public void Ideas_AreFreeDifferentAndChange()
        {
            const string Names = "Copito, Pan, Mate, Maqui, Notro, Roble";
            var first = AnimalNames.Ideas(Names, _all, 2, 0);
            CollectionAssert.AreEqual(new[] { "Pan", "Mate" }, first);
            CollectionAssert.AreEqual(new[] { "Maqui", "Notro" }, AnimalNames.Ideas(Names, _all, 2, 2));
            Assert.AreEqual(5, AnimalNames.Ideas(Names, _all, 9, 4).Distinct().Count(), "Nunca repite aunque pidan de más");
            Assert.IsEmpty(AnimalNames.Ideas("Copito", _all, 3, 0));
        }

        [Test]
        public void TheProposedNames_AllFollowTheRules()
        {
            var texts = File.ReadAllLines(Path.Combine(Application.dataPath, "_Proyecto/Settings/Localization/textos_ui.tsv")).Select(l => l.Split('\t')).Where(p => p.Length == 2)
                .ToDictionary(p => p[0], p => p[1]);
            var nobody = new List<AnimalState> { _copito };
            foreach (var name in (texts["nombres_Female"] + "," + texts["nombres_Male"]).Split(','))
                Assert.AreEqual(NameError.None, AnimalNames.Check(name, _copito, nobody, texts["nombres_prohibidos"]), name);
        }
    }
}
