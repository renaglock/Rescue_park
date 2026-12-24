using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Sanctuary;

namespace RescueRanch.Game
{
    /// Los animales del santuario en su recinto: cómo pasan los días, cómo están y lo que hace el cuidador por ellos.
    public sealed class AnimalCare
    {
        private readonly GameContent _content;
        private readonly IReadOnlyList<AnimalState> _animals;
        private readonly CleaningSystem _cleaning;
        private readonly Func<float> _clinicDaysMultiplier;
        private readonly EnclosureContents _enclosures = new EnclosureContents();

        internal AnimalCare(GameContent content, IReadOnlyList<AnimalState> animals, CleaningSystem cleaning, Func<float> clinicDaysMultiplier) =>
            (_content, _animals, _cleaning, _clinicDaysMultiplier) = (content, animals, cleaning, clinicDaysMultiplier);

        /// Alguno fue a la clínica o volvió de ella.
        public event Action ClinicChanged;

        /// Lo que el animal pide ahora con su burbuja.
        public AnimalNeed NeedOf(AnimalState animal)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            return NeedsRules.MostUrgent(animal, _cleaning.IsDirty(animal.enclosureId), _content.Animals);
        }

        /// Le da lo que pide; si no pide nada, llena su barra más baja. Un animal enfermo necesita la clínica.
        public CareKind Give(AnimalState animal, float amount)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            var kind = Next(animal, NeedOf(animal));
            if (kind == CareKind.Food) NeedsRules.Feed(animal, amount);
            else if (kind == CareKind.Water) NeedsRules.GiveWater(animal, amount);
            else if (kind == CareKind.Play) NeedsRules.Play(animal, amount, _content.Animals);
            else if (kind == CareKind.Clean) _cleaning.Shovel(animal.enclosureId);
            return kind;
        }

        private static CareKind Next(AnimalState animal, AnimalNeed need)
        {
            switch (need)
            {
                case AnimalNeed.Sick: return CareKind.NeedsClinic;
                case AnimalNeed.Food: return CareKind.Food;
                case AnimalNeed.Water: return CareKind.Water;
                case AnimalNeed.Clean: return CareKind.Clean;
                case AnimalNeed.Play: return CareKind.Play;
            }

            if (animal.food <= animal.water && animal.food <= animal.fun) return CareKind.Food;
            return animal.water <= animal.fun ? CareKind.Water : CareKind.Play;
        }

        /// Lleva a la clínica a un animal enfermo; vuelve solo a su recinto cuando se cura. false si no está enfermo o ya está ahí.
        public bool ToClinic(AnimalState animal)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (!HealthRules.SendToClinic(animal, _content.Animals, _clinicDaysMultiplier())) return false;
            ClinicChanged?.Invoke();
            return true;
        }

        /// La felicidad del animal con su recinto y su compañía de ahora.
        public float Happiness(AnimalState animal)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            var inside = _enclosures.Of(animal.enclosureId).Select(p => p.Item.Id);
            var happiness = NeedsRules.Happiness(animal, _cleaning.IsDirty(animal.enclosureId), NeedsRules.HasFavoriteDecoration(animal, inside), _content.Animals);
            var hasCompany = _animals.Any(a => a != animal && a.enclosureId == animal.enclosureId && a.speciesId == animal.speciesId);
            return TraitRules.Happiness(_content.Species(animal.speciesId), happiness, hasCompany, _content.Animals);
        }

        /// Los objetos que hay dentro del recinto.
        public IReadOnlyList<PlacedItem> ItemsIn(int enclosureId) => _enclosures.Of(enclosureId);

        /// Feliz, normal, triste o enfermo.
        public Mood MoodOf(AnimalState animal) => NeedsRules.MoodFor(Happiness(animal), animal.isSick, _content.Animals);

        // Lo de adentro de cada recinto se recalcula solo cuando cambia el parque, no en cada cuadro.
        internal void ParkChanged(ParkGrid grid) => _enclosures.Refresh(grid);

        // shortcut: los animales de la caja de transporte no avanzan (no tienen recinto que revisar); se ven con los rescates.
        internal void Advance(Core.Season season, float days)
        {
            var cured = false;
            for (var i = 0; i < _animals.Count; i++)
            {
                var animal = _animals[i];
                if (animal.enclosureId == 0) continue;
                var species = _content.Species(animal.speciesId);
                var context = new NeedsContext { HasCalmingDecoration = _enclosures.IsCalm(animal.enclosureId) };
                var met = _enclosures.RequirementsMet(animal.enclosureId, species);
                cured |= AnimalSimulation.Advance(animal, species, season, met, days, context, _content.Animals) == HealthChange.Cured;
            }

            if (cured) ClinicChanged?.Invoke();
            _cleaning.Advance(_animals, days);
        }
    }
}
