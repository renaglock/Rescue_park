using System;
using RescueRanch.Animals;
using RescueRanch.Audio;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RescueRanch.View
{
    /// Dibuja a un animal con su sombra, ordenado por su Y. Pasea por su recinto (el conejo, a saltos), a veces se para a comer, y
    /// al cuidarlo le sale un corazón, una nota o una gota. Lo que necesita lo pide con una burbuja. Enfermo se queda quieto. Los tiempos salen de FeelSettings.
    public class AnimalView : MonoBehaviour
    {
        private const string Icons = "efectos/iconos";
        private const string Idle = "frente_quieto";
        // Más baja que lo que hace el jugador: se oye en cada cuidado.
        private const float VoiceVolume = 0.6f;
        /// Desde este ancho, en casillas, lleva la sombra y la red grandes.
        public const float LargeFrom = 1f;

        [SerializeField] private ArtLibrary _art;
        [SerializeField] private string _sheet = "animales/copito";
        [SerializeField] private FeelSettings _feel;
        [SerializeField] private SoundPlayer _sounds;
        [SerializeField] private float _idleFps = 2f;
        [SerializeField] private float _moveFps = 8f;

        private enum State
        {
            Resting,
            Hopping,
            Eating,
            Happy
        }

        private AnimalState _animal;
        private Func<AnimalState, AnimalNeed> _needOf;
        private Sprite[] _idle, _walk, _eat, _happy;
        private bool _hops;
        private SpriteRenderer _body, _icon;
        private Func<AnimalView, Vector2> _pickSpot;
        private State _state;
        private float _time, _stateLeft, _iconAge = float.MaxValue;
        private Vector2 _from, _to, _ground;
        private float _hopProgress, _hopSeconds;
        // Lo que hará al llegar si lo cuidaron por el camino; Resting = nada.
        private State _onArrival = State.Resting;

        /// Si está paseando, comiendo o feliz (para las pruebas).
        public string StateName => _state.ToString();
        /// El renderer del cuerpo.
        public SpriteRenderer Body => _body;
        public bool IconVisible => _icon != null && _icon.enabled;

        /// Lo que ocupa su dibujo, en casillas.
        public Vector2 Size { get; private set; }
        /// Dónde está parado, o hacia dónde va si está paseando.
        public Vector2 Spot => _state == State.Hopping ? _to : _ground;

        /// Lo que pide su burbuja ahora.
        public AnimalNeed Need => _needOf == null || _animal == null ? AnimalNeed.None : _needOf(_animal);

        /// A cuántas casillas está ese punto del dibujo del animal, de los pies a la punta de su burbuja.
        public float DistanceTo(Vector2 point)
        {
            var feet = (Vector2)transform.position;
            var top = feet.y + Size.y + (_icon.enabled ? _icon.bounds.size.y : 0f);
            return Vector2.Distance(point, new Vector2(feet.x, Mathf.Clamp(point.y, feet.y, top)));
        }

        /// Para los que se crean por código (AnimalsView): el animal, su hoja, los ajustes y quién sabe lo que necesita (null: no pide nada).
        public void Init(AnimalState animal, ArtLibrary art, string sheet, FeelSettings feel, SoundPlayer sounds, Func<AnimalState, AnimalNeed> needOf = null)
        {
            _needOf = needOf;
            (_animal, _art, _sheet, _feel, _sounds) = (animal, art, sheet, feel, sounds);
            Build();
        }

        private void Awake()
        {
            if (_art != null) Build();
        }

        private void Build()
        {
            if (_body != null) return;
            _hops = _art.HasSequence(_sheet, "lado_salta");
            _idle = _art.Sequence(_sheet, Idle);
            _walk = _art.Sequence(_sheet, _hops ? "lado_salta" : "lado_camina");
            // Las crías solo tienen quieto y caminar.
            _eat = _art.HasSequence(_sheet, "frente_come") ? _art.Sequence(_sheet, "frente_come") : _idle;
            _happy = _art.HasSequence(_sheet, "frente_feliz") ? _art.Sequence(_sheet, "frente_feliz") : _idle;
            Size = _art.DrawnSize(_sheet);
            SpriteSort.AddShadow(transform, _art, Size.x >= LargeFrom);
            _body = new GameObject("Cuerpo").AddComponent<SpriteRenderer>();
            _body.transform.SetParent(transform, false);
            _body.sprite = _idle[0];
            _icon = new GameObject("Ícono").AddComponent<SpriteRenderer>();
            _icon.transform.SetParent(transform, false);
            _icon.enabled = false;
            _ground = transform.position;
        }

        /// Aparece en start y desde ahora pasea: pickSpot elige cada lugar donde se para.
        public void SetHome(Vector2 start, Func<AnimalView, Vector2> pickSpot)
        {
            Build();
            _pickSpot = pickSpot ?? throw new ArgumentNullException(nameof(pickSpot));
            _ground = start;
            transform.position = _ground;
            Rest();
        }

        /// Recibió cuidado: comida da un corazón (y se pone a comer), juego una nota y agua una gota. Si va caminando, el ícono sale
        /// igual y lo demás espera a que llegue: no se detiene encima de un objeto.
        public void React(string icon, bool eats)
        {
            _icon.sprite = _art.Get(Icons, icon);
            _iconAge = 0f;
            if (eats && _sounds != null) _sounds.Play(Sfx.Eat);
            if (_animal != null && _sounds != null) _sounds.PlayVoice(_animal.speciesId, VoiceVolume);
            var reaction = eats ? State.Eating : State.Happy;
            if (_state == State.Hopping) _onArrival = reaction;
            else Enter(reaction, eats ? _feel.eatSeconds : _feel.reactionSeconds);
        }

        private void Update()
        {
            _time += Time.deltaTime;
            if (_state == State.Hopping)
            {
                _hopProgress += Time.deltaTime / _hopSeconds;
                _ground = Vector2.Lerp(_from, _to, Mathf.Clamp01(_hopProgress));
                if (_hopProgress >= 1f) Arrive();
            }
            else if ((_stateLeft -= Time.deltaTime) <= 0f) Next();

            var hop = _state == State.Hopping && _hops ? Feel.Hop(_hopProgress * 3f % 1f, _feel.hopHeight) : 0f;
            transform.position = new Vector3(Feel.SnapToPixel(_ground.x), Feel.SnapToPixel(_ground.y), 0f);
            _body.transform.localPosition = new Vector3(0f, hop, 0f);
        }

        private void LateUpdate()
        {
            var (frames, fps) = _state switch
            {
                State.Hopping => (_walk, _moveFps),
                State.Eating => (_eat, _moveFps / 2f),
                State.Happy => (_happy, _moveFps / 2f),
                _ => (_idle, _idleFps)
            };
            _body.sprite = frames[(int)(_time * fps) % frames.Length];
            _body.sortingOrder = SpriteSort.ForY(transform.position.y);

            ShowIcon();
        }

        // La reacción al cuidado sube y se apaga; si no hay, la burbuja de lo que necesita se queda fija.
        private void ShowIcon()
        {
            _iconAge += Time.deltaTime;
            var reacting = _iconAge < _feel.reactionSeconds;
            var need = reacting ? AnimalNeed.None : Need;
            _icon.enabled = reacting || need != AnimalNeed.None;
            if (!_icon.enabled) return;
            var (rise, alpha) = reacting ? Feel.Reaction(_iconAge, _feel.reactionSeconds, _feel.reactionRise) : (0f, 1f);
            if (!reacting) _icon.sprite = _art.Get(Icons, BubbleOf(need));
            _icon.transform.localPosition = new Vector3(0f, Size.y + rise, 0f);
            _icon.color = new Color(1f, 1f, 1f, alpha);
            _icon.sortingOrder = SpriteSort.Overlay;
        }

        private static string BubbleOf(AnimalNeed need) =>
            need switch
            {
                AnimalNeed.Sick => "burbuja_enfermo",
                AnimalNeed.Food => "burbuja_comida",
                AnimalNeed.Water => "burbuja_agua",
                AnimalNeed.Clean => "burbuja_limpieza",
                _ => "burbuja_juego"
            };

        private bool IsSick => _animal != null && _animal.isSick;

        // Después de descansar: pasea, o a veces come.
        private void Next()
        {
            if (_pickSpot == null || _state != State.Resting || IsSick)
            {
                Rest();
                return;
            }

            if (Random.value < _feel.eatChance)
            {
                Enter(State.Eating, _feel.eatSeconds);
                return;
            }

            _from = _ground;
            _to = _pickSpot(this);
            if (_to == _from)
            {
                Rest();
                return;
            }

            _hopSeconds = Mathf.Max(0.3f, Vector2.Distance(_from, _to) / _feel.wanderSpeed);
            _hopProgress = 0f;
            _body.flipX = _to.x < _from.x;
            _state = State.Hopping;
        }

        private void Arrive()
        {
            if (_onArrival == State.Resting) Rest();
            else Enter(_onArrival, _onArrival == State.Eating ? _feel.eatSeconds : _feel.reactionSeconds);
            _onArrival = State.Resting;
        }

        private void Rest() => Enter(State.Resting, Random.Range(_feel.wanderPause.x, _feel.wanderPause.y));

        private void Enter(State state, float seconds)
        {
            _state = state;
            _stateLeft = seconds;
            if (state != State.Hopping) _body.flipX = false;
        }
    }
}
