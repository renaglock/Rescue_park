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
        private readonly List<(Vector2 spot, Vector2 size)> _others = new List<(Vector2 spot, Vector2 size)>();
        private readonly List<Vector2Int> _items = new List<Vector2Int>();
        private readonly Func<float> _random = () => UnityEngine.Random.value;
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
            _session.Editor.ItemPlaced += MakeRoom;
            Sync();
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            _session.AnimalsChanged -= Sync;
            _session.Editor.ItemMoved -= OnItemMoved;
            _session.Editor.ItemPlaced -= MakeRoom;
        }

        private void OnItemMoved(PlacedItem from, PlacedItem to)
        {
            if (to.Item.Kind == ItemKind.Enclosure) Sync();
            else MakeRoom(to);
        }

        // Al que le pusieron algo encima, o en el camino adonde va, se corre: el enfermo no pasea y se quedaría ahí.
        private void MakeRoom(PlacedItem placed)
        {
            if (placed.Item.Kind == ItemKind.Enclosure) return;
            foreach (var pair in _views)
            {
                // Settle vuelve a llenar _items con lo de su recinto.
                _items.Clear();
                AddCells(placed);
                if (RestingSpots.CrossesItem(pair.Value.view.transform.position, pair.Value.view.Spot, _items)) Settle(pair.Key, pair.Value.view);
            }
        }

        // Aparece en un lugar libre de su recinto y desde ahí pasea.
        private void Settle(AnimalState animal, AnimalView view) => view.SetHome(SpotFor(animal, view, null), v => SpotFor(animal, v, v.Spot));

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
            _views[animal] = (view, sheet, home);
            Settle(animal, view);
        }

        // Un lugar libre de su recinto, mirando dónde están o van los demás.
        private Vector2 SpotFor(AnimalState animal, AnimalView view, Vector2? from)
        {
            _others.Clear();
            foreach (var pair in _views)
                if (pair.Key != animal && pair.Key.enclosureId == animal.enclosureId) _others.Add((pair.Value.view.Spot, pair.Value.view.Size));
            var placed = _session.Care.ItemsIn(animal.enclosureId);
            _items.Clear();
            for (var i = 0; i < placed.Count; i++) AddCells(placed[i]);
            return RestingSpots.Pick(_views[animal].home, view.Size, _others, _items, _random, from);
        }

        private void AddCells(PlacedItem placed)
        {
            for (var x = 0; x < placed.Item.Width; x++)
                for (var y = 0; y < placed.Item.Height; y++) _items.Add(new Vector2Int(placed.X + x, placed.Y + y));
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
