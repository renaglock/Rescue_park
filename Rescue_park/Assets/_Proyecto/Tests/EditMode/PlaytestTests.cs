using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.EditorTools;
using RescueRanch.Game;
using RescueRanch.Missions;
using RescueRanch.Neighbors;
using RescueRanch.Playtest;
using RescueRanch.Sanctuary;
using RescueRanch.View;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Lo que se usa para probar el juego: el parque de muestra, las monedas ilimitadas y el piloto automático.
    public class PlaytestTests
    {
        private const int SimulatedDays = 28;

        private Dictionary<string, SpeciesData> _species;
        private List<MissionData> _missions;
        private List<NeighborData> _neighbors;
        private GameContent _content;

        [SetUp]
        public void SetUp()
        {
            _species = TestData.AllSpecies();
            _missions = MissionData.CreateDefaults();
            _neighbors = NeighborData.CreateDefaults();
            _content = new GameContent(CatalogCsv.Parse(TestData.Read("catalogo.csv")), _species.Values, new AnimalSettings(), new EconomySettings(),
                TestData.Levels, _missions, _neighbors);
        }

        [TearDown]
        public void TearDown()
        {
            TestData.DestroySpecies(_species);
            foreach (var mission in _missions) Object.DestroyImmediate(mission);
            foreach (var neighbor in _neighbors) Object.DestroyImmediate(neighbor);
        }

        private SanctuarySession SamplePark() => SanctuarySession.Load(_content, SampleParkData.Build(_content));

        [Test]
        public void SamplePark_LoadsWithoutRepairs()
        {
            var session = SamplePark();
            Assert.IsEmpty(session.Repairs, string.Join("\n", session.Repairs));
        }

        [Test]
        public void SamplePark_HasEverySpeciesWithWhatItNeeds()
        {
            var session = SamplePark();
            CollectionAssert.AreEquivalent(_species.Keys, session.Animals.Select(a => a.speciesId).Distinct());
            foreach (var group in session.Animals.GroupBy(a => a.enclosureId))
            {
                var enclosure = session.Grid.GetPlacement(group.Key);
                var species = _species[group.First().speciesId];
                Assert.LessOrEqual(group.Count(), enclosure.Item.Capacity, species.Id);
                Assert.IsTrue(EnclosureRules.SizeFits(species.MinEnclosure, enclosure.Item.EnclosureSize), species.Id);
                Assert.IsEmpty(EnclosureRules.MissingItems(species, session.Grid.ItemsInEnclosure(enclosure.Id).ToList()), species.Id);
            }
        }

        [Test]
        public void SamplePark_VisitorsReachEveryEnclosureServiceAndBusiness()
        {
            var session = SamplePark();
            var needed = session.Grid.Placements.Where(p => ParkPaths.NeedsVisitorAccess(p.Item)).Select(p => p.Id);
            CollectionAssert.AreEquivalent(needed, ParkPaths.AccessibleTargets(session.Grid));
            Assert.AreEqual(1, session.Grid.CountOf(ParkServices.ClinicItem));
        }

        [Test]
        public void SamplePark_SickAnimal_GoesToTheClinicAndComesBackCured()
        {
            var session = SamplePark();
            var changes = 0;
            session.AnimalsChanged += () => changes++;
            var sick = session.Animals.Single(a => a.isSick);
            Assert.IsTrue(session.Care.ToClinic(sick));
            Assert.IsTrue(sick.inClinic);
            Assert.AreEqual(1, changes);
            Assert.IsFalse(session.Care.ToClinic(sick), "Ya está ahí");
            session.Tick(GameClock.SecondsPerDay * 1.1);
            Assert.IsFalse(sick.isSick || sick.inClinic);
            Assert.GreaterOrEqual(changes, 2, "Al volver también avisa");
        }

        [Test]
        public void UnlimitedCoins_OnAndOff_KeepsWhatWasBoughtAndGivesTheCoinsBack()
        {
            var wallet = new Wallet(600);
            var unlimited = new UnlimitedCoins(wallet);
            unlimited.Toggle();
            Assert.AreEqual(UnlimitedCoins.Amount, wallet.Coins);
            Assert.IsTrue(wallet.TrySpend(5000));
            unlimited.Toggle();
            Assert.AreEqual(600, wallet.Coins);
            Assert.IsFalse(unlimited.IsOn);
        }

        [Test]
        public void AnimalSheets_EverySpeciesHasItsAdultAndItsBaby()
        {
            var art = AssetDatabase.LoadAssetAtPath<ArtLibrary>("Assets/_Proyecto/Arte/Arte.asset");
            foreach (var id in _species.Keys)
                foreach (var baby in new[] { false, true })
                    Assert.IsTrue(art.Has(AnimalSheets.For(id, baby)), AnimalSheets.For(id, baby));
        }

        [Test]
        public void EditTexts_EveryItemCategoryAndErrorHasOne()
        {
            var keys = new HashSet<string>(File.ReadAllLines(LocalizationBuilder.SourcePath).Select(l => l.Split('\t')[0]));
            var gifts = ItemData.CreateGifts();
            var wanted = _content.Items.Select(i => i.Id).Concat(gifts.Select(g => g.Id)).Select(id => "objeto_" + id)
                .Concat(System.Enum.GetNames(typeof(ItemCategory)).Select(c => "categoria_" + c))
                .Concat(System.Enum.GetNames(typeof(EditError)).Where(e => e != nameof(EditError.None)).Select(e => "error_" + e)).ToList();
            foreach (var gift in gifts) Object.DestroyImmediate(gift);
            Assert.IsEmpty(wanted.Where(k => !keys.Contains(k)));
        }

        // Una partida nueva jugada sola un año entero. La tabla queda en Logs/partida_simulada.txt.
        [Test]
        public void Autopilot_FullYear_GrowsTheParkWithoutBreakingIt()
        {
            var session = SanctuarySession.NewGame(_content, new NewGameOptions());
            var pilot = new Autopilot(session);
            var table = new StringBuilder("Día | Nivel | Animales | Especies | Enfermos | Atractivo | Visitantes | Satisfacción | Entró | Raciones | Sueldos | Basura | Monedas\n");
            var species = 0;
            session.DayClosed += d =>
            {
                species = session.Animals.Select(a => a.speciesId).Distinct().Count();
                table.Append($"{d.Day} | {d.Level} | {d.Animals} | {species} | {d.SickAnimals} | {d.Attractiveness:0} | {d.Visitors} | {d.Satisfaction:P0} | {d.Income} | {d.RationCost} | {d.WagesPaid} | {d.LitterOnGround} | {d.CoinsAtEnd}\n");
                Assert.IsTrue(d.RationsPaid, $"Día {d.Day}: no alcanzó para la comida");
            };
            while (session.Clock.Day <= SimulatedDays)
            {
                session.Tick(GameClock.SecondsPerHour / 4f);
                pilot.Step();
                session.CloseSummary();
            }

            File.WriteAllText(Path.Combine(Application.dataPath, "..", "Logs", "partida_simulada.txt"), table.ToString());
            Debug.Log(table.ToString());
            Assert.GreaterOrEqual(session.Level.Level, 4, "En un año llega al menos al parque popular");
            Assert.GreaterOrEqual(species, 10);
            var enclosures = session.Grid.Placements.Where(p => p.Item.Kind == ItemKind.Enclosure).Select(p => p.Id);
            CollectionAssert.IsSubsetOf(enclosures, ParkPaths.AccessibleTargets(session.Grid), "Los visitantes llegan a todos los recintos");
            var loaded = SanctuarySession.Load(_content, session.Capture());
            Assert.IsEmpty(loaded.Repairs, string.Join("\n", loaded.Repairs));
        }
    }
}
