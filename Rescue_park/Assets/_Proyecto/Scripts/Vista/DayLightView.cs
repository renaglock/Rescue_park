using RescueRanch.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RescueRanch.View
{
    /// Tiñe la luz global 2D según la hora (GDD, "Luz"): mañana dorada, día neutro, tarde naranja y noche azul.
    public sealed class DayLightView : MonoBehaviour
    {
        [SerializeField] private Light2D _light;
        [Tooltip("A balancear: momentos del día ordenados por hora; entre ellos el color se mezcla")]
        [SerializeField] private DayLightKey[] _keys =
        {
            new DayLightKey(5f, new Color(0.35f, 0.4f, 0.7f)),
            new DayLightKey(7f, new Color(1f, 0.85f, 0.6f)),
            new DayLightKey(10f, Color.white),
            new DayLightKey(17f, Color.white),
            new DayLightKey(19f, new Color(1f, 0.7f, 0.45f)),
            new DayLightKey(21f, new Color(0.35f, 0.4f, 0.7f))
        };

        /// El reloj de la partida; se lo pasa quien lleva la escena.
        public GameClock Clock { get; set; }

        /// El color de la luz ahora.
        public Color Current => _light.color;

        // Al editar en el Inspector, los momentos quedan ordenados por hora (DayLight lo exige).
        private void OnValidate() => System.Array.Sort(_keys, (a, b) => a.hour.CompareTo(b.hour));

        private void LateUpdate()
        {
            if (Clock != null) _light.color = DayLight.Evaluate(_keys, (float)(Clock.SecondsIntoDay / GameClock.SecondsPerHour));
        }
    }
}
