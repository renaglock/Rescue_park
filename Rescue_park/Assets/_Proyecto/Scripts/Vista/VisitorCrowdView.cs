using System.Collections.Generic;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.View
{
    /// Dibuja a los visitantes que caminan por el parque, con los 4 aspectos de la semilla. Reusa los que se van. Al caminar
    /// rebotan un poco, y cuando se paran a mirar algo les sale un corazón.
    public class VisitorCrowdView : MonoBehaviour
    {
        [SerializeField] private ArtLibrary _art;
        [Tooltip("Cuántos aspectos de visitante hay (personajes/visitante_1 a _N)")]
        [SerializeField] private int _looks = 4;
        [SerializeField] private FeelSettings _feel;

        private readonly List<CharacterView> _pool = new List<CharacterView>();
        private readonly List<SpriteRenderer> _icons = new List<SpriteRenderer>();
        private readonly List<Visitor> _shown = new List<Visitor>();
        private readonly List<float> _iconAge = new List<float>();
        private VisitorCrowd _crowd;
        private Transform _root;

        /// Cuántos visitantes se ven ahora.
        public int ActiveCount { get; private set; }
        /// Cuántos corazones se ven ahora.
        public int VisibleIcons { get; private set; }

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
                var icon = new GameObject("Ícono").AddComponent<SpriteRenderer>();
                icon.transform.SetParent(go.transform, false);
                icon.sprite = _art.Get("efectos/iconos", "corazon");
                icon.sortingOrder = SpriteSort.Overlay;
                icon.enabled = false;
                _icons.Add(icon);
                _shown.Add(null);
                _iconAge.Add(float.MaxValue);
            }

            VisibleIcons = 0;
            for (var i = 0; i < _pool.Count; i++)
            {
                var active = i < visitors.Count;
                if (_pool[i].gameObject.activeSelf != active) _pool[i].gameObject.SetActive(active);
                // Los pies van un poco bajo el centro de la casilla del camino.
                if (!active) continue;
                var visitor = visitors[i];
                _pool[i].transform.localPosition = new Vector3(visitor.Position.x + 0.5f, visitor.Position.y + 0.3f, 0f);
                var bob = _pool[i].IsWalking ? Feel.Bob(Time.time + i * 0.17f, _feel.bobSpeed, _feel.bobHeight) : 0f;
                _pool[i].Body.transform.localPosition = new Vector3(0f, bob, 0f);
                // El lugar del pozo puede pasar a otro visitante cuando uno se va: el ícono es de quien está ahora.
                if (_shown[i] != visitor) _iconAge[i] = float.MaxValue;
                else if (visitor.IsLooking && _iconAge[i] == float.MaxValue) _iconAge[i] = 0f;
                if (!visitor.IsLooking) _iconAge[i] = float.MaxValue;
                _shown[i] = visitor;
                _iconAge[i] += _iconAge[i] < float.MaxValue ? Time.deltaTime : 0f;
                var (rise, alpha) = Feel.Reaction(_iconAge[i], _feel.likeSeconds, 0.5f);
                _icons[i].enabled = _iconAge[i] < _feel.likeSeconds;
                if (!_icons[i].enabled) continue;
                VisibleIcons++;
                _icons[i].transform.localPosition = new Vector3(0f, 1.6f + rise, 0f);
                _icons[i].color = new Color(1f, 1f, 1f, alpha);
            }

            ActiveCount = visitors.Count;
        }
    }
}
