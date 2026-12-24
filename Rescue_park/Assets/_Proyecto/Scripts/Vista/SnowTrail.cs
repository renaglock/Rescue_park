using UnityEngine;

namespace RescueRanch.View
{
    /// Las huellas que deja el jugador en la nieve: una por paso, a un lado y al otro, y se borran de a poco.
    public sealed class SnowTrail : MonoBehaviour
    {
        private const int PoolSize = 96;
        private const string Sheet = "efectos/huellas";
        private const float Pixel = 1f / 16f;

        [SerializeField] private ArtLibrary _art;
        [SerializeField] private FeelSettings _feel;

        private readonly SpriteRenderer[] _prints = new SpriteRenderer[PoolSize];
        private readonly float[] _ages = new float[PoolSize];
        private Vector2 _last;
        private int _next;

        /// Si en ese punto hay nieve; null: en ninguna parte.
        public System.Func<Vector2, bool> IsSnow { get; set; }
        /// Cuántas se ven ahora (para las pruebas).
        public int Visible { get; private set; }

        private void Awake()
        {
            for (var i = 0; i < PoolSize; i++)
            {
                var print = new GameObject("Huella").AddComponent<SpriteRenderer>();
                print.transform.SetParent(transform.parent, false);
                print.sortingOrder = SpriteSort.Footprints;
                print.enabled = false;
                _prints[i] = print;
                _ages[i] = float.MaxValue;
            }

            _last = transform.position;
        }

        private void LateUpdate()
        {
            Vector2 now = transform.position;
            var step = now - _last;
            if (step.magnitude >= _feel.footprintStride)
            {
                _last = now;
                // Un salto (al volver del bosque) no es un paso.
                if (step.magnitude < 2f * _feel.footprintStride && IsSnow != null && IsSnow(now)) Print(now, step);
            }

            Fade();
        }

        private void Print(Vector2 at, Vector2 step)
        {
            var side = Mathf.Abs(step.x) > Mathf.Abs(step.y);
            var foot = _next % 2 == 0 ? 2f * Pixel : -2f * Pixel;
            var print = _prints[_next];
            print.sprite = _art.Get(Sheet, side ? "lado" : "frente");
            print.flipX = step.x < 0f;
            print.transform.position = at + (side ? new Vector2(0f, foot) : new Vector2(foot, 0f));
            _ages[_next] = 0f;
            _next = (_next + 1) % PoolSize;
        }

        private void Fade()
        {
            Visible = 0;
            for (var i = 0; i < PoolSize; i++)
            {
                _ages[i] += Time.deltaTime;
                var left = 1f - _ages[i] / _feel.footprintSeconds;
                _prints[i].enabled = left > 0f;
                if (left <= 0f) continue;
                Visible++;
                // Enteras hasta la mitad de su tiempo.
                _prints[i].color = new Color(1f, 1f, 1f, Mathf.Min(1f, 2f * left));
            }
        }
    }
}
