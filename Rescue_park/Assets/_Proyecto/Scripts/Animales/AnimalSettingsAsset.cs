using UnityEngine;

namespace RescueRanch.Animals
{
    // Los ajustes de los animales, editables en el Inspector (Datos/AjustesAnimales.asset).
    [CreateAssetMenu(menuName = "Rescue Ranch/Ajustes de animales", fileName = "AjustesAnimales")]
    public class AnimalSettingsAsset : ScriptableObject
    {
        [SerializeField] private AnimalSettings _settings = new AnimalSettings();

        public AnimalSettings Settings => _settings;

        private void OnValidate() => _settings.Sanitize();
    }
}
