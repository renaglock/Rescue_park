using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.Game
{
    /// El fundido a negro entre escenas: un panel negro encima de toda la UI, que bloquea los clics mientras se ve.
    [RequireComponent(typeof(UIDocument))]
    public sealed class SceneFader : MonoBehaviour
    {
        [SerializeField] private float _seconds = 0.35f;

        private VisualElement _curtain;

        private void OnEnable()
        {
            _curtain = new VisualElement { pickingMode = PickingMode.Ignore };
            _curtain.style.position = Position.Absolute;
            _curtain.style.left = _curtain.style.top = _curtain.style.right = _curtain.style.bottom = 0;
            _curtain.style.backgroundColor = Color.black;
            _curtain.style.opacity = 0f;
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.Add(_curtain);
        }

        public IEnumerator FadeOut()
        {
            _curtain.pickingMode = PickingMode.Position;
            yield return Fade(0f, 1f);
        }

        public IEnumerator FadeIn()
        {
            yield return Fade(1f, 0f);
            _curtain.pickingMode = PickingMode.Ignore;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (var t = 0f; t < _seconds; t += Time.unscaledDeltaTime)
            {
                _curtain.style.opacity = Mathf.Lerp(from, to, t / _seconds);
                yield return null;
            }

            _curtain.style.opacity = to;
        }
    }
}
