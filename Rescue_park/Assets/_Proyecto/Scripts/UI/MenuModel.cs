using RescueRanch.Saving;

namespace RescueRanch.UI
{
    /// Qué botones muestra el menú principal (maqueta Menu): "Continuar" solo con una partida guardada, y "Salir" salvo en
    /// la Web, donde no hay ventana que cerrar.
    public sealed class MenuModel
    {
        public bool ShowContinue { get; private set; }
        public int SavedDay { get; private set; }
        public int SavedLevel { get; private set; }
        public int SavedAnimals { get; private set; }
        public bool ShowQuit { get; private set; }
        /// La primera vez, "Nueva partida" es el botón principal y lleva el aviso de Rosa.
        public bool FirstTime => !ShowContinue;

        public static MenuModel From(SaveData saved, bool isWeb) =>
            new MenuModel
            {
                ShowContinue = saved != null,
                SavedDay = saved?.day ?? 0,
                SavedLevel = saved?.level ?? 0,
                SavedAnimals = saved?.animals?.Count ?? 0,
                ShowQuit = !isWeb
            };
    }
}
