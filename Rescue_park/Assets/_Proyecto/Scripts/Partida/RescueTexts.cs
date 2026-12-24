using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Missions;
using RescueRanch.UI;

namespace RescueRanch.Game
{
    /// Los textos de los rescates del día (guion.md, "Textos al rescatar") y los nombres que se proponen.
    public static class RescueTexts
    {
        /// Al encontrarlo o al soltarlo: {0} es «un erizo», {1} «el erizo» y {2} «El erizo».
        public static string Get(string moment, RescueSite site)
        {
            var the = Texts.Get("el_" + site.speciesId);
            return Texts.Get($"rescate_{moment}_{site.type}", Texts.Get("un_" + site.speciesId), the, char.ToUpperInvariant(the[0]) + the.Substring(1));
        }

        /// Un nombre de la lista (separada por comas) que nadie use todavía; si se acabaron, uno con número.
        public static string PickName(string names, ICollection<string> used, int seed)
        {
            var all = names.Split(',').Select(n => n.Trim()).Where(n => n.Length > 0).ToList();
            if (all.Count == 0) throw new ArgumentException("La lista de nombres está vacía", nameof(names));
            for (var i = 0; ; i++)
            {
                var name = all[(seed + i) % all.Count] + (i < all.Count ? "" : $" {i / all.Count + 1}");
                if (!used.Contains(name)) return name;
            }
        }

        /// Le pone nombre a un animal recién rescatado, sin repetir el de otro del santuario.
        public static void Name(AnimalState animal, IEnumerable<AnimalState> all)
        {
            if (!string.IsNullOrEmpty(animal.name)) return;
            animal.name = PickName(Texts.Get("nombres_" + animal.sex), all.Select(a => a.name).ToList(), animal.id * 7);
        }
    }
}
