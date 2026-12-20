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
        private VisualElement _clockIcon, _goals, _levelFill, _notice;
        private float _refresh, _noticeLeft;
        private int _tooEarlyTries;
        private bool _sleepNoticeShown;

        /// El jugador tocó "Menú".
        public event System.Action MenuRequested;

        public bool IsBound => _session != null;
        public bool NoticeVisible => _noticeLeft > 0f;
        public string NoticeText => _noticeText?.text;

        public void Bind(SanctuarySession session)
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

        /// La cama dijo que no: una frase distinta cada vez.
        public void ShowTooEarly() => ShowNotice(Texts.Get(HudModel.TooEarlyKey(_tooEarlyTries++)));

        private void Update()
        {
            if (_session == null) return;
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
