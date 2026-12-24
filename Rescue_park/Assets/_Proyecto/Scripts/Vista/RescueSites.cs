using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Exploration;
using RescueRanch.Game;
using RescueRanch.Missions;
using UnityEngine;

namespace RescueRanch.View
{
    /// Los animales que esperan ayuda, puestos en el mapa, y Rosa junto al de la misión.
    public sealed class RescueSites : MonoBehaviour
    {
        [SerializeField] private FieldMapView _view;
        [SerializeField] private ArtLibrary _art;
        [SerializeField] private FeelSettings _feel;
        [SerializeField] private Audio.SoundPlayer _sounds;
        [SerializeField] private CharacterView _rosa;

        private readonly List<RescueSiteView> _sites = new List<RescueSiteView>();

        private SanctuarySession _session;
        private ZoneMap _map;

        /// Los que esperan ahora.
        public IReadOnlyList<RescueSiteView> All => _sites;

        /// Los pone todos otra vez en ese mapa, los del día y los de misión.
        public void Show(SanctuarySession session, ZoneMap map)
        {
            (_session, _map) = (session, map);
            foreach (var view in _sites) Destroy(view.gameObject);
            _sites.Clear();
            _rosa.gameObject.SetActive(false);
            foreach (var site in _session.Rescues.In(Zone.Forest))
            {
                var cell = site.mission != 0 ? _map.MissionCell(site.mission) : _map.DailyCell(_session.Clock.Day, _session.Rescues.Daily.IndexOf(site));
                var view = new GameObject($"Rescate {site.speciesId}").AddComponent<RescueSiteView>();
                view.transform.SetParent(_view.transform, false);
                view.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.2f);
                var blocksPath = site.mission != 0 && site.type == RescueType.Storm;
                // Las ramas van delante de los troncos, empezando por las de más cerca.
                var pieces = blocksPath ? _map.Cells(ZoneMap.Debris).OrderBy(c => c.y).Select(c => new Vector2(c.x + 0.5f, c.y - 0.1f)).ToList() : null;
                view.Init(site, _view, _art, _feel, _sounds, pieces);
                _sites.Add(view);
                if (site.mission != 0 && !_rosa.gameObject.activeSelf) PlaceRosa(blocksPath ? pieces[0] : (Vector2)view.transform.position);
            }
        }

        /// El que espera en esa misión, o null.
        public RescueSiteView OfMission(int mission)
        {
            foreach (var view in _sites)
                if (view.Site.mission == mission) return view;
            return null;
        }

        /// El más cercano a ese punto y a qué distancia, o null si no espera nadie.
        public RescueSiteView Closest(Vector2 player, out float distance)
        {
            RescueSiteView closest = null;
            distance = float.MaxValue;
            foreach (var view in _sites)
            {
                var away = view.Distance(player);
                if (away >= distance) continue;
                (distance, closest) = (away, view);
            }

            return closest;
        }

        /// Ya está libre: deja de esperar, y su vista se despide sola.
        public void Free(RescueSiteView view)
        {
            _sites.Remove(view);
            view.SetFree();
        }

        // Rosa espera junto al animal de la misión, del lado por el que se llega.
        private void PlaceRosa(Vector2 site)
        {
            var spot = _map.SpotBeside(site);
            if (spot == null) return;
            _rosa.transform.position = spot.Value;
            _rosa.gameObject.SetActive(true);
            _rosa.Teleport();
            _view.SeeThrough.Watch(_rosa.Body);
        }
    }
}
