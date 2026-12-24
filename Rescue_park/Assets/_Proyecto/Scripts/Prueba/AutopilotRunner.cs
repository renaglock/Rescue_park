using RescueRanch.Game;
using UnityEngine;

namespace RescueRanch.Playtest
{
    /// Juega la partida de la escena con el piloto automático, a la velocidad del panel de depuración. El recuento de cada día
    /// se ve unos segundos y se cierra solo.
    public sealed class AutopilotRunner : MonoBehaviour
    {
        [SerializeField] private SanctuaryController _scene;
        [Tooltip("Cuánto se ve el recuento, en segundos reales")]
        [SerializeField] private float _summarySeconds = 2.5f;

        private Autopilot _pilot;
        private float _summaryLeft;

        public bool IsOn => _pilot != null;

        /// Enciende o apaga.
        public void Toggle()
        {
            _pilot = IsOn ? null : new Autopilot(_scene.Session);
            _scene.Gate.Muted = IsOn;
        }

        private void Update()
        {
            if (!IsOn) return;
            if (!_scene.Session.SummaryOpen)
            {
                _summaryLeft = _summarySeconds;
                _pilot.Step();
            }
            else if ((_summaryLeft -= Time.unscaledDeltaTime) <= 0f) _scene.Session.CloseSummary();
        }
    }
}
