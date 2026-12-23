using RescueRanch.Story;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Game
{
    /// La escena Prologo: conecta la historia con la vista, el cuadro de diálogo, los controles y el sonido, y al terminar o
    /// saltarla sigue al Santuario.
    public sealed class PrologueController : MonoBehaviour
    {
        private const float QuietSeconds = 0.35f;

        [SerializeField] private StoryData _story;
        [SerializeField] private StoryView _view;
        [SerializeField] private StoryDialogView _dialog;
        [SerializeField] private InputActionAsset _controls;
        [Tooltip("El viento, por el grupo Ambiente")]
        [SerializeField] private AudioSource _ambience;
        [Tooltip("El camión y el candado, por el grupo Efectos")]
        [SerializeField] private AudioSource _effects;

        private InputActionMap _map;
        private InputAction _advance, _skip;
        private int _shownPanel = -1;
        private StoryLine _shownLine;
        private string _speaker;

        public StoryPlayer Player { get; private set; }

        private void Awake()
        {
            _map = _controls.FindActionMap("Historia", true);
            _advance = _map.FindAction("Avanzar", true);
            _skip = _map.FindAction("Saltar", true);
            Player = new StoryPlayer(_story, Texts.Get);
        }

        private void OnEnable()
        {
            _map.Enable();
            Player.CueReached += OnCue;
            Player.PanelLeft += _effects.Stop;
            _dialog.Advanced += Player.Advance;
            _dialog.Skipped += Player.Skip;
        }

        private void OnDisable()
        {
            _map.Disable();
            Player.CueReached -= OnCue;
            Player.PanelLeft -= _effects.Stop;
            _dialog.Advanced -= Player.Advance;
            _dialog.Skipped -= Player.Skip;
        }

        private void Start()
        {
            if (GameRoot.Instance != null) GameRoot.Instance.Music.EnterScene(_story.music);
            _ambience.clip = _story.ambience;
            _ambience.loop = true;
            _ambience.Play();
            Show();
        }

        private void Update()
        {
            if (Player.IsFinished)
            {
                // El viento se apaga con la imagen, en vez de cortarse al cambiar de escena.
                _ambience.volume = _effects.volume = Mathf.MoveTowards(_ambience.volume, 0f, Time.unscaledDeltaTime / QuietSeconds);
            }

            // Mientras dura el fundido entre escenas la historia espera, para no perder su comienzo.
            var root = GameRoot.Instance;
            if (root != null && root.IsLoading) return;
            if (Player.IsFinished)
            {
                if (root != null) root.EnterSanctuary();
                return;
            }

            if (_skip.WasPressedThisFrame())
            {
                Player.Skip();
                return;
            }

            if (_advance.WasPressedThisFrame()) Player.Advance();
            Player.Tick(Time.deltaTime);
            Show();
        }

        private void Show()
        {
            _view.Show(Player.Panel, Player.PanelTime);
            _dialog.SetDarkness(Player.Darkness);
            _effects.volume = 1f - Player.Darkness;
            if (_shownPanel != Player.PanelIndex)
            {
                _shownPanel = Player.PanelIndex;
                _dialog.SetCaption(string.IsNullOrEmpty(Player.Panel.captionKey) ? "" : Texts.Get(Player.Panel.captionKey));
            }

            var line = Player.Line;
            if (line != _shownLine)
            {
                _shownLine = line;
                _speaker = line == null ? null : Texts.Get(line.speakerKey);
            }

            _dialog.SetLine(_speaker, line == null ? null : Player.Text, Player.VisibleLetters);
        }

        private void OnCue(StoryPanel panel)
        {
            if (panel.sound != null) _effects.PlayOneShot(panel.sound);
            if (panel.cutsMusic && GameRoot.Instance != null) GameRoot.Instance.Music.Silence();
        }
    }
}
