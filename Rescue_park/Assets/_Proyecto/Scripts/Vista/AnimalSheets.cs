using System.Text;

namespace RescueRanch.View
{
    /// Qué hoja de arte dibuja a cada especie: su id en minúsculas y con guion bajo (PandaRojo → animales/panda_rojo), y con
    /// _cria al final mientras no es adulta. Dos hojas se llaman distinto: el conejo es Copito, y el zorro rojo, zorro.
    public static class AnimalSheets
    {
        /// La hoja de la especie, adulta o cría.
        public static string For(string speciesId, bool baby)
        {
            var name = speciesId switch
            {
                "Conejo" => "copito",
                "ZorroRojo" => "zorro",
                _ => ToSnakeCase(speciesId)
            };
            return $"animales/{name}{(baby ? "_cria" : "")}";
        }

        private static string ToSnakeCase(string id)
        {
            var text = new StringBuilder();
            foreach (var c in id)
            {
                if (char.IsUpper(c) && text.Length > 0) text.Append('_');
                text.Append(char.ToLowerInvariant(c));
            }

            return text.ToString();
        }
    }
}
