using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// Elige la versión de PC o la del móvil de las pantallas (ScreenLayout), muestra los controles táctiles si se juega con el dedo, y la escala de la UI de todos los documentos que
    /// comparten el PanelSettings. Cambia el asset mientras se juega y lo devuelve como estaba al salir, igual que las capturas.
    public sealed class ScreenLayoutView : MonoBehaviour
    {
        public const string MobileClass = "movil";
        private const string TouchClass = "toque";
        private const string RightStickClass = "joystick-derecha";

        [SerializeField] private PanelSettings _settings;
        [SerializeField] private UIDocument[] _documents;

        private Vector2Int _size;
        private bool _mobile;
        private ControlScheme? _scheme;

        public bool IsMobile => _mobile;

        private void Awake()
        {
            _settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            _settings.match = 0.5f;
        }

        // Vuelve a lo que escribe UiBuilder en el asset (escala, modo y match ya quedan iguales). No se usa el valor leído en
        // Awake: si dos escenas con esta vista se cruzan en un cambio de escena, la segunda leería el del móvil.
        private void OnDestroy() => _settings.referenceResolution = ScreenLayout.PcReference;

        private void Update()
        {
            ControlHints.Watch();
            if (_scheme != ControlHints.Current)
            {
                _scheme = ControlHints.Current;
                foreach (var document in _documents)
                {
                    document.rootVisualElement?.EnableInClassList(TouchClass, _scheme == ControlScheme.Touch);
                    document.rootVisualElement?.EnableInClassList(RightStickClass, OptionsView.StickOnTheRight);
                }
            }

            // Las capturas dibujan el panel en una textura: entonces manda su tamaño, no el de la pantalla.
            var target = _settings.targetTexture;
            var size = target != null ? new Vector2Int(target.width, target.height) : new Vector2Int(Screen.width, Screen.height);
            if (size == _size) return;
            _size = size;
            _mobile = ScreenLayout.IsMobile(size.x, size.y, Application.isMobilePlatform);
            _settings.referenceResolution = ScreenLayout.Reference(_mobile);
            foreach (var document in _documents) document.rootVisualElement?.EnableInClassList(MobileClass, _mobile);
        }
    }
}
