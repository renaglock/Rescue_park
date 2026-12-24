using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Game;
using RescueRanch.Missions;
using RescueRanch.Neighbors;
using RescueRanch.Sanctuary;
using RescueRanch.Saving;
using RescueRanch.UI;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class SanctuarySessionTests
    {
        private Dictionary<string, SpeciesData> _species;
        private List<MissionData> _missions;
        private List<NeighborData> _neighbors;
        private List<ItemData> _gifts;
        private GameContent _content;
        private EconomySettings _economy;

        [SetUp]
        public void SetUp()
        {
            _species = TestData.AllSpecies();
            _missions = MissionData.CreateDefaults();
            _neighbors = NeighborData.CreateDefaults();
            _economy = new EconomySettings();
            _gifts = ItemData.CreateGifts();
            _content = new GameContent(CatalogCsv.Parse(TestData.Read("catalogo.csv")).Concat(_gifts.Select(g => g.Definition)), _species.Values, new AnimalSettings(), _economy, TestData.Levels,
                _missions, _neighbors);
        }

        [TearDown]
        public void TearDown()
        {
            TestData.DestroySpecies(_species);
            foreach (var mission in _missions) Object.DestroyImmediate(mission);
            foreach (var neighbor in _neighbors) Object.DestroyImmediate(neighbor);
            foreach (var gift in _gifts) Object.DestroyImmediate(gift);
        }

        private SanctuarySession NewGame() => SanctuarySession.NewGame(_content, new NewGameOptions());

        private static void TickTo(SanctuarySession session, float hour) => session.Tick(session.Clock.SecondsUntil(hour));

        // Un parque mucho más lindo: 40 árboles donde quepan.
        private void PlaceTrees(SanctuarySession session)
        {
            session.Wallet.Add(5000);
            var tree = _content.Item("Arbol");
            var placed = 0;
            for (var x = 0; x < session.Grid.Width && placed < 40; x++)
                for (var y = 0; y < session.Grid.Height && placed < 40; y++)
                    if (session.Editor.Place(tree, x, y) == EditError.None) placed++;
        }

        [Test]
        public void NewGame_StartsWithCopitoInItsEnclosureAndAPathFromTheEntrance()
        {
            var session = NewGame();
            Assert.IsEmpty(session.Repairs, string.Join("\n", session.Repairs));
            Assert.AreEqual(600, session.Wallet.Coins, "El recinto y el camino de Rosa no se cobran");
            Assert.AreEqual(1, session.Clock.Day);
            Assert.AreEqual(8, session.Clock.Hour);
            var copito = session.Animals.Single();
            Assert.AreEqual("Copito", copito.name);
            Assert.AreEqual(NewGameData.StarterEnclosureItem, session.Grid.GetPlacement(copito.enclosureId).Item.Id);
            Assert.IsTrue(ParkPaths.IsVisitorWalkable(session.Grid, 0, 0), "La entrada tiene camino");
            Assert.IsTrue(session.Missions.IsCompleted(1), "La misión 1 es el rescate de Copito");
            Assert.Greater(session.Today.Attractiveness, 0f);
        }

        [Test]
        public void TrySleep_At1959_IsRefusedAndTheDayGoesOn()
        {
            var session = NewGame();
            TickTo(session, 19f);
            session.Tick(59 * GameClock.SecondsPerHour / 60.0);
            Assert.IsFalse(session.CanSleepNow);
            Assert.AreEqual(SleepResult.TooEarly, session.TrySleep());
            Assert.AreEqual(1, session.Clock.Day);
            Assert.IsNull(session.LastDay);
            Assert.IsFalse(session.SummaryOpen);
        }

        [Test]
        public void TrySleep_At2000_SleepsUntilMorningAndShowsTheSummary()
        {
            var session = NewGame();
            var arrived = 0;
            var slept = 0;
            session.SleepTimeArrived += () => arrived++;
            session.Slept += () => slept++;
            TickTo(session, 20f);
            Assert.AreEqual(1, arrived, "A las 20:00 llega el aviso");
            Assert.IsTrue(session.CanSleepNow);

            Assert.AreEqual(SleepResult.Slept, session.TrySleep());
            Assert.AreEqual(1, slept);
            Assert.AreEqual(2, session.Clock.Day);
            Assert.AreEqual(6, session.Clock.Hour);
            Assert.AreEqual(1, session.LastDay.Day);
            Assert.IsTrue(session.SummaryOpen);
            Assert.IsTrue(session.Clock.IsPaused, "Con el recuento abierto el reloj no avanza");
            Assert.AreEqual(SleepResult.Paused, session.TrySleep());

            session.CloseSummary();
            Assert.IsFalse(session.Clock.IsPaused);
            Assert.IsFalse(session.CanSleepNow, "A las 6 ya es de día");
        }

        [Test]
        public void Midnight_ClosesTheDayWithoutSleepingAndWithoutPenalty()
        {
            var session = NewGame();
            var closed = new List<DaySummary>();
            session.DayClosed += closed.Add;
            TickTo(session, 0f);
            Assert.AreEqual(2, session.Clock.Day);
            Assert.AreEqual(1, closed.Single().Day);
            Assert.IsFalse(session.SummaryOpen, "Despierto no se abre el recuento");
            Assert.IsFalse(session.Clock.IsPaused);
            Assert.IsTrue(session.CanSleepNow, "Después de medianoche todavía se puede dormir hasta la mañana");
            Assert.AreEqual(SleepResult.Slept, session.TrySleep());
            Assert.AreEqual(6, session.Clock.Hour);
            Assert.IsFalse(session.SummaryOpen, "No se cruzó otra medianoche: no hay recuento nuevo");
        }

        [Test]
        public void SleepHour_ComesFromTheSettings()
        {
            _economy.sleepFromHour = 21f;
            var session = NewGame();
            TickTo(session, 20f);
            Assert.AreEqual(SleepResult.TooEarly, session.TrySleep());
            TickTo(session, 21f);
            Assert.AreEqual(SleepResult.Slept, session.TrySleep());
        }

        [Test]
        public void WakeHour_IsTheEdgeOfTheNight()
        {
            var session = NewGame();
            TickTo(session, 5f);
            session.Tick(59 * GameClock.SecondsPerHour / 60.0);
            Assert.IsTrue(session.CanSleepNow, "A las 5:59 todavía es de noche");
            session.Tick(GameClock.SecondsPerHour / 60.0);
            Assert.IsFalse(session.CanSleepNow, "A las 6:00 ya es de día");
        }

        [Test]
        public void LoadAtTwoInTheMorning_SleepsUntilSixWithoutANewSummary()
        {
            var data = NewGame().Capture();
            data.day = 3;
            data.secondsIntoDay = 2 * GameClock.SecondsPerHour;
            var session = SanctuarySession.Load(_content, data);
            var arrived = 0;
            session.SleepTimeArrived += () => arrived++;
            Assert.IsTrue(session.CanSleepNow);
            Assert.AreEqual(SleepResult.Slept, session.TrySleep());
            Assert.AreEqual(3, session.Clock.Day);
            Assert.AreEqual(6, session.Clock.Hour);
            Assert.IsFalse(session.SummaryOpen);
            Assert.AreEqual(0, arrived);
        }

        [Test]
        public void SleepingOrStayingAwake_EndTheDayTheSame()
        {
            // Dormir no da ventaja ni castigo: el recuento del día 1 es igual durmiendo a las 20:00 o esperando la medianoche.
            var asleep = NewGame();
            TickTo(asleep, 20f);
            asleep.TrySleep();
            var awake = NewGame();
            TickTo(awake, 0f);
            Assert.AreEqual(awake.LastDay.CoinsAtEnd, asleep.LastDay.CoinsAtEnd);
            Assert.AreEqual(awake.LastDay.Visitors, asleep.LastDay.Visitors);
            Assert.AreEqual(awake.LastDay.Satisfaction, asleep.LastDay.Satisfaction, 0.0001f);
            Assert.AreEqual(awake.LastDay.Level, asleep.LastDay.Level);
        }

        [TestCase(24f, 23f)]
        [TestCase(20.5f, 21f)]
        [TestCase(3f, 7f)]
        public void SleepHour_IsSanitizedToAWholeHourAfterWaking(float hour, float expected)
        {
            _economy.sleepFromHour = hour;
            _economy.Sanitize();
            Assert.AreEqual(expected, _economy.sleepFromHour);
        }

        [Test]
        public void Load_DropsAnAnimalWhoseSpeciesNoLongerExists()
        {
            var data = NewGame().Capture();
            data.animals[0].speciesId = "Dragon";
            var session = SanctuarySession.Load(_content, data);
            Assert.IsEmpty(session.Animals);
            Assert.AreEqual(1, session.Repairs.Count);
            session.Tick(GameClock.SecondsPerHour);
        }

        [Test]
        public void Care_FillsTheLowestBar()
        {
            var session = NewGame();
            var copito = session.Animals[0];
            copito.food = 10f;
            Assert.AreEqual(CareKind.Food, session.Care.Give(copito, 40f));
            Assert.AreEqual(50f, copito.food, 0.001f);
            copito.water = 5f;
            Assert.AreEqual(CareKind.Water, session.Care.Give(copito, 40f));
            copito.isSick = true;
            Assert.AreEqual(CareKind.NeedsClinic, session.Care.Give(copito, 40f));
        }

        [Test]
        public void Care_GivesWhatTheBubbleAsksFor()
        {
            var session = NewGame();
            var copito = session.Animals[0];
            (copito.food, copito.water, copito.fun) = (80f, 80f, 60f);
            session.Cleaning.SetPoops(copito.enclosureId, _content.Animals.dirtyFromPoops);
            Assert.AreEqual(AnimalNeed.Clean, session.Care.NeedOf(copito));
            Assert.AreEqual(CareKind.Clean, session.Care.Give(copito, 40f));
            Assert.AreEqual(_content.Animals.dirtyFromPoops - 1, session.Cleaning.PoopsIn(copito.enclosureId));
            Assert.AreEqual(AnimalNeed.None, session.Care.NeedOf(copito));
            Assert.AreEqual(CareKind.Play, session.Care.Give(copito, 40f), "Si no pide nada, su barra más baja");
            copito.fun = 20f;
            Assert.AreEqual(AnimalNeed.Play, session.Care.NeedOf(copito));
        }

        [Test]
        public void AnimalCard_ShowsTheAnimalAsItIsNow()
        {
            var session = NewGame();
            var copito = session.Animals[0];
            (copito.food, copito.weightKg, copito.sex) = (10f, 1.84f, Sex.Male);
            var card = AnimalCardModel.From(copito, session);
            Assert.AreEqual((copito.name, "especie_Conejo", "1,8 kg"), (card.Name, card.SpeciesKey, card.Weight));
            Assert.AreEqual(("ficha_consejo_Food", "ficha_cuidar_Food", "rasgo_Conejo"), (card.AdviceKey, card.CareKey, card.TraitKey));
            CollectionAssert.AreEqual(new[] { "barra_comida", "barra_agua", "barra_diversion", "barra_limpieza" }, card.Bars.Select(b => b.Key));
            Assert.AreEqual(10f, card.Bars[0].Value);
            Assert.IsEmpty(card.Mates);
        }

        [Test]
        public void AnimalCard_NamesFourMatesAndCountsTheRest()
        {
            var data = NewGame().Capture();
            for (var i = 0; i < 6; i++) data.animals.Add(new AnimalState { id = 50 + i, name = "Amigo " + i, speciesId = "Conejo" });
            var session = SanctuarySession.Load(_content, data);
            foreach (var animal in session.Animals) animal.enclosureId = session.Animals[0].enclosureId;
            var card = AnimalCardModel.From(session.Animals[0], session);
            Assert.AreEqual((4, 2), (card.Mates.Count, card.OtherMates));
            Assert.IsFalse(card.Mates.Contains(card.Name));
        }

        [Test]
        public void AnimalCard_ACapybaraAlone_IsSad()
        {
            var session = NewGame();
            var animal = session.Animals[0];
            (animal.speciesId, animal.food, animal.water, animal.fun) = ("Capibara", 100f, 100f, 100f);
            Assert.AreEqual(Mood.Sad, AnimalCardModel.From(animal, session).Mood, "Su rasgo dice que se pone triste en soledad");
        }

        [TestCase(0.29f, "0,29 kg")]
        [TestCase(1.84f, "1,8 kg")]
        [TestCase(260f, "260 kg")]
        public void AnimalCard_WeightKeepsTheDecimalsThatMatter(float kg, string expected) => Assert.AreEqual(expected, AnimalCardModel.WeightText(kg));

        [Test]
        public void LoadAtMidday_KeepsTheVisitorsFixedWhenTheParkOpened()
        {
            // El día 1 trae siempre los mismos visitantes: se prueba el 2.
            var session = NewGame();
            TickTo(session, 20f);
            session.TrySleep();
            session.CloseSummary();
            TickTo(session, 12f);
            Assert.AreEqual(2, session.Clock.Day);
            var visitors = session.Today.Visitors;
            // Un parque mucho más lindo después de abrir no trae más visitantes hoy, ni al guardar y volver a cargar.
            PlaceTrees(session);
            Assert.AreEqual(visitors, session.Today.Visitors);
            var saved = session.Capture();

            var loaded = SanctuarySession.Load(_content, JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(saved)));
            Assert.IsEmpty(loaded.Repairs, string.Join("\n", loaded.Repairs));
            Assert.AreEqual(visitors, loaded.Today.Visitors);
            saved.openedDay = 0;
            Assert.AreNotEqual(visitors, SanctuarySession.Load(_content, saved).Today.Visitors, "Sin lo guardado, el día se abre de nuevo con el parque nuevo");
        }

        [Test]
        public void LoadAfterClosing_StillClosesTheDayWithTheVisitorsFixedWhenItOpened()
        {
            // Quedarse despierto pasadas las 21:00, decorar y volver a cargar no cambia los visitantes que se cobran a medianoche.
            var session = NewGame();
            TickTo(session, 20f);
            session.TrySleep();
            session.CloseSummary();
            TickTo(session, 22f);
            Assert.AreEqual(2, session.Clock.Day);
            var visitors = session.Today.Visitors;
            var saved = session.Capture();

            var loaded = SanctuarySession.Load(_content, JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(saved)));
            PlaceTrees(loaded);
            TickTo(loaded, 0f);
            Assert.AreEqual(2, loaded.LastDay.Day);
            Assert.AreEqual(visitors, loaded.LastDay.Visitors);

            saved.openedDay = 0;
            var reopened = SanctuarySession.Load(_content, saved);
            PlaceTrees(reopened);
            TickTo(reopened, 0f);
            Assert.AreNotEqual(visitors, reopened.LastDay.Visitors, "Sin lo guardado, la medianoche cuenta el parque nuevo");
        }

        [Test]
        public void CaptureThenLoad_GivesBackTheSameGame()
        {
            var session = NewGame();
            session.Gifts.Add("BancaTallada");
            TickTo(session, 20f);
            session.TrySleep();
            session.CloseSummary();
            var saved = session.Capture();

            var loaded = SanctuarySession.Load(_content, JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(saved)));
            Assert.IsEmpty(loaded.Repairs, string.Join("\n", loaded.Repairs));
            Assert.AreEqual(session.Wallet.Coins, loaded.Wallet.Coins);
            Assert.AreEqual(session.Clock.Day, loaded.Clock.Day);
            Assert.AreEqual(session.Clock.SecondsIntoDay, loaded.Clock.SecondsIntoDay, 0.001);
            Assert.AreEqual(session.Grid.Placements.Count(), loaded.Grid.Placements.Count());
            Assert.AreEqual("Copito", loaded.Animals.Single().name);
            Assert.IsTrue(loaded.Missions.IsCompleted(1));
            Assert.AreEqual(1, loaded.Gifts.Count("BancaTallada"));
            Assert.AreEqual(JsonUtility.ToJson(saved), JsonUtility.ToJson(loaded.Capture()));
        }
    }
}
