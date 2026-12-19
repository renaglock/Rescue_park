using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// Los ajustes de la economía, editables en el Inspector (Datos/AjustesEconomia.asset).
    [CreateAssetMenu(menuName = "Rescue Ranch/Ajustes de economía", fileName = "AjustesEconomia")]
    public class EconomySettingsAsset : ScriptableObject
    {
        [SerializeField] private EconomySettings _settings = new EconomySettings();

        /// Los números de la economía.
        public EconomySettings Settings => _settings;

        private void OnValidate() => _settings.Sanitize();
    }
}
