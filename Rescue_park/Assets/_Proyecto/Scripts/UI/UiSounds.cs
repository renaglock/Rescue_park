using RescueRanch.Audio;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// Suena un clic en cada botón de los documentos de la escena.
    public sealed class UiSounds : MonoBehaviour
    {
        [SerializeField] private SoundPlayer _sounds;
        [SerializeField] private UIDocument[] _documents;

        // En Start: los UIDocument arman su árbol en su OnEnable.
        private void Start()
        {
            foreach (var document in _documents) document.rootVisualElement.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
        }

        private void OnDestroy()
        {
            foreach (var document in _documents) document.rootVisualElement?.UnregisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
        }

        private void OnClick(ClickEvent e)
        {
            if (e.target is VisualElement element && (element is Button || element.GetFirstAncestorOfType<Button>() != null)) _sounds.Play(Sfx.Click);
        }
    }
}
