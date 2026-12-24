using System;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Missions;
using RescueRanch.Neighbors;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Game
{
    /// Los assets de los que sale el contenido de una partida. Los llevan Boot y las escenas que se pueden abrir solas en el Editor.
    [Serializable]
    public sealed class GameContentAssets
    {
        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private SpeciesData[] _species;
        [SerializeField] private AnimalSettingsAsset _animalSettings;
        [SerializeField] private EconomySettingsAsset _economySettings;
        [SerializeField] private LevelTable _levels;
        [SerializeField] private MissionData[] _missions;
        [SerializeField] private NeighborData[] _neighbors;

        public ItemCatalog Catalog => _catalog;
        public AnimalSettings Animals => _animalSettings.Settings;
        public EconomySettings Economy => _economySettings.Settings;

        /// Arma el contenido; falla con un mensaje claro si falta un asset.
        public GameContent Build()
        {
            if (_catalog == null || _species == null || _animalSettings == null || _economySettings == null || _levels == null || _missions == null || _neighbors == null)
                throw new InvalidOperationException("Faltan referencias al contenido: vuelve a armar las escenas (menú Rescue Ranch)");
            return new GameContent(_catalog.Items.Select(i => i.Definition), _species, _animalSettings.Settings, _economySettings.Settings, _levels, _missions, _neighbors);
        }
    }
}
