using System;
using System.Collections.Generic;
using System.Globalization;
using RescueRanch.Core;
using UnityEngine;

namespace RescueRanch.Animals
{
    // Datos compartidos de una especie. Las columnas salen de docs/datos/especies.csv
    // (Rescue Ranch > Importar especies); el ritmo de las barras se edita a mano y el importador no lo toca.
    [CreateAssetMenu(menuName = "Rescue Ranch/Especie", fileName = "Especie")]
    public class SpeciesData : ScriptableObject
    {
        [Header("Desde especies.csv")]
        [Tooltip("Id estable en ASCII; también es la clave del nombre en Localization")]
        [SerializeField] private string _id;
        [SerializeField] private Zone _zone;
        [SerializeField] private bool _isRare;
        [SerializeField] private EnclosureSize _minEnclosure;
        [SerializeField] private float _happyAttractiveness;
        [SerializeField] private float _dailyRation;
        [SerializeField] private float _adultWeightMinKg;
        [SerializeField] private float _adultWeightMaxKg;
        [SerializeField] private SeasonMask _breedingSeasons;
        [SerializeField] private int _gestationDays;
        [SerializeField] private bool _laysEggs;
        [SerializeField] private int _litterMin;
        [SerializeField] private int _litterMax;
        [SerializeField] private int _motherRestDays;
        [SerializeField] private int _adultAtDays;
        [SerializeField] private float _babiesPerYearPerPair;
        [Tooltip("Nota de diseño; el texto que ve el jugador va en Localization")]
        [SerializeField] private string _traitNote;

        [Header("Rasgos (salen del texto del rasgo)")]
        [Tooltip("Ids de los objetos que necesita dentro de su recinto")]
        [SerializeField] private List<string> _requiredItems = new List<string>();
        [SerializeField] private bool _needsWater;
        [Tooltip("Necesita un árbol o un árbol grande dentro de su recinto")]
        [SerializeField] private bool _needsTree;
        [SerializeField] private bool _hibernates;
        [SerializeField] private bool _nocturnal;
        [SerializeField] private bool _sadAlone;
        [SerializeField] private bool _dropsAntlers;

        [Header("Ritmo de las barras (puntos por día de juego; a balancear)")]
        [SerializeField] private float _foodPerDay = 50f;
        [SerializeField] private float _waterPerDay = 60f;
        [SerializeField] private float _funPerDay = 40f;

        public string Id => _id;
        public Zone Zone => _zone;
        public bool IsRare => _isRare;
        public EnclosureSize MinEnclosure => _minEnclosure;
        public float HappyAttractiveness => _happyAttractiveness;
        public float DailyRation => _dailyRation;
        public float AdultWeightMinKg => _adultWeightMinKg;
        public float AdultWeightMaxKg => _adultWeightMaxKg;
        public SeasonMask BreedingSeasons => _breedingSeasons;
        public int GestationDays => _gestationDays;
        public bool LaysEggs => _laysEggs;
        public int LitterMin => _litterMin;
        public int LitterMax => _litterMax;
        public int MotherRestDays => _motherRestDays;
        public int AdultAtDays => _adultAtDays;
        public float BabiesPerYearPerPair => _babiesPerYearPerPair;
        public string TraitNote => _traitNote;
        /// Ids de los objetos que necesita dentro de su recinto.
        public IReadOnlyList<string> RequiredItems => _requiredItems;
        /// Necesita un estanque dentro del recinto.
        public bool NeedsWater => _needsWater;
        /// Necesita un árbol o un árbol grande dentro del recinto.
        public bool NeedsTree => _needsTree;
        /// Bota sus astas al final del invierno (el ciervo); se venden en la tienda.
        public bool DropsAntlers => _dropsAntlers;
        /// Hiberna en invierno y come menos.
        public bool Hibernates => _hibernates;
        /// Duerme de día.
        public bool Nocturnal => _nocturnal;
        /// Se pone triste si no tiene otro de su especie.
        public bool SadAlone => _sadAlone;
        public float FoodPerDay => _foodPerDay;
        public float WaterPerDay => _waterPerDay;
        public float FunPerDay => _funPerDay;
        public NeedRates Rates => new NeedRates(_foodPerDay, _waterPerDay, _funPerDay);

        public bool BreedsIn(Season season) => (_breedingSeasons & (SeasonMask)(1 << (int)season)) != 0;

