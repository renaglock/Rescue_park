using UnityEngine;

namespace RescueRanch.View
{
    /// Anima a una persona (el jugador o un visitante) según cómo se mueve su transform: quieta respira, caminando mueve las
    /// piernas, en 4 direcciones (la izquierda es el espejo del lado). Se ordena por su Y y lleva sombra.
    public class CharacterView : MonoBehaviour
    {
        [SerializeField] private ArtLibrary _art;
        [SerializeField] private string _sheet = "personajes/jugador";
        [Tooltip("Cuadros por segundo al caminar (GDD: 8 a 12)")]
        [SerializeField] private float _walkFps = 10f;
        [Tooltip("Cuadros por segundo quieto (respirar)")]
        [SerializeField] private float _idleFps = 2f;

        // Los nombres de las animaciones por dirección (abajo, lado, arriba), armados una vez: nada de strings por cuadro.
        private static readonly string[] WalkNames = { "abajo_camina", "lado_camina", "arriba_camina" };
        private static readonly string[] IdleNames = { "abajo_quieto", "lado_quieto", "arriba_quieto" };

        private SpriteRenderer _body;
        private Vector3 _last;
        private int _direction;
        private float _time;

        /// Si se movió en el último cuadro.
        public bool IsWalking { get; private set; }

        /// El renderer del cuerpo (para cambiarle el color o el orden).
        public SpriteRenderer Body => _body;

        /// Para los que se crean por código (los visitantes): la biblioteca y la hoja.
        public void Init(ArtLibrary art, string sheet)
        {
            _art = art;
            _sheet = sheet;
            Build();
        }

        private void Awake()
        {
            if (_art != null) Build();
        }

        private void Build()
        {
            if (_body != null) return;
            SpriteSort.AddShadow(transform, _art, false);
            var go = new GameObject("Cuerpo");
            go.transform.SetParent(transform, false);
            _body = go.AddComponent<SpriteRenderer>();
            _last = transform.position;
            Refresh(0f);
        }

        /// Para un lugar del pozo que pasa a otra persona: aparece donde está, sin "caminar" desde el anterior.
        public void Teleport()
        {
            _last = transform.position;
            _direction = 0;
        }

        private void LateUpdate() => Refresh(Time.deltaTime);

        private void Refresh(float deltaTime)
        {
            var delta = transform.position - _last;
            _last = transform.position;
            IsWalking = delta.sqrMagnitude > 1e-8f;
            if (IsWalking)
            {
                if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                {
                    _direction = 1;
                    _body.flipX = delta.x < 0f;
                }
                else
                {
                    _direction = delta.y > 0f ? 2 : 0;
                    _body.flipX = false;
                }
            }

            _time += deltaTime;
            var frames = _art.Sequence(_sheet, (IsWalking ? WalkNames : IdleNames)[_direction]);
            _body.sprite = frames[(int)(_time * (IsWalking ? _walkFps : _idleFps)) % frames.Length];
            _body.sortingOrder = SpriteSort.ForY(transform.position.y);
        }
    }
}
