using UnityEngine;

namespace RescueRanch.View
{
    /// El rebote del objeto recién puesto: se estira y se aplasta desde su base (Feel.Squash) y después se quita solo.
    public sealed class PlaceBounce : MonoBehaviour
    {
        private float _seconds, _stretch, _time;

        public static void Play(GameObject target, FeelSettings feel)
        {
            var bounce = target.AddComponent<PlaceBounce>();
            bounce._seconds = feel.placeBounceSeconds;
            bounce._stretch = feel.placeStretch;
        }

        private void Update()
        {
            _time += Time.deltaTime;
            var scale = Feel.Squash(_time, _seconds, _stretch);
            transform.localScale = new Vector3(scale.x, scale.y, 1f);
            if (_time < _seconds) return;
            transform.localScale = Vector3.one;
            Destroy(this);
        }
    }
}