        // Copia una fila de especies.csv. Lanza FormatException si un valor no se reconoce.
        public void ApplyCsvRow(IReadOnlyDictionary<string, string> row)
        {
            _id = IdUtil.ToId(row["especie"]);
            _zone = Lookup(row["zona"], new Dictionary<string, Zone> { ["Bosque"] = Zone.Forest, ["Selva"] = Zone.Jungle });
            _isRare = Lookup(row["rara"], new Dictionary<string, bool> { ["Sí"] = true, ["No"] = false });
            _minEnclosure = Lookup(row["recinto_minimo"], new Dictionary<string, EnclosureSize>
            {
                ["Pequeño"] = EnclosureSize.Small,
                ["Mediano"] = EnclosureSize.Medium,
                ["Grande"] = EnclosureSize.Large,
                ["Aviario"] = EnclosureSize.Aviary
            });
            _happyAttractiveness = ParseFloat(row["atractivo_feliz"]);
            _dailyRation = ParseFloat(row["racion_diaria"]);
            (_adultWeightMinKg, _adultWeightMaxKg) = ParseRange(row["peso_adulto_kg"], ParseFloat);
            _breedingSeasons = ParseSeasons(row["celo"]);
            var gestation = row["gestacion_dias"];
            _laysEggs = gestation.Contains("huevos");
            _gestationDays = ParseInt(gestation.Split(' ')[0]);
            (_litterMin, _litterMax) = ParseRange(row["crias_por_parto"], ParseInt);
            _motherRestDays = ParseInt(row["descanso_madre_dias"]);
            _adultAtDays = ParseInt(row["adulta_a_los_dias"]);
            _babiesPerYearPerPair = ParseFloat(row["crias_al_ano_por_pareja"]);
            _traitNote = row["cuidado_y_rasgo"];
            ParseTraits(_traitNote);
        }

        // El CSV describe el rasgo en texto; estas frases son las que tienen regla en el juego.
        private static readonly (string phrase, string itemId)[] RequiredItemPhrases =
        {
            ("tierra blanda", "TierraBlanda"),
            ("roca al sol", "RocaParaAsolearse"),
            ("plataforma alta", "PlataformaAlta"),
            ("charco de barro", "CharcoDeBarro"),
            ("vegetación densa", "VegetacionDensa")
        };

        // docs/decisiones.md, 2: requisitos que el texto del CSV no nombra.
        // shortcut: van por id porque los CSV no se tocan; cuando especies.csv diga "estanque" y "árbol", se cambia por frases.
        private static readonly string[] NeedsPondByDecision = { "Capibara", "Tapir" };
        private static readonly string[] NeedsTreeByDecision = { "Ardilla", "PandaRojo", "Perezoso", "MonoCapuchino" };

        private void ParseTraits(string text)
        {
            var t = text.ToLowerInvariant();
            _requiredItems = new List<string>();
            foreach (var (phrase, itemId) in RequiredItemPhrases)
                if (t.Contains(phrase)) _requiredItems.Add(itemId);
            _needsWater = t.Contains("estanque") || Array.IndexOf(NeedsPondByDecision, _id) >= 0;
            _needsTree = Array.IndexOf(NeedsTreeByDecision, _id) >= 0;
            _hibernates = t.Contains("hiberna");
            _nocturnal = t.Contains("nocturno");
            _sadAlone = t.Contains("triste si está sola");
            _dropsAntlers = t.Contains("astas");
        }

        // "Primavera, verano y otoño" → Spring | Summer | Autumn; "Todo el año" → All.
        private static SeasonMask ParseSeasons(string text)
        {
            var t = text.ToLowerInvariant();
            if (t.Contains("todo el año")) return SeasonMask.All;
            var mask = SeasonMask.None;
            if (t.Contains("primavera")) mask |= SeasonMask.Spring;
            if (t.Contains("verano")) mask |= SeasonMask.Summer;
            if (t.Contains("otoño")) mask |= SeasonMask.Autumn;
            if (t.Contains("invierno")) mask |= SeasonMask.Winter;
            if (mask == SeasonMask.None) throw new FormatException($"Celo no reconocido: '{text}'");
            return mask;
        }

        // "1-3" → (1, 3); "1" → (1, 1).
        private static (T min, T max) ParseRange<T>(string text, Func<string, T> parse)
        {
            var parts = text.Split('-');
            if (parts.Length > 2) throw new FormatException($"Rango inválido: '{text}'");
            return (parse(parts[0]), parse(parts[parts.Length - 1]));
        }

        private static T Lookup<T>(string text, Dictionary<string, T> values)
        {
            if (values.TryGetValue(text, out var value)) return value;
            throw new FormatException($"Valor no reconocido: '{text}'");
        }

        private static float ParseFloat(string text) => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

        private static int ParseInt(string text) => int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
    }
}
