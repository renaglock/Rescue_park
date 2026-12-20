using UnityEngine;

namespace RescueRanch.View
{
    /// Dibuja a un animal con su sombra, ordenado por su Y. Por ahora respira quieto; pasear y comer llegan con la tarea del
    /// "feel" (tanda del 20, tarea 7).
    public class AnimalView : MonoBehaviour
    {
        [SerializeField] private ArtLibrary _art;
        [SerializeField] private string _sheet = "animales/copito";
        [SerializeField] private float _idleFps = 2f;

        private SpriteRenderer _body;
        private float _time;

        private void Awake()
        {
            SpriteSort.AddShadow(transform, _art, false);
            var go = new GameObject("Cuerpo");
            go.transform.SetParent(transform, false);
            _body = go.AddComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            _time += Time.deltaTime;
            var frames = _art.Sequence(_sheet, "frente_quieto");
            _body.sprite = frames[(int)(_time * _idleFps) % frames.Length];
            _body.sortingOrder = SpriteSort.ForY(transform.position.y);
        }
    }
}
