using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Game;
using RescueRanch.Missions;
using RescueRanch.Sanctuary;
using UnityEngine;
using Random = System.Random;

namespace RescueRanch.Playtest
{
    /// Juega la partida solo, con las reglas y las monedas de verdad: cada hora cuida, limpia y lleva enfermos a la clínica; cada
    /// mañana rescata, compra recintos y servicios, decora con lo que sobra, y a las 20:00 duerme. Mientras no exista el bosque,
    /// las misiones y los rescates se dan por hechos: el animal llega y cobra su premio.
    public sealed class Autopilot
    {
        // Las calles van cada 8 filas: entre dos quedan 7, justo para un recinto grande arriba y decoraciones delante.
        private const int StreetEvery = 8;
        private const int MorningHour = 8;
        // Lo que guarda antes de decorar: un recinto chico y su contenido.
        private const int Savings = 400;
        private const int CopiesOfBigDecorations = 2;
        private const float CareBelow = 90f;
        private const float CareAmount = 40f;
        private const int Tries = 30;
        // La cama y el arbusto de bayas de la escena, que no están en la grilla.
        private static readonly RectInt Corner = new RectInt(8, 1, 3, 6);

        private readonly SanctuarySession _session;
        private readonly Random _random;
        private int _lastHour = -1;
        private int _lastMorning;

        /// Juega esta partida desde donde esté.
        public Autopilot(SanctuarySession session, int seed = 1)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _random = new Random(seed);
        }

        private ParkGrid Grid => _session.Grid;
        private int Coins => _session.Wallet.Coins;

        /// Se llama cada vez que avanza el reloj: hace lo que toca a esta hora. Con el reloj detenido no hace nada; el recuento lo
        /// cierra quien mira la partida.
        public void Step()
        {
            if (_session.Clock.IsPaused) return;
            var (day, hour) = (_session.Clock.Day, _session.Clock.Hour);
            if (_lastMorning != day && hour >= MorningHour)
            {
                _lastMorning = day;
                PlayMorning(day);
            }

            if (hour != _lastHour)
            {
                _lastHour = hour;
                Care();
            }

            // De madrugada CanSleepNow también es cierto: duerme igual si lo pilló la medianoche despierto.
            if (_session.CanSleepNow) _session.TrySleep();
        }

        private void PlayMorning(int day)
        {
            Pave();
            var mission = _session.Missions.Missions.FirstOrDefault(m => _session.Missions.IsOpen(m.Number));
            if (mission != null)
            {
                while (_session.Missions.IsOpen(mission.Number)) _session.Missions.Advance(mission.Number);
                Bring(_session.Content.Species(mission.SpeciesId));
            }

            foreach (var boxed in _session.Animals.Where(a => a.enclosureId == 0).ToList()) House(boxed);
            for (var i = RescueRules.RescuesToday(day, _random, _session.Content.Economy); i > 0; i--) Rescue();
            FurnishEmpty();
            BuyServices();
            Decorate();
            _session.Editor.ClearHistory();
        }

        private void Care()
        {
            foreach (var animal in _session.Animals)
            {
                if (animal.enclosureId == 0 || animal.inClinic || _session.SendToClinic(animal)) continue;
                while (Math.Min(animal.food, Math.Min(animal.water, animal.fun)) < CareBelow) _session.Care(animal, CareAmount);
            }

            foreach (var enclosure in Enclosures().ToList())
                while (_session.Cleaning.Shovel(enclosure.Id)) { }
        }

        private IEnumerable<PlacedItem> Enclosures() => Grid.Placements.Where(p => p.Item.Kind == ItemKind.Enclosure);

        private void Rescue()
        {
            var unlocked = _session.Content.AllSpecies.Where(s => _session.Level.IsSpeciesUnlocked(s.Id));
            var inPark = new HashSet<string>(_session.Animals.Select(a => a.speciesId));
            var levels = _session.Content.Levels;
            var species = RescueRules.PickSpecies(unlocked, inPark, _session.JungleAnimals, levels.Get(levels.MaxLevel).RequiredJungleAnimals,
                _session.Clock.Season, _random, _session.Content.Economy);
            if (species != null) Bring(species);
        }

        private void Bring(SpeciesData species)
        {
            var id = _session.Animals.Select(a => a.id).DefaultIfEmpty(0).Max() + 1;
            var animal = RescueRules.NewAnimal(id, species, _random);
            animal.name = $"{species.Id} {id}";
            House(animal);
        }

        // Si ningún recinto compatible tiene lugar, compra uno con todo lo que la especie necesita.
        private void House(AnimalState animal)
        {
            var species = _session.Content.Species(animal.speciesId);
            var hasPlace = Enclosures().Any(p => EnclosureRules.CanHouse(species, p,
                _session.Animals.Where(a => a != animal && a.enclosureId == p.Id).ToList(), Array.Empty<PlacedItem>()) == HousingError.None);
            if (!hasPlace) BuyEnclosure(species);
            _session.Welcome(animal);
        }

        private void BuyEnclosure(SpeciesData species)
        {
            var item = _session.Content.Item(EnclosureKit.EnclosureItem(species.MinEnclosure));
            var enclosure = PlaceByAStreet(item, true);
            if (enclosure != null) Furnish(species, enclosure);
        }

