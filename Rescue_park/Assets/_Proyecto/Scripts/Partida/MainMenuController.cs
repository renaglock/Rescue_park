using RescueRanch.UI;
using UnityEngine;

namespace RescueRanch.Game
{
    /// La escena MenuPrincipal: conecta los botones del menú y de las opciones con GameRoot.
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private MenuView _menu;
        [SerializeField] private OptionsView _options;
        [SerializeField] private UnityEngine.Audio.AudioMixer _mixer;

        private void Start()
        {
            var root = GameRoot.Instance;
            if (root == null)
            {
                Debug.LogWarning("[MainMenuController] Sin GameRoot: abre la escena Boot para jugar desde el menú");
                return;
            }

            _menu.Show(MenuModel.From(root.ReadSave(), Application.platform == RuntimePlatform.WebGLPlayer));
            _menu.NewGame += root.NewGame;
            _menu.Continue += root.Continue;
            _menu.Quit += GameRoot.Quit;
            _menu.Options += () => _options.SetVisible(true);
            _options.Back += () => _options.SetVisible(false);
            _options.VolumeChanged += (slider, volume) => Audio.AudioVolumes.Apply(_mixer, slider, volume);
        }
    }
}
