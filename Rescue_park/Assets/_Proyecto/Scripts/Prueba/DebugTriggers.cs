#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Game;
using RescueRanch.Sanctuary;

namespace RescueRanch.Playtest
{
    /// Los botones del panel F3 que provocan cada cosa del parque al tiro, sin esperar días. Solo para probar.
    public sealed class DebugTriggers
    {
        private readonly SanctuaryController _scene;

        public DebugTriggers(SanctuaryController scene)
        {
            _scene = scene != null ? scene : throw new ArgumentNullException(nameof(scene));
            All = new (string, Action)[] { ("Copito sin recinto", LosePen) };
        }

        /// El nombre de cada botón y lo que provoca.
        public IReadOnlyList<(string label, Action run)> All { get; }

        // Copito de vuelta en la caja y sin recinto. Solo el primer día, que es cuando Rosa lo nota.
        private void LosePen()
        {
            var session = _scene.Session;
            if (session.FirstDay.Step == FirstDayStep.None) return;
            foreach (var animal in session.Animals) animal.enclosureId = 0;
            foreach (var pen in session.Grid.Placements.Where(p => p.Item.Kind == ItemKind.Enclosure).ToList())
            {
                foreach (var item in session.Grid.ItemsInEnclosure(pen.Id).ToList()) session.Editor.Remove(item.Id);
                session.Editor.Remove(pen.Id);
            }

            // No tiene a dónde ir, pero avisa a las vistas que volvió a la caja.
            session.Rescues.House();
        }
    }
}
#endif
