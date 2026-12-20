using System;
using System.Collections.Generic;
using System.Linq;

namespace RescueRanch.Inventory
{
    /// Los regalos de amistad que el jugador tiene sin colocar (decisiones.md, 12). Se colocan sin pagar y, al quitarlos,
    /// vuelven aquí sin dar monedas.
    public class GiftInventory
    {
        private readonly SortedDictionary<string, int> _counts = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// Cambió la cantidad de un regalo: el id y cuántos quedan.
        public event Action<string, int> Changed;

        /// Cuántos de ese regalo hay sin colocar.
        public int Count(string itemId) => itemId != null && _counts.TryGetValue(itemId, out var count) ? count : 0;

        /// Guarda un regalo: llega con el cuarto corazón o vuelve al quitarlo del parque.
        public void Add(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) throw new ArgumentException("El regalo necesita un id", nameof(itemId));
            _counts[itemId] = Count(itemId) + 1;
            Changed?.Invoke(itemId, _counts[itemId]);
        }

        /// Saca uno para colocarlo; false si no queda.
        public bool TryTake(string itemId)
        {
            var count = Count(itemId);
            if (count == 0) return false;
            if (count == 1) _counts.Remove(itemId);
            else _counts[itemId] = count - 1;
            Changed?.Invoke(itemId, count - 1);
            return true;
        }

        /// Para el guardado: un id por regalo, en orden.
        public string[] ToArray() => _counts.SelectMany(kv => Enumerable.Repeat(kv.Key, kv.Value)).ToArray();

        /// Carga lo guardado y descarta lo que no es un regalo. Devuelve cuántos descartó.
        public int Load(IEnumerable<string> saved, Func<string, bool> isGift)
        {
            if (isGift == null) throw new ArgumentNullException(nameof(isGift));
            _counts.Clear();
            var dropped = 0;
            foreach (var id in saved ?? Enumerable.Empty<string>())
                if (!string.IsNullOrEmpty(id) && isGift(id)) _counts[id] = Count(id) + 1;
                else dropped++;
            return dropped;
        }
    }
}
