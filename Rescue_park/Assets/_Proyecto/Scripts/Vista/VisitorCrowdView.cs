using System.Collections.Generic;
using RescueRanch.Game;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.View
{
    /// Dibuja a los visitantes que caminan por el parque, con los 4 aspectos de la semilla. Reusa los que se van. Al caminar
    /// rebotan un poco, y cuando se paran a mirar algo una burbuja muestra lo que les gustó o lo que les faltó.
    public class VisitorCrowdView : MonoBehaviour
    {
        [SerializeField] private ArtLibrary _art;
        [Tooltip("Cuántos aspectos de visitante hay (personajes/visitante_1 a _N)")]
        [SerializeField] private int _looks = 4;
        [SerializeField] private FeelSettings _feel;

        // Cada visitante conserva su vista (y su ropa) mientras está; al irse, su vista vuelve al pozo.
        private readonly Dictionary<Visitor, Slot> _slots = new Dictionary<Visitor, Slot>();
        private readonly Stack<Slot> _free = new Stack<Slot>();
        private readonly List<Visitor> _gone = new List<Visitor>();
        private int _created;
        private int _frame;
        private SanctuarySession _session;
        private Transform _root;

        /// Cuántos visitantes se ven ahora.
        public int ActiveCount { get; private set; }
        /// Cuántas burbujas se ven ahora.
        public int VisibleIcons { get; private set; }

        /// Conecta la vista con los visitantes de la partida.
        public void Bind(SanctuarySession session) => _session = session;

        private void LateUpdate()
        {
            if (_session == null) return;
            if (_root == null)
            {
                _root = new GameObject("Visitantes").transform;
                _root.SetParent(transform, false);
            }

            var visitors = _session.Crowd.Visitors;
            _frame++;
            VisibleIcons = 0;
            for (var i = 0; i < visitors.Count; i++)
                if (Draw(visitors[i])) VisibleIcons++;
            ReleaseGone();
            ActiveCount = visitors.Count;
        }

        // Ubica al visitante, lo hace rebotar al caminar y anima su burbuja. Devuelve si la burbuja se ve.
        private bool Draw(Visitor visitor)
        {
            // Los pies van un poco bajo el centro de la casilla del camino.
            var position = new Vector3(visitor.Position.x + 0.5f, visitor.Position.y + 0.3f, 0f);
            if (!_slots.TryGetValue(visitor, out var slot))
            {
                slot = _free.Count > 0 ? _free.Pop() : NewSlot();
                slot.View.gameObject.SetActive(true);
                slot.View.transform.localPosition = position;
                slot.View.Teleport();
                slot.IconAge = float.MaxValue;
                _slots[visitor] = slot;
            }

            slot.Frame = _frame;
            slot.View.transform.localPosition = position;
            var bob = slot.View.IsWalking ? Feel.Bob(Time.time + slot.Number * 0.17f, _feel.bobSpeed, _feel.bobHeight) : 0f;
            slot.View.Body.transform.localPosition = new Vector3(0f, bob, 0f);
            // La burbuja sale al empezar a mirar y se apaga solo.
            if (!visitor.IsLooking) slot.IconAge = float.MaxValue;
            else if (slot.IconAge == float.MaxValue)
            {
                slot.IconAge = 0f;
                slot.Icon.sprite = _art.Get("efectos/visitantes", IconOf(_session.FeelingOf(visitor)));
            }

            if (slot.IconAge < float.MaxValue) slot.IconAge += Time.deltaTime;
            var (rise, alpha) = Feel.Reaction(slot.IconAge, _feel.likeSeconds, 0.5f);
            slot.Icon.enabled = slot.IconAge < _feel.likeSeconds;
            if (!slot.Icon.enabled) return false;
            slot.Icon.transform.localPosition = new Vector3(0f, 1.6f + rise, 0f);
            slot.Icon.color = new Color(1f, 1f, 1f, alpha);
            return true;
        }

        private static string IconOf(VisitorFeeling feeling) =>
            feeling switch
            {
                VisitorFeeling.LikesAnimals => "gusta_animales",
                VisitorFeeling.LikesSeats => "gusta_asiento",
                VisitorFeeling.LikesFood => "gusta_comida",
                VisitorFeeling.LikesToilet => "gusta_bano",
                VisitorFeeling.LikesShop => "gusta_tienda",
                VisitorFeeling.LikesView => "gusta_vista",
                VisitorFeeling.MissesHappyAnimals => "falta_animales",
                VisitorFeeling.MissesSeats => "falta_asiento",
                VisitorFeeling.MissesFood => "falta_comida",
                VisitorFeeling.MissesToilet => "falta_bano",
                _ => "falta_basurero"
            };

        // Los que no aparecieron en este cuadro ya se fueron: su vista vuelve al pozo.
        private void ReleaseGone()
        {
            _gone.Clear();
            foreach (var pair in _slots)
                if (pair.Value.Frame != _frame) _gone.Add(pair.Key);
            foreach (var visitor in _gone)
            {
                _slots[visitor].View.gameObject.SetActive(false);
                _free.Push(_slots[visitor]);
                _slots.Remove(visitor);
            }
        }

        private Slot NewSlot()
        {
            var go = new GameObject("Visitante");
            go.transform.SetParent(_root, false);
            var view = go.AddComponent<CharacterView>();
            view.Init(_art, $"personajes/visitante_{_created % _looks + 1}");
            var icon = new GameObject("Ícono").AddComponent<SpriteRenderer>();
            icon.transform.SetParent(go.transform, false);
            icon.sortingOrder = SpriteSort.Overlay;
            icon.enabled = false;
            return new Slot { View = view, Icon = icon, Number = _created++, IconAge = float.MaxValue };
        }

        private sealed class Slot
        {
            public CharacterView View;
            public SpriteRenderer Icon;
            public int Number;
            public float IconAge;
            public int Frame;
        }
    }
}
