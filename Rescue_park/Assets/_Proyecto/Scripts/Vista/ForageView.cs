using System.Collections.Generic;
using RescueRanch.Core;
using RescueRanch.Exploration;
using RescueRanch.Inventory;
using UnityEngine;

namespace RescueRanch.View
{
    /// Dibuja en el mapa lo que se puede recoger hoy (ForageLayout). Al arbusto sin bayas le queda el arbusto.
    public sealed class ForageView : MonoBehaviour
    {
        private const string Objects = "objetos/objetos", Small = "objetos/bosque_chicos";

        [SerializeField] private FieldMapView _map;
        [SerializeField] private ArtLibrary _art;

        private readonly Dictionary<ForageSpot, GameObject> _drawn = new Dictionary<ForageSpot, GameObject>();

        private Season _season;

        /// Dibuja todos los lugares otra vez, con el dibujo de esa estación.
        public void Show(ForageLayout layout, Season season)
        {
            _season = season;
            foreach (var drawn in _drawn.Values) Destroy(drawn);
            _drawn.Clear();
            foreach (var spot in layout.Spots) Refresh(spot);
        }

        /// Vuelve a dibujar un lugar, con algo o vacío.
        public void Refresh(ForageSpot spot)
        {
            if (_drawn.TryGetValue(spot, out var old)) Destroy(old);
            _drawn.Remove(spot);
            var (sheet, frame) = Drawing(spot);
            if (frame == null) return;
            var sprite = _art.Get(_art.ForSeason(sheet, _season), frame);
            _drawn[spot] = (spot.IsReady ? _map.UsefulProp(frame, sprite, spot.Position) : _map.Prop(frame, sprite, spot.Position)).gameObject;
        }

        private static (string sheet, string frame) Drawing(ForageSpot spot) => spot.Forage switch
        {
            Forage.Berry => (Objects, spot.IsReady ? "arbusto_bayas" : "arbusto"),
            _ when !spot.IsReady => (null, null),
            Forage.Herb => (Small, "hierba_medicinal"),
            Forage.Branch => (Small, "rama"),
            _ => (Small, "piedra")
        };
    }
}
