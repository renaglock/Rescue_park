using RescueRanch.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// El HUD a pie (maquetas Main y Movil). Solo muestra: los datos salen de HudModel.
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudView : MonoBehaviour
    {
        private const float RefreshSeconds = 0.25f;
        private const float NoticeSeconds = 4f;

        private const string Icons = "iconos/hud";

        [SerializeField] private View.ArtLibrary _art;

        private SanctuarySession _session;
        private VisualElement _root;
        private Label _day, _season, _clock, _level, _levelShort, _nextLevel, _coins, _attractiveness, _noticeText;
        private VisualElement _clockIcon, _goals, _levelFill, _notice, _prompt, _promptBar, _promptFill;
        private Label _promptText, _goalText;
        private VisualElement _goal;
        private float _refresh, _noticeLeft;
        private int _tooEarlyTries;
        private bool _sleepNoticeShown;
        // Lo que muestran el letrero y el objetivo, para volver a escribirlos si se cambia de control.
        private (string key, object[] args) _shownPrompt = ("", null), _shownGoal = ("", null);
        private ControlScheme _scheme;
        private Label _action;

        /// El jugador tocó "Menú".
        public event System.Action MenuRequested;

        public bool IsBound => _session != null;
        public bool NoticeVisible => _noticeLeft > 0f;
        public string NoticeText => _noticeText?.text;
        /// Lo que dice el letrero de abajo; vacío si no se ve.
        public string Prompt { get; private set; } = "";
        /// Lo que toca hacer el primer día; vacío si no se ve.
        public string Goal { get; private set; } = "";

        /// Conecta la partida. canBuild: si aquí se puede construir (en el bosque no).
        public void Bind(SanctuarySession session, bool canBuild = true)
        {
            _session = session;
            _root = GetComponent<UIDocument>().rootVisualElement;
            Texts.Localize(_root);
            _day = _root.Q<Label>("dia");
            _season = _root.Q<Label>("estacion");
            _clock = _root.Q<Label>("hora");
            _clockIcon = _root.Q("icono-hora");
            _level = _root.Q<Label>("nivel");
            _levelShort = _root.Q<Label>("nivel-corto");
            _nextLevel = _root.Q<Label>("para-nivel");
            _goals = _root.Q("metas");
            _levelFill = _root.Q("relleno-nivel");
            _coins = _root.Q<Label>("monedas");
            _attractiveness = _root.Q<Label>("atractivo");
            _notice = _root.Q("aviso");
            _noticeText = _root.Q<Label>("aviso-texto");
            _prompt = _root.Q("letrero");
            _promptText = _root.Q<Label>("letrero-texto");
            _goal = _root.Q("objetivo");
            _goalText = _root.Q<Label>("objetivo-texto");
            _promptBar = _root.Q("letrero-barra");
            _promptFill = _root.Q("letrero-relleno");
            _action = _root.Q<Label>("accion");
            _root.Q("construir-icono").style.backgroundImage = new StyleBackground(_art.Get(Icons, "construir"));
            _root.Q("construir").EnableInClassList("oculto", !canBuild);
            _scheme = ControlHints.Current;
            _root.Q("icono-moneda").style.backgroundImage = new StyleBackground(_art.Get(Icons, "moneda"));
            _root.Q("icono-aviso").style.backgroundImage = new StyleBackground(_art.Get(Icons, "campana"));
            _root.Q<Button>("menu").clicked += () => MenuRequested?.Invoke();
            _sleepNoticeShown = session.CanSleepNow;
            Refresh();
        }

        public void SetVisible(bool visible) => _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        /// Muestra un aviso arriba por unos segundos.
        public void ShowNotice(string text)
        {
            _noticeText.text = text;
            _notice.RemoveFromClassList("oculto");
            _noticeLeft = NoticeSeconds;
        }

        /// Lo que hace el botón de interactuar aquí (la clave de su texto); vacío lo esconde. El botón de la pantalla dice boton_ y la clave.
        public void SetPrompt(string key, params object[] args)
        {
            _shownPrompt = (key ?? throw new System.ArgumentNullException(nameof(key)), args);
            Prompt = key.Length == 0 ? "" : Texts.Get(key, args);
            _prompt.EnableInClassList("oculto", key.Length == 0);
            _promptText.text = Prompt;
            // Sin acción (un aviso, como que no quedan bayas) el botón queda apagado y sin texto.
            var acts = key.Length > 0 && Texts.HasAction(key);
            _action.text = acts ? Texts.Get("boton_" + key) : "";
            _action.EnableInClassList("accion-nada", !acts);
        }

        /// Lo que toca hacer el primer día (la clave de su texto); vacío lo esconde.
        public void SetGoal(string key, params object[] args)
        {
            _shownGoal = (key ?? throw new System.ArgumentNullException(nameof(key)), args);
            Goal = key.Length == 0 ? "" : Texts.Get(key, args);
            _goal.EnableInClassList("oculto", key.Length == 0);
            _goalText.text = Goal;
        }

        /// Cuánto va, de 0 a 1; menos de 0 esconde la barra.
        public void SetProgress(float progress)
        {
            _promptBar.EnableInClassList("oculto", progress < 0f);
            _promptFill.style.width = Length.Percent(Mathf.Clamp01(progress) * 100f);
        }

        /// Si ese punto de la pantalla (en píxeles, desde abajo) cae sobre algo que se toca.
        public bool Covers(Vector2 screen) =>
            _root.panel.Pick(RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screen.x, Screen.height - screen.y))) != null;

        /// La cama dijo que no: una frase distinta cada vez.
        public void ShowTooEarly() => ShowNotice(Texts.Get(HudModel.TooEarlyKey(_tooEarlyTries++)));

        private void Update()
        {
            if (_session == null) return;
            if (_scheme != ControlHints.Current)
            {
                _scheme = ControlHints.Current;
                SetPrompt(_shownPrompt.key, _shownPrompt.args);
                SetGoal(_shownGoal.key, _shownGoal.args);
            }

            if (_noticeLeft > 0f && (_noticeLeft -= Time.unscaledDeltaTime) <= 0f) _notice.AddToClassList("oculto");
            if ((_refresh -= Time.unscaledDeltaTime) > 0f) return;
            _refresh = RefreshSeconds;
            Refresh();
        }

        private void Refresh()
        {
            var model = HudModel.From(_session);
            _day.text = Texts.Get("hud_dia", model.Day);
            _season.text = Texts.Get(model.SeasonKey);
            _clock.text = model.Clock;
            _clockIcon.style.backgroundImage = new StyleBackground(_art.Get(Icons, model.Night ? "luna" : "sol"));
            var levelName = Texts.Get(model.LevelKey);
            _level.text = Texts.Get("hud_nivel", model.Level, levelName);
            _levelShort.text = Texts.Get("hud_nivel_corto", model.Level);
            _nextLevel.text = model.Goals.Count == 0 ? Texts.Get("hud_tope") : Texts.Get("hud_para_nivel", model.Level + 1);
            _levelFill.style.width = Length.Percent(model.LevelProgress * 100f);
            _coins.text = model.Coins;
            _attractiveness.text = model.Attractiveness.ToString(System.Globalization.CultureInfo.InvariantCulture);
            GoalRows.Fill(_goals, model.Goals, "meta", "meta-nombre", "meta-valor");
            if (model.CanSleep && !_sleepNoticeShown) ShowNotice(Texts.Get("aviso_dormir"));
            _sleepNoticeShown = model.CanSleep;
        }
    }
}
