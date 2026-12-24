using RescueRanch.Animals;
using RescueRanch.Audio;
using UnityEngine;

namespace RescueRanch.View
{
    /// Dibuja a un animal con su sombra, ordenado por su Y. Pasea por su recinto (el conejo, a saltos), a veces se para a comer, y
    /// al cuidarlo le sale un corazón, una nota o una gota. Enfermo se queda quieto con una burbuja que pide ayuda. Los tiempos salen de FeelSettings.
    public class AnimalView : MonoBehaviour
    {
        private const string Icons = "efectos/iconos";
        private const string Idle = "frente_quieto";
        private const float LargeFrom = 32f;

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
        private Sprite[] _idle, _walk, _eat, _happy;
        private bool _hops;
        private float _iconHeight;
        private SpriteRenderer _body, _icon;
        private Rect _home;
        private bool _hasHome;
        private State _state;
        private float _time, _stateLeft, _iconAge = float.MaxValue;
        private Vector2 _from, _to, _ground;
        private float _hopProgress, _hopSeconds;

        /// Si está paseando, comiendo o feliz (para las pruebas).
        public string StateName => _state.ToString();
        public bool IconVisible => _icon != null && _icon.enabled;

        /// Para los que se crean por código (AnimalsView): el animal, su hoja y los ajustes.
        public void Init(AnimalState animal, ArtLibrary art, string sheet, FeelSettings feel, SoundPlayer sounds)
        {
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
            _iconHeight = _idle[0].rect.height / _idle[0].pixelsPerUnit;
            SpriteSort.AddShadow(transform, _art, _idle[0].rect.width >= LargeFrom);
            _body = new GameObject("Cuerpo").AddComponent<SpriteRenderer>();
            _body.transform.SetParent(transform, false);
            _icon = new GameObject("Ícono").AddComponent<SpriteRenderer>();
            _icon.transform.SetParent(transform, false);
            _icon.enabled = false;
            _ground = transform.position;
        }

        /// El recinto donde pasea, en casillas del mundo. Lo deja en algún punto de adentro.
        public void SetHome(Rect area)
        {
            Build();
            _home = area;
            _hasHome = true;
            // Cada uno parte en un punto distinto, para que los de un recinto no queden encima.
            _ground = Feel.WanderTarget(area, Random.value, Random.value);
            transform.position = _ground;
            Rest();
        }

        /// Recibió cuidado: comida da un corazón (y se pone a comer), juego una nota y agua una gota.
        public void React(string icon, bool eats)
        {
            _icon.sprite = _art.Get(Icons, icon);
            _iconAge = 0f;
            if (eats)
            {
                Enter(State.Eating, _feel.eatSeconds);
                if (_sounds != null) _sounds.Play(Sfx.Eat);
            }
            else Enter(State.Happy, _feel.reactionSeconds);
        }

        private void Update()
        {
            _time += Time.deltaTime;
            if (_state == State.Hopping)
            {
                _hopProgress += Time.deltaTime / _hopSeconds;
                _ground = Vector2.Lerp(_from, _to, Mathf.Clamp01(_hopProgress));
                if (_hopProgress >= 1f) Rest();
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

        // La reacción al cuidado sube y se apaga; si no hay, la burbuja del enfermo se queda fija.
        private void ShowIcon()
        {
            _iconAge += Time.deltaTime;
            var reacting = _iconAge < _feel.reactionSeconds;
            _icon.enabled = reacting || IsSick;
            if (!_icon.enabled) return;
            var (rise, alpha) = reacting ? Feel.Reaction(_iconAge, _feel.reactionSeconds, _feel.reactionRise) : (0f, 1f);
            if (!reacting) _icon.sprite = _art.Get(Icons, "burbuja_corazon");
            _icon.transform.localPosition = new Vector3(0f, _iconHeight + rise, 0f);
            _icon.color = new Color(1f, 1f, 1f, alpha);
            _icon.sortingOrder = SpriteSort.Overlay;
        }

        private bool IsSick => _animal != null && _animal.isSick;

        // Después de descansar: pasea, o a veces come.
        private void Next()
        {
            if (!_hasHome || _state != State.Resting || IsSick)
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
            _to = Feel.WanderTarget(_home, Random.value, Random.value);
            _hopSeconds = Mathf.Max(0.3f, Vector2.Distance(_from, _to) / _feel.wanderSpeed);
            _hopProgress = 0f;
            _body.flipX = _to.x < _from.x;
            _state = State.Hopping;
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
