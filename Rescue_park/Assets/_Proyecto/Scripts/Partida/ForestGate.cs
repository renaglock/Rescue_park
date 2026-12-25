using RescueRanch.Animals;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;

namespace RescueRanch.Game
{
    /// La salida del parque al bosque: el letrero del sendero, las cartas de Rosa cuando hay una misión, y la caja de transporte con
    /// el animal que todavía no tiene recinto.
    public sealed class ForestGate : MonoBehaviour
    {
        [SerializeField] private SanctuaryController _scene;
        [SerializeField] private EditModeController _editMode;
        [SerializeField] private DialogPlayer _dialog;
        [SerializeField] private ArtLibrary _art;
        [SerializeField] private Transform _sign;
        [SerializeField] private Transform _box;
        [SerializeField] private YardView _yard;

        private SpriteRenderer _passenger;
        private AnimalState _shown;
        private bool _arrived;

        /// Si hay una conversación abierta: el reloj espera.
        public bool IsTalking => _dialog.IsOpen;
        /// Dónde aparece quien vuelve del bosque.
        public Vector2 ArrivalPoint => (Vector2)_sign.position + new Vector2(0f, 1.3f);
        /// El piloto automático no lee cartas.
        public bool Muted { get; set; }

        private FieldRescues Rescues => _scene.Session.Rescues;

        private void Start()
        {
            _passenger = new GameObject("Pasajero").AddComponent<SpriteRenderer>();
            _passenger.transform.SetParent(_box, false);
            _passenger.transform.localPosition = new Vector3(0f, 0.7f);
            _passenger.sortingOrder = SpriteSort.ForY(_box.position.y) - 1;
            ShowBox();
        }

        private void Update()
        {
            ShowBox();
            var root = GameRoot.Instance;
            if (Muted || IsTalking || _scene.IsCardOpen || _scene.Session.SummaryOpen || _editMode.IsEditing || (root != null && root.IsLoading)) return;
            // Al volver con alguien, se va derecho a su recinto si ya tiene uno.
            if (!_arrived)
            {
                _arrived = true;
                if (Rescues.Boxed != null)
                {
                    House();
                    return;
                }
            }

            var mission = Rescues.TakeLetter();
            if (mission != null) _dialog.Play(mission.LetterStory, mission.AnimalName);
        }

        /// A qué distancia está la caja de transporte; infinito si no espera nadie en ella.
        public float DistanceToBox(Vector2 player) => Rescues.Boxed == null ? float.PositiveInfinity : Vector2.Distance(player, _box.position);

        /// A qué distancia está el letrero del sendero.
        public float DistanceToSign(Vector2 player) => Vector2.Distance(player, _sign.position);

        /// Sale al bosque.
        public void Leave()
        {
            if (GameRoot.Instance != null) GameRoot.Instance.EnterForest();
            else _scene.ShowNotice("Escena de prueba: para ver el bosque, abre Bosque.unity o juega desde Boot.unity");
        }

        /// Lleva al animal de la caja a su recinto, o dice cuál falta.
        public void House()
        {
            var animal = Rescues.Boxed;
            if (Rescues.House(out var finished))
            {
                _scene.Greet(animal);
                if (finished != null && finished.HomeStory != null) _dialog.Play(finished.HomeStory, animal.name);
                else _scene.ShowNotice(Texts.Get("caja_en_casa", animal.name));
                return;
            }

            var enclosure = EnclosureRules.SmallestItem(_scene.Session.Content.Species(animal.speciesId).MinEnclosure);
            _scene.ShowNotice(Texts.Get("caja_sin_recinto", animal.name, Texts.Get("objeto_" + enclosure)));
        }

        private void ShowBox()
        {
            var animal = Rescues.Boxed;
            _yard.ShowBox(animal != null);
            if (animal == _shown) return;
            _shown = animal;
            if (animal != null) _passenger.sprite = _art.Sequence(AnimalSheets.For(animal.speciesId, false), "frente_quieto")[0];
        }

        /// La misión del bosque que Rosa espera hacer, o null.
        public Missions.MissionData WaitingMission()
        {
            var missions = _scene.Session.Missions.Missions;
            for (var i = 0; i < missions.Count; i++)
                if (missions[i].Zone == Zone.Forest && Rescues.IsWaiting(missions[i])) return missions[i];
            return null;
        }
    }
}
