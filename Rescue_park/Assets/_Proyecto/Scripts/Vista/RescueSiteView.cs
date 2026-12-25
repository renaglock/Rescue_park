using System.Collections.Generic;
using RescueRanch.Audio;
using RescueRanch.Missions;
using UnityEngine;

namespace RescueRanch.View
{
    /// Un animal que espera ayuda: él, y la red, la basura o las ramas que hay que sacar.
    public sealed class RescueSiteView : MonoBehaviour
    {
        private const float GoodbyeSeconds = 1.1f;

        /// Dónde va la basura o las ramas alrededor del animal, en casillas.
        public static readonly IReadOnlyList<Vector2> Around = new[]
        {
            new Vector2(1.1f, 0.2f), new Vector2(-1.1f, 0.3f), new Vector2(0.6f, -0.7f), new Vector2(-0.6f, -0.8f), new Vector2(0.1f, 1f)
        };

        private readonly List<SpriteRenderer> _pieces = new List<SpriteRenderer>();
        private AnimalView _animal;
        private SoundPlayer _sounds;

        public RescueSite Site { get; private set; }

        /// Arma el lugar. pieceCells: dónde van las ramas si cierran un paso del mapa; null = alrededor del animal.
        public void Init(RescueSite site, FieldMapView map, ArtLibrary art, FeelSettings feel, SoundPlayer sounds, IReadOnlyList<Vector2> pieceCells)
        {
            (Site, _sounds) = (site, sounds);
            var sheet = AnimalSheets.For(site.speciesId, false);
            _animal = new GameObject(site.speciesId).AddComponent<AnimalView>();
            _animal.transform.SetParent(transform, false);
            _animal.Init(null, art, sheet, feel, sounds);
            map.SeeThrough.Watch(_animal.Body);
            Vector2 center = transform.position;
            if (site.type == RescueType.Litter || site.type == RescueType.Storm)
            {
                for (var i = 0; i < site.Left; i++)
                {
                    var frame = site.type == RescueType.Storm ? "ramas_caidas" : i % 2 == 0 ? "bolsa" : "botellas";
                    _pieces.Add(map.UsefulProp(frame, art.Get("objetos/rescate", frame), pieceCells != null ? pieceCells[i % pieceCells.Count] : center + Around[i]));
                }

                return;
            }

            var large = art.DrawnSize(sheet).x >= AnimalView.LargeFrom;
            var net = map.Prop("Red", art.Get(large ? "objetos/red_32" : "objetos/rescate", "red"), center, false);
            net.sortingOrder++; // encima del animal
            _pieces.Add(net);
        }

        /// A qué distancia está lo más cercano que se puede ayudar: la red, una basura o una rama.
        public float Distance(Vector2 player)
        {
            var piece = Nearest(player);
            return Vector2.Distance(player, piece != null ? piece.transform.position : transform.position);
        }

        /// Saca la pieza más cercana al jugador.
        public void RemoveNearest(Vector2 player)
        {
            var piece = Nearest(player);
            if (piece == null) return;
            _pieces.Remove(piece);
            Destroy(piece.gameObject);
        }

        /// Quedó libre: se pone feliz y sube a la caja.
        public void SetFree()
        {
            _animal.React("corazon", false);
            if (_sounds != null) _sounds.PlayVoice(Site.speciesId);
            Destroy(gameObject, GoodbyeSeconds);
        }

        private void OnDestroy()
        {
            foreach (var piece in _pieces)
                if (piece != null) Destroy(piece.gameObject);
        }

        private SpriteRenderer Nearest(Vector2 player)
        {
            SpriteRenderer nearest = null;
            var best = float.MaxValue;
            foreach (var piece in _pieces)
            {
                var distance = ((Vector2)piece.transform.position - player).sqrMagnitude;
                if (distance >= best) continue;
                (best, nearest) = (distance, piece);
            }

            return nearest;
        }
    }
}