        private void Furnish(SpeciesData species, PlacedItem enclosure)
        {
            foreach (var (id, cell) in EnclosureKit.For(species, enclosure.Item)) TryPlace(_session.Content.Item(id), enclosure.X + cell.x, enclosure.Y + cell.y);
        }

        // El recinto de Copito llega vacío, y los que se compraron con lo justo quedaron a medias: lo que ya está se rechaza solo.
        private void FurnishEmpty()
        {
            foreach (var enclosure in Enclosures().ToList())
            {
                var animal = _session.Animals.FirstOrDefault(a => a.enclosureId == enclosure.Id);
                if (animal != null) Furnish(_session.Content.Species(animal.speciesId), enclosure);
            }
        }

        // Solo lo que el nivel y las misiones ya abrieron: el editor no lo revisa, lo hace el catálogo.
        private bool TryPlace(ItemDefinition item, int x, int y) =>
            _session.Level.IsItemUnlocked(item) && _session.Missions.IsItemUnlocked(item.Id) && _session.Editor.Place(item, x, y) == EditError.None;

        // Una calle por cada 8 filas y la que las une por la izquierda.
        private void Pave()
        {
            var path = _session.Content.Item(NewGameData.StarterPathItem);
            for (var y = 0; y < Grid.OpenHeight; y++) TryPlace(path, 0, y);
            for (var y = 0; y < Grid.OpenHeight; y += StreetEvery)
                for (var x = 1; x < Grid.OpenWidth; x++)
                    TryPlace(path, x, y);
        }

        // El primer lugar junto a una calle, dejando una casilla libre a cada lado. Los recintos van contra la calle de arriba,
        // si la hay; lo demás, contra la de abajo.
        private PlacedItem PlaceByAStreet(ItemDefinition item, bool upper)
        {
            for (var street = 0; street < Grid.OpenHeight; street += StreetEvery)
                for (var x = 2; x + item.Width <= Grid.OpenWidth; x++)
                {
                    var y = upper && street + StreetEvery < Grid.OpenHeight ? street + StreetEvery - item.Height : street + 1;
                    var area = new RectInt(x, y, item.Width, item.Height);
                    if (area.Overlaps(Corner) || !IsFree(new RectInt(x - 1, y, item.Width + 2, item.Height))) continue;
                    if (TryPlace(item, x, y)) return item.Kind == ItemKind.Enclosure ? Grid.GetPlacement(Grid.GetCell(x, y).EnclosureId) : Grid.GetPlacementAt(x, y);
                }

            return null;
        }

        private bool IsFree(RectInt area)
        {
            foreach (var cell in area.allPositionsWithin)
            {
                if (!Grid.IsInside(cell.x, cell.y)) continue;
                var content = Grid.GetCell(cell.x, cell.y);
                if (content.EnclosureId != 0 || content.PlacementId != 0) return false;
            }

            return true;
        }

        private void BuyServices()
        {
            var s = _session.Content.Economy;
            var visitors = _session.Today.Visitors * 1.2f + 5f;
            BuyWhile(ParkServices.BinItem, p => p.Bins * s.visitorsPerBin < visitors);
            BuyWhile(ParkServices.BenchItem, p => p.Seats * s.visitorsPerSeat < visitors);
            BuyWhile(ParkServices.ToiletItem, p => p.Toilets * s.visitorsPerToilet < visitors);
            BuyWhile(ParkServices.ShopItem, p => p.Shops * s.buyersPerShop < visitors * (s.shopBuyersBase + s.shopBuyersFromSatisfaction));
            BuyWhile(ParkServices.FoodStallItem, p => p.FoodStalls * s.salesPerFoodStall < visitors * s.hungryVisitors);
        }

        private void BuyWhile(string itemId, Func<ParkServices, bool> needsMore)
        {
            var item = _session.Content.Item(itemId);
            while (needsMore(ParkServices.Count(Grid, _session.Content.Economy)))
                if (!(item.Height == 1 ? PlaceInFront(item) : PlaceByAStreet(item, false) != null)) return;
        }

        // Lo chico va en cualquier punto de la fila que mira a una calle.
        private bool PlaceInFront(ItemDefinition item)
        {
            for (var i = 0; i < Tries; i++)
            {
                var street = _random.Next((Grid.OpenHeight - 1) / StreetEvery + 1) * StreetEvery;
                var x = _random.Next(1, Grid.OpenWidth);
                if (street + 1 >= Grid.OpenHeight || Corner.Contains(new Vector2Int(x, street + 1))) continue;
                if (Grid.GetCell(x, street + 1).EnclosureId == 0 && TryPlace(item, x, street + 1)) return true;
            }

            return false;
        }

        // Gasta en decorar la mitad de lo que sobra, de a un objeto al azar entre los que alcanza.
        private void Decorate()
        {
            var budget = (Coins - Savings) / 2;
            var options = _session.Content.Items.Where(i => (i.Category == ItemCategory.Nature || i.Category == ItemCategory.Decoration)
                && i.Kind == ItemKind.Object && i.Attractiveness > 0f && !i.CountsAsPath && !i.IsGift).ToList();
            for (var i = 0; i < Tries; i++)
            {
                var item = options[_random.Next(options.Count)];
                if (item.Cost > budget) continue;
                var placed = item.Height == 1 ? PlaceInFront(item) : Grid.CountOf(item.Id) < CopiesOfBigDecorations && PlaceByAStreet(item, false) != null;
                if (placed) budget -= item.Cost;
            }
        }
    }
}
