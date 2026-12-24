using RescueRanch.Game;
using UnityEngine;

namespace RescueRanch.Playtest
{
    /// La partida de las escenas que se abren solas en el Editor: el parque de muestra, o el mismo con el bosque por hacer.
    public sealed class SampleSession : SessionSource
    {
        [Tooltip("Con las misiones 2 y 3 y los rescates del día sin hacer")]
        [SerializeField] private bool _forForest;

        /// El parque de muestra con ese contenido.
        public override SanctuarySession Create(GameContent content) =>
            _forForest ? SampleParkData.ForForest(content) : SanctuarySession.Load(content, SampleParkData.Build(content));
    }
}
