using System.Collections.Generic;
using RescueRanch.Animals;
using RescueRanch.Story;
using UnityEngine;

namespace RescueRanch.Missions
{
    /// Una misión de historia como asset (Datos/Misiones): cuándo se abre, a quién se rescata, sus pasos y sus premios.
    /// Los textos van en Localization con las claves de cada paso.
    [CreateAssetMenu(menuName = "Rescue Ranch/Misión", fileName = "Mision")]
    public class MissionData : ScriptableObject
    {
        [SerializeField] private int _number;
        [SerializeField] private Zone _zone;
        [SerializeField] private MissionCondition _condition;
        [Tooltip("El nivel, la misión anterior o los animales de la selva, según la condición")]
        [SerializeField] private int _conditionValue;
        [Tooltip("Id de la especie rescatada (el de especies.csv)")]
        [SerializeField] private string _speciesId;
        [Tooltip("El nombre que le propone un vecino (guion.md)")]
        [SerializeField] private string _animalName;
        [SerializeField] private Sex _animalSex;
        [SerializeField] private RescueType _rescueType;
        [SerializeField] private MissionStep[] _steps = System.Array.Empty<MissionStep>();
        [Tooltip("Clave en Localization de la pista del misterio")]
        [SerializeField] private string _clueKey;
        [SerializeField] private int _rewardCoins;
        [Tooltip("Ids de catálogo que llegan de regalo, colocados sin costo")]
        [SerializeField] private string[] _giftItems = System.Array.Empty<string>();
        [Tooltip("Especies que se desbloquean al terminarla")]
        [SerializeField] private string[] _unlockSpecies = System.Array.Empty<string>();
        [Tooltip("Ids de catálogo que se desbloquean al terminarla (además del nivel que piden)")]
        [SerializeField] private string[] _unlockItems = System.Array.Empty<string>();
        [Tooltip("Abre el camino a la selva")]
        [SerializeField] private bool _opensJungle;
        [Tooltip("Los diálogos del guion, opcionales: la carta, al encontrar al animal, al soltarlo y al dejarlo en su recinto")]
        [SerializeField] private StoryData _letterStory;
        [SerializeField] private StoryData _findStory;
        [SerializeField] private StoryData _freeStory;
        [SerializeField] private StoryData _homeStory;

        public int Number => _number;
        public Zone Zone => _zone;
        public MissionCondition Condition => _condition;
        public int ConditionValue => _conditionValue;
        public string SpeciesId => _speciesId;
        public string AnimalName => _animalName;
        public Sex AnimalSex => _animalSex;
        public RescueType RescueType => _rescueType;
        public StoryData LetterStory => _letterStory;
        public StoryData FindStory => _findStory;
        public StoryData FreeStory => _freeStory;
        public StoryData HomeStory => _homeStory;
        public IReadOnlyList<MissionStep> Steps => _steps;
        public string ClueKey => _clueKey;
        public int RewardCoins => _rewardCoins;
        public IReadOnlyList<string> GiftItems => _giftItems;
        public IReadOnlyList<string> UnlockSpecies => _unlockSpecies;
        public IReadOnlyList<string> UnlockItems => _unlockItems;
        public bool OpensJungle => _opensJungle;

        /// Las 6 misiones del GDD ("Misiones de historia"), en orden. Las usan el creador de assets y las pruebas.
        public static List<MissionData> CreateDefaults() => new List<MissionData>
        {
            Create(1, Zone.Forest, MissionCondition.Start, 0, "Conejo", "Copito", Sex.Male, RescueType.NetOrFence, 1, 0,
                new[] { "RecintoPequeno", "Comedero", "Bebedero" }, System.Array.Empty<string>(), System.Array.Empty<string>(), false),
            Create(2, Zone.Forest, MissionCondition.Level, 2, "Tortuga", "Placa", Sex.Female, RescueType.Litter, 5, 300,
                System.Array.Empty<string>(), new[] { "Tortuga" }, System.Array.Empty<string>(), false),
            Create(3, Zone.Forest, MissionCondition.Level, 4, "PandaRojo", "Brasa", Sex.Female, RescueType.Storm, 3, 800,
                System.Array.Empty<string>(), new[] { "PandaRojo" }, new[] { "PlataformaAlta" }, true),
            Create(4, Zone.Jungle, MissionCondition.AfterMission, 3, "Coati", "Tarro", Sex.Male, RescueType.None, 1, 600,
                System.Array.Empty<string>(), new[] { "Tucan", "Capibara", "Coati" }, new[] { "AviarioMediano" }, false),
            Create(5, Zone.Jungle, MissionCondition.JungleAnimals, 3, "MonoCapuchino", "Gorro", Sex.Male, RescueType.Tracks, 1, 900,
                System.Array.Empty<string>(), new[] { "Perezoso", "Guacamayo", "MonoCapuchino" }, System.Array.Empty<string>(), false),
            Create(6, Zone.Jungle, MissionCondition.JungleAnimals, 6, "Okapi", "Niebla", Sex.Female, RescueType.Shy, 1, 1500,
                System.Array.Empty<string>(), new[] { "Tapir", "Okapi" }, new[] { "CharcoDeBarro", "VegetacionDensa" }, false)
        };

        // freeAmount: cuántas veces se repite la acción de liberar (la misión 2 pide 5 basuras y la 3, mover 3 ramas).
        private static MissionData Create(int number, Zone zone, MissionCondition condition, int conditionValue, string species, string animalName, Sex sex,
            RescueType rescue, int freeAmount, int coins, string[] gifts, string[] unlockSpecies, string[] unlockItems, bool opensJungle)
        {
            var mission = CreateInstance<MissionData>();
            mission.name = $"Mision{number}";
            mission._number = number;
            mission._zone = zone;
            mission._condition = condition;
            mission._conditionValue = conditionValue;
            mission._speciesId = species;
            mission._animalName = animalName;
            mission._animalSex = sex;
            mission._rescueType = rescue;
            mission._steps = new[]
            {
                new MissionStep(MissionStepKind.Find, 1, $"mision.{number}.encontrar"),
                new MissionStep(MissionStepKind.Free, freeAmount, $"mision.{number}.liberar"),
                new MissionStep(MissionStepKind.Bring, 1, $"mision.{number}.traer")
            };
            mission._clueKey = $"mision.{number}.pista";
            mission._rewardCoins = coins;
            mission._giftItems = gifts;
            mission._unlockSpecies = unlockSpecies;
            mission._unlockItems = unlockItems;
            mission._opensJungle = opensJungle;
            return mission;
        }
    }
}
