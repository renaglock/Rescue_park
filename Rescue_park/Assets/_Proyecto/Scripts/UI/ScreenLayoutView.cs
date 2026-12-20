using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// Elige la versión de PC o la del móvil de las pantallas (ScreenLayout) y la escala de la UI de todos los documentos que
    /// comparten el PanelSettings. Cambia el asset mientras se juega y lo devuelve como estaba al salir, igual que las capturas.
    public sealed class ScreenLayoutView : MonoBehaviour
    {
        public const string MobileClass = "movil";

        [SerializeField] private PanelSettings _settings;
        [SerializeField] private UIDocument[] _documents;

        private Vector2 _oldReference;
        private Vector2Int _size;
        private bool _mobile;

        public bool IsMobile => _mobile;

        private void Awake()
        {
            _oldReference = _settings.referenceResolution;
            _settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            _settings.match = 0.5f;
        }

        private void OnDestroy() => _settings.referenceResolution = Vector2Int.RoundToInt(_oldReference);

        private void Update()
        {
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
