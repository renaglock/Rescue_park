using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// Los textos del jugador salen de la tabla UI de Localization (RNF-09). En el UXML, un texto que empieza con @ es una
    /// clave: Localize la cambia por el texto. Los nombres de los botones ([accion]) los pone ControlHints. La tabla se precarga al iniciar Localization (Boot espera a que termine).
    public static class Texts
    {
        public const string Table = "UI";

        public static string Get(string key) => ControlHints.Resolve(Raw(key), ControlHints.Current, Raw);

        private static string Raw(string key) => LocalizationSettings.StringDatabase.GetLocalizedString(Table, key);

        public static string Get(string key, params object[] args) => string.Format(Get(key), args);

        /// Si ese texto dice qué hace el botón de acción.
        public static bool HasAction(string key) => Raw(key) is var text && (text.Contains("[accion]") || text.Contains("[Manten]"));

        /// Cambia las claves @ de los textos del árbol por su texto.
        public static void Localize(VisualElement root) =>
            root.Query<TextElement>().ForEach(element =>
            {
                if (element.text != null && element.text.StartsWith('@')) element.text = Get(element.text.Substring(1));
            });
    }
}
