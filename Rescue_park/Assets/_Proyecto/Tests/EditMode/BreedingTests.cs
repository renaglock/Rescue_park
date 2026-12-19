using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Crías: condiciones, 30 % al día con semilla fija, gestación, camada, descanso y crecimiento.
    public class BreedingTests
    {
        private AnimalSettings _s;
        private SpeciesData _conejo;
        private AnimalState _female;
        private AnimalState _male;
        private int _nextId;

        [SetUp]
        public void SetUp()
        {
            _s = new AnimalSettings();
            var row = CsvParser.ParseWithHeader(TestData.Read("especies.csv")).Single(r => r["especie"] == "Conejo");
            _conejo = ScriptableObject.CreateInstance<SpeciesData>();
            _conejo.ApplyCsvRow(row); // gestación 3, camada 2-4, descanso 4, adulta a los 7
            _female = new AnimalState { id = 1, speciesId = "Conejo", sex = Sex.Female, ageDays = 10, happyDays = 5, enclosureId = 7 };
            _male = new AnimalState { id = 2, speciesId = "Conejo", sex = Sex.Male, ageDays = 10, happyDays = 5, enclosureId = 7 };
            _nextId = 100;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_conejo);

        private BreedingBlock Check(Season season = Season.Spring, int free = 1) => BreedingRules.Check(_female, new[] { _male }, _conejo, season, free, _s);

        private List<AnimalState> AdvanceDays(int days, int free)
        {
            var random = new System.Random(1);
            var born = new List<AnimalState>();
            for (var d = 0; d < days; d++) born.AddRange(BreedingRules.AdvanceDay(_female, _conejo, free, random, () => _nextId++, _s));
            return born;
        }

        [Test]
        public void Check_AllConditionsMet_ReturnsNone() => Assert.AreEqual(BreedingBlock.None, Check());

        [Test]
        public void Check_OutOfSeason_ReturnsNotSeason() => Assert.AreEqual(BreedingBlock.NotSeason, Check(Season.Winter));

        [Test]
        public void Check_NoFreeSpace_ReturnsNoSpace() => Assert.AreEqual(BreedingBlock.NoSpace, Check(free: 0));

        [Test]
        public void Check_FemaleHappyOnly4Days_ReturnsNotHappy()
        {
            _female.happyDays = 4;
            Assert.AreEqual(BreedingBlock.NotHappy, Check());
        }

        [Test]
        public void Check_MaleNotHappyEnough_ReturnsNoPartner()
        {
            _male.happyDays = 4;
            Assert.AreEqual(BreedingBlock.NoPartner, Check());
        }

        [Test]
        public void Check_MaleIsABaby_ReturnsNoPartner()
        {
            _male.ageDays = 3;
            Assert.AreEqual(BreedingBlock.NoPartner, Check());
        }

        [Test]
        public void Check_Resting_ReturnsResting()
        {
            _female.restDaysLeft = 2;
            Assert.AreEqual(BreedingBlock.Resting, Check());
        }

        [Test]
        public void EndDayMood_OneSadDay_ResetsTheStreak()
        {
            BreedingRules.EndDayMood(_female, false);
            Assert.AreEqual(0, _female.happyDays);
            BreedingRules.EndDayMood(_female, true);
            Assert.AreEqual(1, _female.happyDays);
        }

        [Test]
        public void TryConceive_FixedSeed_HitsAbout30Percent()
        {
            var random = new System.Random(42);
            var hits = 0;
            for (var i = 0; i < 10000; i++)
            {
                _female.pregnancyDaysLeft = 0;
                if (BreedingRules.TryConceive(_female, new[] { _male }, _conejo, Season.Spring, 1, random, _s)) hits++;
            }

            Assert.AreEqual(0.3, hits / 10000.0, 0.02);
        }

        [Test]
        public void TryConceive_Success_StartsGestationWithTheFather()
        {
            var random = new System.Random(0);
            while (!BreedingRules.TryConceive(_female, new[] { _male }, _conejo, Season.Spring, 1, random, _s)) { }
            Assert.AreEqual(3, _female.pregnancyDaysLeft);
            Assert.AreEqual(_male.id, _female.pregnancyFatherId);
        }

        [Test]
        public void AdvanceDay_EndOfGestation_BirthsLitterWithParentsAndRest()
        {
            _female.pregnancyDaysLeft = 3;
            _female.pregnancyFatherId = _male.id;
            Assert.IsEmpty(AdvanceDays(2, 6));
            var born = AdvanceDays(1, 6);
            Assert.That(born.Count, Is.InRange(2, 4));
            Assert.IsTrue(born.All(b => b.motherId == 1 && b.fatherId == 2 && b.enclosureId == 7 && b.ageDays == 0));
            Assert.AreEqual(born.Count, born.Select(b => b.id).Distinct().Count());
            Assert.AreEqual(4, _female.restDaysLeft);
        }

        [Test]
        public void AdvanceDay_EggLayer_IncubationCountsAsGestation()
        {
            // decisiones.md, 6: el tucán pone huevos y sigue la misma regla; la incubación dura lo que dice gestacion_dias.
            var row = CsvParser.ParseWithHeader(TestData.Read("especies.csv")).Single(r => r["especie"] == "Tucán");
            var toucan = ScriptableObject.CreateInstance<SpeciesData>();
            toucan.ApplyCsvRow(row);
            try
            {
                Assert.IsTrue(toucan.LaysEggs);
                _female.speciesId = toucan.Id;
                _female.pregnancyDaysLeft = toucan.GestationDays;
                var random = new System.Random(1);
                Assert.IsEmpty(BreedingRules.AdvanceDay(_female, toucan, 6, random, () => _nextId++, _s));
                Assert.IsNotEmpty(BreedingRules.AdvanceDay(_female, toucan, 6, random, () => _nextId++, _s));
            }
            finally
            {
                Object.DestroyImmediate(toucan);
            }
        }

        [Test]
        public void AdvanceDay_LitterBiggerThanSpace_FitsTheFreeSpace()
        {
            _female.pregnancyDaysLeft = 1;
            Assert.AreEqual(1, AdvanceDays(1, 1).Count);
        }

        [Test]
        public void AdvanceDay_BirthThenRestDays_CanBreedAgainAfterTheRest()
        {
            _female.pregnancyDaysLeft = 1;
            AdvanceDays(1, 6);
            AdvanceDays(3, 6);
            Assert.AreEqual(BreedingBlock.Resting, Check());
            AdvanceDays(1, 6);
            Assert.AreEqual(BreedingBlock.None, Check());
        }

        [Test]
        public void AdvanceDay_NoFreeSpaceAtBirth_WaitsADay()
        {
            _female.pregnancyDaysLeft = 1;
            Assert.IsEmpty(AdvanceDays(1, 0));
            Assert.AreEqual(1, _female.pregnancyDaysLeft);
            Assert.AreEqual(0, _female.restDaysLeft);
        }

        [Test]
        public void Check_OtherFemalePregnantAndOneSpace_ReturnsNoSpace()
        {
            var other = new AnimalState { id = 3, speciesId = "Conejo", sex = Sex.Female, ageDays = 10, pregnancyDaysLeft = 2 };
            Assert.AreEqual(BreedingBlock.NoSpace, BreedingRules.Check(_female, new[] { _male, other }, _conejo, Season.Spring, 1, _s));
        }

        [Test]
        public void Check_AlreadyPregnant_ReturnsPregnant()
        {
            _female.pregnancyDaysLeft = 2;
            Assert.AreEqual(BreedingBlock.Pregnant, Check());
        }

        [Test]
        public void Check_Male_ReturnsNotAFemaleAdult()
        {
            Assert.AreEqual(BreedingBlock.NotAFemaleAdult, BreedingRules.Check(_male, new[] { _female }, _conejo, Season.Spring, 1, _s));
        }

        [Test]
        public void Check_OnlyMaleOfAnotherSpecies_ReturnsNoPartner()
        {
            _male.speciesId = "Erizo";
            Assert.AreEqual(BreedingBlock.NoPartner, Check());
        }

        [Test]
        public void AdvanceDay_Birth_ClearsTheFather()
        {
            _female.pregnancyDaysLeft = 1;
            _female.pregnancyFatherId = 2;
            AdvanceDays(1, 6);
            Assert.AreEqual(0, _female.pregnancyFatherId);
        }

        [Test]
        public void AdvanceDay_FixedSeed_SameLitterEveryTime()
        {
            _female.pregnancyDaysLeft = 1;
            var first = AdvanceDays(1, 6).Select(b => (b.sex, b.personality, b.favoriteDecoration)).ToList();
            _female.pregnancyDaysLeft = 1;
            var second = AdvanceDays(1, 6).Select(b => (b.sex, b.personality, b.favoriteDecoration)).ToList();
            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void Grow_BabyToAdultAge_ReachesAdultWeight()
        {
            var baby = new AnimalState { speciesId = "Conejo", weightKg = 0.185f };
            BreedingRules.Grow(baby, _conejo, 3.5f, _s);
            Assert.IsFalse(BreedingRules.IsAdult(baby, _conejo));
            BreedingRules.Grow(baby, _conejo, 3.5f, _s);
            Assert.IsTrue(BreedingRules.IsAdult(baby, _conejo));
            Assert.AreEqual((1.2f + 2.5f) / 2f, baby.weightKg, 1e-4f);
        }
    }
}
