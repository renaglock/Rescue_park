using RescueRanch.Core;
using UnityEngine;

namespace RescueRanch.View
{
    /// Un objeto fijo de la escena que cambia de dibujo con la estación.
    public sealed class SeasonalProp : MonoBehaviour
    {
        [SerializeField] private ArtLibrary _art;
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private string _sheet;
        [SerializeField] private string _frame;

        public SpriteRenderer Renderer => _renderer;

        public void Show(Season season) => _renderer.sprite = _art.Get(_art.ForSeason(_sheet, season), _frame);
    }
}
