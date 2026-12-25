using System;

namespace RescueRanch.Story
{
    /// El retrato de quien habla: qué hoja y qué cuadro tocan. Parpadea solo, mueve la boca mientras se escribe el texto y entra con un movimiento corto.
    public sealed class TalkingFace
    {
        /// Cada expresión tiene su cuadro quieto y, con estos finales, el de hablar y el de parpadear.
        public const string Talking = "_habla", Blinking = "_parpadeo";
        public const float MinBlink = 3f, MaxBlink = 6f;
        private const string Folder = "retratos/", SpeakerPrefix = "persona_";
        private const float BlinkSeconds = 0.15f, MouthSeconds = 0.11f, EntranceSeconds = 0.2f;

        private readonly Random _random;
        // Los nombres de sus tres cuadros, armados una vez: nada de textos nuevos por cuadro.
        private string _still, _talk, _blink;
        // Lo que falta para el próximo parpadeo; bajo cero, está parpadeando.
        private float _blinkIn;
        private float _age;
        // Los segundos que lleva moviendo la boca; negativo = callado.
        private float _talking = -1f;

        public TalkingFace(Random random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _blinkIn = NextBlink();
        }

        /// La hoja de su retrato; null si quien habla no lleva.
        public string Sheet { get; private set; }
        /// El cuadro que toca.
        public string Frame => _blinkIn < 0f ? _blink : _talking >= 0f && (int)(_talking / MouthSeconds) % 2 == 0 ? _talk : _still;
        /// De 0 a 1: cuánto avanzó hasta su lugar desde que entró.
        public float Entrance => Math.Min(1f, _age / EntranceSeconds);

        /// La hoja de retratos de quien dice esa línea; null si no lleva.
        public static string SheetOf(StoryLine line) => string.IsNullOrEmpty(line?.expression) ? null : Folder + line.speakerKey.Substring(SpeakerPrefix.Length);

        /// Cambia a quien dice esa línea, con su cara. Entra de nuevo solo si es otra persona; null = nadie.
        public void Turn(StoryLine line)
        {
            var sheet = SheetOf(line);
            if (sheet != Sheet) _age = 0f;
            Sheet = sheet;
            _still = line?.expression;
            (_talk, _blink) = (_still + Talking, _still + Blinking);
            _talking = -1f;
        }

        /// Avanza esos segundos. writing: el texto todavía se está escribiendo.
        public void Tick(float seconds, bool writing)
        {
            _age += seconds;
            _talking = writing ? Math.Max(0f, _talking) + (_talking < 0f ? 0f : seconds) : -1f;
            _blinkIn -= seconds;
            if (_blinkIn < -BlinkSeconds) _blinkIn = NextBlink();
        }

        private float NextBlink() => MinBlink + (float)_random.NextDouble() * (MaxBlink - MinBlink);
    }
}
