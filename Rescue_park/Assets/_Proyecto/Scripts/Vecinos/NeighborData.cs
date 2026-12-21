using System.Collections.Generic;
using RescueRanch.Inventory;
using UnityEngine;

namespace RescueRanch.Neighbors
{
    /// Un vecino como asset (Datos/Vecinos): sus 6 encargos en orden y el objeto exclusivo que regala con 4 corazones.
    [CreateAssetMenu(menuName = "Rescue Ranch/Vecino", fileName = "Vecino")]
    public class NeighborData : ScriptableObject
    {
        [SerializeField] private Neighbor _neighbor;
        [SerializeField] private Errand[] _errands = System.Array.Empty<Errand>();
        [Tooltip("Id del regalo exclusivo de los 4 corazones (un regalo del catálogo, ver ItemData.CreateGifts)")]
        [SerializeField] private string _exclusiveItem;
        [Tooltip("GDD: la escena de 5 corazones espera su momento en la historia (Tito, nivel 3; Rosa, la Reserva)")]
        [SerializeField] private int _fifthHeartLevel = 1;

        public Neighbor Neighbor => _neighbor;
        public IReadOnlyList<Errand> Errands => _errands;
        public string ExclusiveItem => _exclusiveItem;
        public int FifthHeartLevel => _fifthHeartLevel;

        /// Rosa, Ana y Tito con los encargos del GDD, en ese orden. Los usan el creador de assets y las pruebas.
        public static List<NeighborData> CreateDefaults() => new List<NeighborData>
        {
            Create(Neighbor.Rosa, "BancaTallada", 5,
                Deliver(Forage.Branch, 5), Task(3), Task(1), Task(1), Deliver(Forage.Stone, 4), Task(1)),
            Create(Neighbor.Ana, "FuenteParaAves", 1,
                Deliver(Forage.Herb, 3), Task(1), Task(3), Task(1), Task(3), Task(3)),
            Create(Neighbor.Tito, "CarritoDeHelados", 3,
                Deliver(Forage.Berry, 4), Deliver(Forage.Stone, 4), Task(3), Task(1), Task(3), Task(1))
        };

        private static Errand Deliver(Forage forage, int amount) => new Errand(ErrandKind.Deliver, forage, amount, null);
        private static Errand Task(int amount) => new Errand(ErrandKind.Task, Forage.Berry, amount, null);

        private static NeighborData Create(Neighbor neighbor, string exclusiveItem, int fifthHeartLevel, params Errand[] errands)
        {
            var data = CreateInstance<NeighborData>();
            data.name = neighbor.ToString();
            data._neighbor = neighbor;
            data._exclusiveItem = exclusiveItem;
            data._fifthHeartLevel = fifthHeartLevel;
            for (var i = 0; i < errands.Length; i++) errands[i].textKey = $"vecino.{neighbor.ToString().ToLowerInvariant()}.encargo.{i + 1}";
            data._errands = errands;
            return data;
        }
    }
}
