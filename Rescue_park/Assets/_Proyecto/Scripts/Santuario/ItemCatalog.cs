using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// Todos los objetos del catálogo (Datos/Catalogo.asset). Lo llena Rescue Ranch > Importar catálogo.
    [CreateAssetMenu(menuName = "Rescue Ranch/Catálogo", fileName = "Catalogo")]
    public class ItemCatalog : ScriptableObject
    {
        [SerializeField] private List<ItemData> _items = new List<ItemData>();

        private Dictionary<string, ItemData> _byId;

        /// Los objetos en el orden del CSV y, al final, los regalos de amistad.
        public IReadOnlyList<ItemData> Items => _items;

        /// Lo que se vende en el modo edición: todo menos los regalos de amistad (decisiones.md, 12).
        public IEnumerable<ItemData> ForSale => _items.Where(i => i != null && !i.IsGift);

        /// El objeto con ese id, o null. Sirve para cargar la partida.
        public ItemData Find(string id)
        {
            if (_byId == null)
            {
                _byId = new Dictionary<string, ItemData>();
                foreach (var item in _items)
                    if (item != null) _byId[item.Id] = item;
            }

            return id != null && _byId.TryGetValue(id, out var found) ? found : null;
        }

        /// La definición que usa la grilla para ese id, o null (la firma que pide SaveGame.Restore).
        public ItemDefinition FindDefinition(string id)
        {
            var item = Find(id);
            return item == null ? null : item.Definition;
        }

        /// Reemplaza la lista; solo para el importador.
        public void SetItems(IEnumerable<ItemData> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            _items = new List<ItemData>(items);
            _byId = null;
        }

        private void OnValidate() => _byId = null;
    }
}
