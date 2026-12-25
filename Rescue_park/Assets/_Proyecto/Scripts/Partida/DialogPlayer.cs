using System;
using RescueRanch.Story;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace RescueRanch.Game
{
    /// Una conversación encima del parque o del bosque: los globos de una StoryData sin imágenes. Mientras dura, los controles
    /// del jugador se apagan, y quien lleva la escena detiene el reloj (IsOpen).
    public sealed class DialogPlayer : MonoBehaviour
    {
        [SerializeField] private StoryDialogView _view;
        [SerializeField] private InputActionAsset _controls;
        [SerializeField] private ArtLibrary _art;
        [Tooltip("El HUD y lo que se esconde mientras alguien habla")]
        [SerializeField] private UIDocument[] _hidden = Array.Empty<UIDocument>();

        private readonly TalkingFace _face = new TalkingFace(new System.Random());
        private StoryPlayer _player;
        private StoryLine _line;
        private string _speaker;
        private Action _then;

        public bool IsOpen => _player != null;

        private void Start()
        {
            _view.Advanced += Advance;
            _view.Skipped += Skip;
            if (_player == null) _view.SetVisible(false);
        }

        private void OnDestroy()
        {
            _view.Advanced -= Advance;
            _view.Skipped -= Skip;
        }

        /// Muestra la conversación y después llama a then. Sin historia (null) la llama enseguida. name reemplaza a {0} en los textos.
        public void Play(StoryData story, string name, Action then = null)
        {
            if (story == null)
            {
                then?.Invoke();
                return;
            }

            if (IsOpen) throw new InvalidOperationException("Ya hay una conversación abierta");
            _player = new StoryPlayer(story, key => Texts.Get(key, name));
            _then = then;
            _line = null;
            _controls.FindActionMap("Jugador", true).Disable();
            _controls.FindActionMap("Historia", true).Enable();
            _view.SetVisible(true);
            ShowOthers(false);
            _view.SetDarkness(0f);
            _view.SetCaption("");
        }

        public void Skip() => _player?.Skip();

        private void Advance() => _player?.Advance();

        private void Update()
        {
            if (_player == null) return;
            if (_controls.FindAction("Historia/Saltar", true).WasPressedThisFrame()) _player.Skip();
            else if (_controls.FindAction("Historia/Avanzar", true).WasPressedThisFrame()) _player.Advance();
            _player.Tick(Time.unscaledDeltaTime);
            if (_player.IsFinished)
            {
                Close();
                return;
            }

            if (_player.Line != _line)
            {
                _line = _player.Line;
                _speaker = _line == null ? null : Texts.Get(_line.speakerKey);
                _face.Turn(_line);
            }

            _face.Tick(Time.unscaledDeltaTime, _player.VisibleLetters < _player.Text.Length);
            _view.SetPortrait(_face.Sheet == null ? null : _art.Get(_face.Sheet, _face.Frame), _face.Entrance);
            _view.SetLine(_speaker, _line == null ? null : _player.Text, _player.VisibleLetters);
        }

        private void ShowOthers(bool visible)
        {
            foreach (var document in _hidden) document.rootVisualElement.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Close()
        {
            _player = null;
            _face.Turn(null);
            _view.SetLine(null, null, 0);
            _view.SetVisible(false);
            ShowOthers(true);
            _controls.FindActionMap("Historia", true).Disable();
            _controls.FindActionMap("Jugador", true).Enable();
            var then = _then;
            _then = null;
            then?.Invoke();
        }
    }
}
