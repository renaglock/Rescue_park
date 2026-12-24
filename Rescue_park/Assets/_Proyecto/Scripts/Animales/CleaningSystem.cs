using System;
using System.Collections.Generic;

namespace RescueRanch.Animals
{
    // Heces por recinto: los animales las dejan con el tiempo y la pala las recoge de a una.
    // Solo cuenta cuántas hay; dónde se dibujan lo decide la escena.
    public class CleaningSystem
    {
        private readonly AnimalSettings _settings;
        private readonly Dictionary<int, int> _poops = new Dictionary<int, int>();

        // Recinto y cantidad nueva.
        public event Action<int, int> PoopsChanged;

        public CleaningSystem(AnimalSettings settings)
        {
            _settings = settings;
        }

        public IReadOnlyDictionary<int, int> AllPoops => _poops;

        public int PoopsIn(int enclosureId) => _poops.TryGetValue(enclosureId, out var n) ? n : 0;

        public bool IsDirty(int enclosureId) => PoopsIn(enclosureId) >= _settings.dirtyFromPoops;

        /// Qué tan limpio está, de 100 a 0: 50 es justo cuando empieza a estar sucio.
        public float Cleanliness(int enclosureId) => Math.Max(0f, 100f - 50f * PoopsIn(enclosureId) / Math.Max(1, _settings.dirtyFromPoops));

        public void Advance(IReadOnlyList<AnimalState> animals, float days)
        {
            // for y no foreach: se llama en cada cuadro, y el foreach sobre la interfaz crea un enumerador nuevo cada vez.
            for (var i = 0; i < animals.Count; i++)
            {
                var animal = animals[i];
                if (animal.enclosureId == 0 || animal.inClinic) continue;
                // GDD: el ordenado ensucia la mitad.
                var interval = _settings.poopIntervalDays * (animal.personality == Personality.Tidy ? 2f : 1f);
                if (interval <= 0f) continue; // un ajuste en 0 colgaría el bucle; Sanitize lo evita en el Inspector
                animal.daysSincePoop += days;
                while (animal.daysSincePoop >= interval)
                {
                    animal.daysSincePoop -= interval;
                    SetPoops(animal.enclosureId, PoopsIn(animal.enclosureId) + 1);
                }
            }
        }

        public bool Shovel(int enclosureId)
        {
            var count = PoopsIn(enclosureId);
            if (count == 0) return false;
            SetPoops(enclosureId, count - 1);
            return true;
        }

        // También sirve para cargar la partida.
        public void SetPoops(int enclosureId, int count)
        {
            count = Math.Max(0, Math.Min(count, _settings.maxPoopsPerEnclosure));
            if (count == PoopsIn(enclosureId)) return;
            if (count == 0) _poops.Remove(enclosureId);
            else _poops[enclosureId] = count;
            PoopsChanged?.Invoke(enclosureId, count);
        }
    }
}
