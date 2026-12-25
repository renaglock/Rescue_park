using System;
using UnityEngine;

namespace RescueRanch.Story
{
    /// Un globo de diálogo: quién habla y qué dice, como claves de la tabla de textos (RNF-09), y con qué cara.
    [Serializable]
    public sealed class StoryLine
    {
        public string speakerKey;
        public string textKey;
        [Tooltip("La cara de su retrato: normal, alegre, sorpresa, enojo, pena, duda o llave (solo Rosa). Vacío = sin retrato")]
        public string expression;
    }
}
