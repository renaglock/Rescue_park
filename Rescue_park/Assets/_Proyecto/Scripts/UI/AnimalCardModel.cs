using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Game;

namespace RescueRanch.UI
{
    /// Lo que muestra la ficha de un animal (RF-03, maquetas Ficha y FichaMovil). Los textos van como claves de Localization.
    public sealed class AnimalCardModel
    {
        /// Cuántos compañeros se nombran; el resto se cuenta.
        public const int NamedMates = 4;

        public string Name { get; private set; }
        public string SpeciesId { get; private set; }
        public string SpeciesKey => $"especie_{SpeciesId}";
        public Sex Sex { get; private set; }
        public string SexKey => $"sexo_{Sex}";
        public bool IsAdult { get; private set; }
        public string AgeKey => IsAdult ? $"edad_adulto_{Sex}" : DaysToGrow <= 1 ? "edad_cria_manana" : "edad_cria";
        /// Los días que le faltan a una cría para crecer.
        public int DaysToGrow { get; private set; }
        /// Ya con su unidad: «1,8 kg».
        public string Weight { get; private set; }
        public Mood Mood { get; private set; }
        public string MoodKey => $"estado_{Mood}";
        public string PersonalityKey { get; private set; }
        public string PersonalityEffectKey { get; private set; }
        /// Comida, agua, diversión y limpieza.
        public IReadOnlyList<NeedBar> Bars { get; private set; }
        public int Happiness { get; private set; }
        public AnimalNeed Need { get; private set; }
        /// Qué hacer ahora por él.
        public string AdviceKey => $"ficha_consejo_{Need}";
        /// Lo que dice el botón de cuidar.
        public string CareKey => $"ficha_cuidar_{Need}";
        public string TraitKey => $"rasgo_{SpeciesId}";
        public string FavoriteKey { get; private set; }
        public bool HasFavorite { get; private set; }
        /// Lo que su especie necesita y falta en el recinto.
        public IReadOnlyList<string> MissingKeys { get; private set; }
        /// Los primeros que viven con él; OtherMates cuenta los demás.
        public IReadOnlyList<string> Mates { get; private set; }
        public int OtherMates { get; private set; }

        /// La ficha del animal como está ahora.
        public static AnimalCardModel From(AnimalState animal, SanctuarySession session)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (session == null) throw new ArgumentNullException(nameof(session));
            var species = session.Content.Species(animal.speciesId);
            var mates = session.Animals.Where(a => a != animal && a.enclosureId != 0 && a.enclosureId == animal.enclosureId).Select(a => a.name).ToList();
            var inside = animal.enclosureId == 0 ? new List<Sanctuary.PlacedItem>() : session.Grid.ItemsInEnclosure(animal.enclosureId).ToList();
            var personality = animal.personality.ToString();
            var low = session.Content.Animals.needsHelpBelow;
            return new AnimalCardModel
            {
                Name = animal.name,
                SpeciesId = animal.speciesId,
                Sex = animal.sex,
                IsAdult = BreedingRules.IsAdult(animal, species),
                DaysToGrow = Math.Max(0, (int)Math.Ceiling(species.AdultAtDays - animal.ageDays)),
                Weight = WeightText(animal.weightKg),
                Mood = session.Care.MoodOf(animal),
                PersonalityKey = $"personalidad_{personality}_{animal.sex}",
                PersonalityEffectKey = $"personalidad_{personality}",
                Bars = new[]
                {
                    new NeedBar("barra_comida", animal.food, animal.food < low), new NeedBar("barra_agua", animal.water, animal.water < low),
                    new NeedBar("barra_diversion", animal.fun, animal.fun < low),
                    new NeedBar("barra_limpieza", session.Cleaning.Cleanliness(animal.enclosureId), session.Cleaning.IsDirty(animal.enclosureId))
                },
                Happiness = (int)Math.Round(session.Care.Happiness(animal)),
                Need = session.Care.NeedOf(animal),
                FavoriteKey = "objeto_" + NeedsRules.ItemIdOf(animal.favoriteDecoration),
                HasFavorite = NeedsRules.HasFavoriteDecoration(animal, inside.Select(p => p.Item.Id)),
                MissingKeys = EnclosureRules.MissingItems(species, inside).Select(id => "objeto_" + id).ToList(),
                Mates = mates.Take(NamedMates).ToList(),
                OtherMates = Math.Max(0, mates.Count - NamedMates)
            };
        }

        /// 0,29 kg, 1,8 kg o 260 kg: los decimales que importan para su tamaño.
        public static string WeightText(float kg)
        {
            var format = kg < 1f ? "0.00" : kg < 100f ? "0.0" : "0";
            return kg.ToString(format, System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " kg";
        }
    }
}
