using System;
using System.Collections.Generic;
using RescueRanch.Animals;
using RescueRanch.Game;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.View
{
    /// Una vista por cada animal alojado, con el dibujo de su especie y su edad. Los de la caja de transporte y los que están en
    /// la clínica no se ven. Solo escucha eventos.
    public sealed class AnimalsView : MonoBehaviour
    {
        [SerializeField] private ArtLibrary _art;
        [SerializeField] private FeelSettings _feel;
        [SerializeField] private Audio.SoundPlayer _sounds;

        private readonly Dictionary<AnimalState, (AnimalView view, string sheet, Rect home)> _views =
            new Dictionary<AnimalState, (AnimalView view, string sheet, Rect home)>();
        private readonly List<AnimalState> _gone = new List<AnimalState>();
        private SanctuarySession _session;
        private bool _subscribed;

        /// Cuántos animales se ven.
        public int Count => _views.Count;

        /// Conecta la vista con la partida y los dibuja a todos.
        public void Bind(SanctuarySession session)
        {
            Unsubscribe();
            _session = session;
            if (isActiveAndEnabled) Subscribe();
        }

        /// La vista del animal, o null si no se ve.
        public AnimalView ViewOf(AnimalState animal) => animal != null && _views.TryGetValue(animal, out var entry) ? entry.view : null;

        /// El animal más cercano a ese punto, a distance casillas o menos; null si no hay. needyFirst: antes, los que piden algo.
        public AnimalState Nearest(Vector2 point, float distance, bool needyFirst = false)
        {
            if (needyFirst && Nearest(distance, v => v.Need != AnimalNeed.None ? Vector2.Distance(point, v.transform.position) : float.PositiveInfinity) is { } needy) return needy;
            return Nearest(distance, v => Vector2.Distance(point, v.transform.position));
        }

        /// El animal dibujado en ese punto, contando su burbuja y con ese margen; null si no hay.
        public AnimalState Touched(Vector2 point, float margin) => Nearest(margin, v => v.DistanceTo(point));

        private AnimalState Nearest(float distance, Func<AnimalView, float> distanceTo)
        {
            AnimalState nearest = null;
            foreach (var pair in _views)
            {
                var d = distanceTo(pair.Value.view);
                if (d > distance) continue;
                (nearest, distance) = (pair.Key, d);
            }

            return nearest;
        }

        // La partida vive en GameRoot más que esta vista: se suscribe mientras está activa (docs/calidad.md).
        private void OnEnable()
        {
            if (_session != null) Subscribe();
        }

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            _session.AnimalsChanged += Sync;
            _session.Editor.ItemMoved += OnItemMoved;
            Sync();
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            _session.AnimalsChanged -= Sync;
            _session.Editor.ItemMoved -= OnItemMoved;
        }

        private void OnItemMoved(PlacedItem from, PlacedItem to)
        {
            if (to.Item.Kind == ItemKind.Enclosure) Sync();
        }

        private void Sync()
        {
            _gone.Clear();
            _gone.AddRange(_views.Keys);
            foreach (var animal in _session.Animals)
            {
                var enclosure = animal.inClinic ? null : _session.Grid.GetPlacement(animal.enclosureId);
                if (enclosure == null) continue;
                _gone.Remove(animal);
                Show(animal, new Rect(enclosure.X, enclosure.Y, enclosure.Item.Width, enclosure.Item.Height));
            }

            foreach (var animal in _gone)
            {
                Destroy(_views[animal].view.gameObject);
                _views.Remove(animal);
            }
        }

        private void Show(AnimalState animal, Rect home)
        {
            var sheet = AnimalSheets.For(animal.speciesId, !BreedingRules.IsAdult(animal, _session.Content.Species(animal.speciesId)));
            var known = _views.TryGetValue(animal, out var entry);
            if (known && entry.sheet == sheet && entry.home == home) return;
            // Una cría que creció cambia de dibujo.
            if (known && entry.sheet != sheet)
            {
                Destroy(entry.view.gameObject);
                known = false;
            }

            var view = known ? entry.view : Create(animal, sheet);
            view.SetHome(home);
            _views[animal] = (view, sheet, home);
        }

        private AnimalView Create(AnimalState animal, string sheet)
        {
            var go = new GameObject($"Animal {animal.name}");
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<AnimalView>();
            view.Init(animal, _art, sheet, _feel, _sounds, _session.Care.NeedOf);
            return view;
        }
    }
}
