using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Game;

namespace RescueRanch.Tests
{
    /// Lo que pide cada animal con su burbuja y lo que dice el letrero al acercarse.
    public class AnimalNeedTests
    {
        private readonly AnimalSettings _settings = new AnimalSettings();

        [TestCase(100f, 100f, 100f, false, false, AnimalNeed.None)]
        [TestCase(50f, 50f, 50f, false, false, AnimalNeed.None)]
        [TestCase(49f, 60f, 10f, false, false, AnimalNeed.Food, Description = "Lo que enferma va antes que el juego")]
        [TestCase(40f, 30f, 10f, true, false, AnimalNeed.Water)]
        [TestCase(80f, 80f, 10f, true, false, AnimalNeed.Clean)]
        [TestCase(80f, 80f, 10f, false, false, AnimalNeed.Play)]
        [TestCase(0f, 0f, 0f, true, true, AnimalNeed.Sick)]
        public void MostUrgent_PicksOne(float food, float water, float fun, bool dirty, bool sick, AnimalNeed expected)
        {
            var animal = new AnimalState { food = food, water = water, fun = fun, isSick = sick };
            Assert.AreEqual(expected, NeedsRules.MostUrgent(animal, dirty, _settings));
        }

        [Test]
        public void Cleanliness_IsHalfWhenItStartsBeingDirty()
        {
            var cleaning = new CleaningSystem(_settings);
            Assert.AreEqual(100f, cleaning.Cleanliness(1));
            cleaning.SetPoops(1, _settings.dirtyFromPoops);
            Assert.IsTrue(cleaning.IsDirty(1));
            Assert.AreEqual(50f, cleaning.Cleanliness(1));
            cleaning.SetPoops(1, _settings.maxPoopsPerEnclosure);
            Assert.AreEqual(0f, cleaning.Cleanliness(1));
        }

        [TestCase(SanctuaryAction.None, AnimalNeed.None, true, null)]
        [TestCase(SanctuaryAction.Sleep, AnimalNeed.None, true, "parque_Sleep")]
        [TestCase(SanctuaryAction.Sleep, AnimalNeed.None, false, "parque_Sleep_temprano")]
        [TestCase(SanctuaryAction.Gather, AnimalNeed.None, false, "parque_Gather_vacio")]
        [TestCase(SanctuaryAction.Care, AnimalNeed.Water, true, "parque_Care_Water")]
        [TestCase(SanctuaryAction.Shovel, AnimalNeed.None, true, "parque_Shovel")]
        [TestCase(SanctuaryAction.Shovel, AnimalNeed.None, false, null, Description = "No hay nada que limpiar")]
        [TestCase(SanctuaryAction.Box, AnimalNeed.None, true, "parque_Box")]
        [TestCase(SanctuaryAction.Forest, AnimalNeed.None, true, "parque_Forest")]
        public void PromptKey_SaysWhatTheButtonDoes(SanctuaryAction action, AnimalNeed need, bool ready, string expected) =>
            Assert.AreEqual(expected, SanctuaryActions.PromptKey(action, need, ready));
    }
}
