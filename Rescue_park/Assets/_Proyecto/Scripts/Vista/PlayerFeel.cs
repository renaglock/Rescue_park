using RescueRanch.Audio;
using UnityEngine;

namespace RescueRanch.View
{
    /// Lo que acompaña al jugador al caminar: nubes de polvo en los pies y el sonido de los pasos.
    [RequireComponent(typeof(CharacterView))]
    public sealed class PlayerFeel : MonoBehaviour
    {
        private const int PoolSize = 6;

        [SerializeField] private ArtLibrary _art;
        [SerializeField] private FeelSettings _feel;
        [SerializeField] private SoundPlayer _sounds;

        private CharacterView _character;
        private readonly SpriteRenderer[] _dust = new SpriteRenderer[PoolSize];
        private readonly float[] _dustAge = new float[PoolSize];
        private int _next;
        private float _dustTimer, _stepTimer;

        /// Cuántas nubes se ven ahora (para las pruebas).
        public int VisibleDust { get; private set; }

        private void Awake()
        {
            _character = GetComponent<CharacterView>();
            for (var i = 0; i < PoolSize; i++)
            {
                var go = new GameObject("Polvo");
                go.transform.SetParent(transform.parent, false);
                _dust[i] = go.AddComponent<SpriteRenderer>();
                _dust[i].enabled = false;
                _dustAge[i] = float.MaxValue;
            }
        }

        private void LateUpdate()
        {
            if (_character.IsWalking)
            {
                if ((_dustTimer -= Time.deltaTime) <= 0f)
                {
                    _dustTimer = _feel.dustEvery;
                    Puff();
                }

                if ((_stepTimer -= Time.deltaTime) <= 0f)
                {
                    _stepTimer = _feel.stepEvery;
                    if (_sounds != null) _sounds.Play(Sfx.Step, 0.5f);
                }
            }

            var frames = _art.Sequence("efectos/polvo_brillo", "polvo");
            VisibleDust = 0;
            for (var i = 0; i < PoolSize; i++)
            {
                _dustAge[i] += Time.deltaTime;
                var visible = _dustAge[i] < _feel.dustSeconds;
                _dust[i].enabled = visible;
                if (!visible) continue;
                VisibleDust++;
                _dust[i].sprite = frames[Mathf.Min(frames.Length - 1, (int)(_dustAge[i] / _feel.dustSeconds * frames.Length))];
            }
        }

        private void Puff()
        {
            var dust = _dust[_next];
            _dustAge[_next] = 0f;
            _next = (_next + 1) % PoolSize;
            // En los pies, un píxel detrás del jugador.
            var feet = transform.position + new Vector3(0f, -2f / 16f, 0f);
            dust.transform.position = feet;
            dust.sortingOrder = SpriteSort.ForY(transform.position.y) - 1;
        }
    }
}
