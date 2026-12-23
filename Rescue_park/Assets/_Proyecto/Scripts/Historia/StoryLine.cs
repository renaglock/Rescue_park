using System;

namespace RescueRanch.Story
{
    /// Un globo de diálogo: quién habla y qué dice, como claves de la tabla de textos (RNF-09).
    [Serializable]
    public sealed class StoryLine
    {
        public string speakerKey;
        public string textKey;
    }
}
