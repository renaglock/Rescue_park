using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.EditorTools;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class SpeciesDataTests
    {
        private readonly List<SpeciesData> _created = new List<SpeciesData>();

        [TearDown]
        public void TearDown()
        {
            foreach (var s in _created) Object.DestroyImmediate(s);
            _created.Clear();
        }

        private Dictionary<string, SpeciesData> LoadAllFromCsv()
        {
            var result = new Dictionary<string, SpeciesData>();
            foreach (var row in CsvParser.ParseWithHeader(TestData.Read("especies.csv")))
            {
                var species = ScriptableObject.CreateInstance<SpeciesData>();
                _created.Add(species);
                species.ApplyCsvRow(row);
                result.Add(species.Id, species);
            }

            return result;
        }

        [Test]
        public void ReadsThe16Species()
        {
            var all = LoadAllFromCsv();
            Assert.AreEqual(16, all.Count);
            Assert.AreEqual(8, all.Values.Count(s => s.Zone == Zone.Forest));
            Assert.AreEqual(2, all.Values.Count(s => s.IsRare));
        }

        [Test]
        public void RabbitMatchesTheCsv()
        {
            var rabbit = LoadAllFromCsv()["Conejo"];
            Assert.AreEqual(Zone.Forest, rabbit.Zone);
            Assert.IsFalse(rabbit.IsRare);
            Assert.AreEqual(EnclosureSize.Small, rabbit.MinEnclosure);
            Assert.AreEqual(5f, rabbit.HappyAttractiveness);
            Assert.AreEqual(3f, rabbit.DailyRation);
            Assert.AreEqual(1.2f, rabbit.AdultWeightMinKg);
            Assert.AreEqual(2.5f, rabbit.AdultWeightMaxKg);
            Assert.AreEqual(SeasonMask.Spring | SeasonMask.Summer | SeasonMask.Autumn, rabbit.BreedingSeasons);
            Assert.IsTrue(rabbit.BreedsIn(Season.Autumn));
            Assert.IsFalse(rabbit.BreedsIn(Season.Winter));
            Assert.AreEqual(3, rabbit.GestationDays);
            Assert.IsFalse(rabbit.LaysEggs);
            Assert.AreEqual(2, rabbit.LitterMin);
            Assert.AreEqual(4, rabbit.LitterMax);
            Assert.AreEqual(4, rabbit.MotherRestDays);
            Assert.AreEqual(7, rabbit.AdultAtDays);
            Assert.AreEqual(7.3f, rabbit.BabiesPerYearPerPair);
            StringAssert.StartsWith("Excava", rabbit.TraitNote);
        }

        [Test]
        public void EggsRaresAviariesAndSingleNumbers()
        {
            var all = LoadAllFromCsv();
            Assert.IsTrue(all["Tortuga"].LaysEggs);
            Assert.AreEqual(6, all["Tortuga"].GestationDays);
            Assert.AreEqual(SeasonMask.Spring, all["Tortuga"].BreedingSeasons);
            Assert.AreEqual(EnclosureSize.Aviary, all["Tucan"].MinEnclosure);
            Assert.AreEqual(SeasonMask.All, all["Tucan"].BreedingSeasons);
            Assert.AreEqual(1, all["Ciervo"].LitterMin);
            Assert.AreEqual(1, all["Ciervo"].LitterMax);
            Assert.AreEqual(SeasonMask.Autumn, all["Ciervo"].BreedingSeasons);
            Assert.IsTrue(all["PandaRojo"].IsRare);
            Assert.AreEqual(13.5f, all["Okapi"].DailyRation);
            Assert.AreEqual(Zone.Jungle, all["Okapi"].Zone);
            Assert.AreEqual(EnclosureSize.Large, all["Okapi"].MinEnclosure);
        }

        [Test]
        public void ReimportKeepsTheNeedRates()
        {
            var row = CsvParser.ParseWithHeader(TestData.Read("especies.csv"))[0];
            var species = ScriptableObject.CreateInstance<SpeciesData>();
            _created.Add(species);
            species.ApplyCsvRow(row);
            var so = new SerializedObject(species);
            so.FindProperty("_foodPerDay").floatValue = 33f;
            so.ApplyModifiedPropertiesWithoutUndo();
            species.ApplyCsvRow(row);
            Assert.AreEqual(33f, species.FoodPerDay);
        }

        [Test]
        public void UnknownValuesAreRejected()
        {
            var row = CsvParser.ParseWithHeader(TestData.Read("especies.csv"))[0];
            row["zona"] = "Desierto";
            var species = ScriptableObject.CreateInstance<SpeciesData>();
            _created.Add(species);
            Assert.Throws<System.FormatException>(() => species.ApplyCsvRow(row));
        }

        [Test]
        public void ImporterCreatedThe16Assets()
        {
            var guids = AssetDatabase.FindAssets("t:SpeciesData", new[] { SpeciesImporter.AssetFolder });
            Assert.AreEqual(16, guids.Length);
            var rabbit = AssetDatabase.LoadAssetAtPath<SpeciesData>(SpeciesImporter.AssetFolder + "/Conejo.asset");
            Assert.IsNotNull(rabbit);
            Assert.AreEqual("Conejo", rabbit.Id);
        }
    }
}
