using System.Collections.Generic;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.View
{
    /// Dibuja a los visitantes que caminan por el parque, con los 4 aspectos de la semilla. Reusa los que se van.
    public class VisitorCrowdView : MonoBehaviour
    {
        [SerializeField] private ArtLibrary _art;
        [Tooltip("Cuántos aspectos de visitante hay (personajes/visitante_1 a _N)")]
        [SerializeField] private int _looks = 4;

        private readonly List<CharacterView> _pool = new List<CharacterView>();
        private VisitorCrowd _crowd;
        private Transform _root;

        /// Cuántos visitantes se ven ahora.
        public int ActiveCount { get; private set; }

        /// Conecta la vista con los visitantes de la partida.
        public void Bind(VisitorCrowd crowd) => _crowd = crowd;

        private void LateUpdate()
        {
            if (_crowd == null) return;
            if (_root == null)
            {
                _root = new GameObject("Visitantes").transform;
                _root.SetParent(transform, false);
            }

            var visitors = _crowd.Visitors;
            while (_pool.Count < visitors.Count)
            {
                var go = new GameObject("Visitante");
                go.transform.SetParent(_root, false);
                var view = go.AddComponent<CharacterView>();
                view.Init(_art, $"personajes/visitante_{_pool.Count % _looks + 1}");
                _pool.Add(view);
            }

            for (var i = 0; i < _pool.Count; i++)
            {
                var active = i < visitors.Count;
                if (_pool[i].gameObject.activeSelf != active) _pool[i].gameObject.SetActive(active);
                // Los pies van un poco bajo el centro de la casilla del camino.
                if (active) _pool[i].transform.localPosition = new Vector3(visitors[i].Position.x + 0.5f, visitors[i].Position.y + 0.3f, 0f);
            }

            ActiveCount = visitors.Count;
        }
    }
}
