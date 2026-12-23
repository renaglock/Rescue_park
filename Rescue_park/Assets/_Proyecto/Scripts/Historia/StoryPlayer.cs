using System;

namespace RescueRanch.Story
{
    /// Lleva una StoryData: qué imagen se ve, qué globo se lee y cuánto falta para la siguiente. No sabe dibujar: la escena le
    /// pasa el tiempo y los toques, y mira su estado.
    public sealed class StoryPlayer
    {
        private readonly StoryData _story;
        private readonly Func<string, string> _translate;
        private float _letters;
        private float _leaving = -1f;
        private bool _cued;

        /// translate da el texto de una clave: su largo decide cuánto tarda en escribirse.
        public StoryPlayer(StoryData story, Func<string, string> translate)
        {
            if (story == null) throw new ArgumentNullException(nameof(story));
            if (story.panels.Length == 0) throw new ArgumentException("La historia no tiene imágenes", nameof(story));
            _story = story;
            _translate = translate ?? throw new ArgumentNullException(nameof(translate));
        }

        /// Llegó el momento del sonido de la imagen (y de cortar la música, si lo pide).
        public event Action<StoryPanel> CueReached;

        /// La imagen terminó de apagarse y viene otra.
        public event Action PanelLeft;

        /// Qué imagen se ve.
        public int PanelIndex { get; private set; }
        public StoryPanel Panel => _story.panels[PanelIndex];
        /// Los segundos que lleva la imagen.
        public float PanelTime { get; private set; }
        /// Qué globo se lee; -1 = todavía ninguno.
        public int LineIndex { get; private set; } = -1;
        /// El globo que se lee; null si no hay.
        public StoryLine Line => LineIndex < 0 ? null : Panel.lines[LineIndex];
        /// El texto completo del globo.
        public string Text { get; private set; } = "";
        /// Cuántas letras del globo ya se escribieron.
        public int VisibleLetters => Math.Min(Text.Length, (int)_letters);
        /// Si terminó la escena, sola o porque se saltó.
        public bool IsFinished { get; private set; }

        /// Cuánto tapa el negro a la imagen, de 0 a 1.
        public float Darkness
        {
            get
            {
                if (IsFinished) return 1f;
                if (_story.fadeSeconds <= 0f) return 0f;
                var shown = _leaving >= 0f ? 1f - _leaving / _story.fadeSeconds : PanelTime / _story.fadeSeconds;
                return 1f - Math.Max(0f, Math.Min(1f, shown));
            }
        }

        /// Avanza la escena esos segundos.
        public void Tick(float seconds)
        {
            if (seconds < 0f) throw new ArgumentOutOfRangeException(nameof(seconds), "El tiempo no retrocede");
            if (IsFinished) return;
            PanelTime += seconds;
            Cue();
            if (_leaving >= 0f)
            {
                _leaving += seconds;
                if (_leaving >= _story.fadeSeconds) NextPanel();
                return;
            }

            if (LineIndex >= 0) _letters += seconds * _story.lettersPerSecond;
            else if (Panel.lines.Length > 0)
            {
                if (PanelTime >= Panel.linesAfter) Say(0);
            }
            else if (PanelTime >= Panel.seconds) _leaving = 0f;
        }

        /// Un toque: completa el globo que se escribe o pasa al siguiente; si no quedan, pasa a la otra imagen.
        public void Advance()
        {
            if (IsFinished || _leaving >= 0f) return;
            if (LineIndex >= 0 && VisibleLetters < Text.Length)
            {
                _letters = Text.Length;
                return;
            }

            if (LineIndex + 1 < Panel.lines.Length)
            {
                // Quien se adelanta también ve y oye lo que pasa antes del primer globo.
                PanelTime = Math.Max(PanelTime, Panel.linesAfter);
                Cue();
                Say(LineIndex + 1);
                return;
            }

            // Se apaga desde lo que ya se veía: un toque mientras aparece no la muestra de golpe.
            _leaving = Darkness * _story.fadeSeconds;
        }

        /// Salta la escena completa.
        public void Skip() => IsFinished = true;

        private void Say(int line)
        {
            LineIndex = line;
            _letters = 0f;
            Text = _translate(Panel.lines[line].textKey);
        }

        private void Cue()
        {
            if (_cued || !Panel.HasCue || PanelTime < Panel.cueAt) return;
            _cued = true;
            CueReached?.Invoke(Panel);
        }

        private void NextPanel()
        {
            if (PanelIndex + 1 == _story.panels.Length)
            {
                IsFinished = true;
                return;
            }

            PanelLeft?.Invoke();
            PanelIndex++;
            PanelTime = 0f;
            LineIndex = -1;
            Text = "";
            _leaving = -1f;
            _cued = false;
            Cue();
        }
    }
}
