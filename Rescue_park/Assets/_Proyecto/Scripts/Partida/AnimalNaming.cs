using System;
using RescueRanch.Animals;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Game
{
    /// Le pone nombre a un animal: al rescatarlo, con uno ya escrito que se acepta con un toque, o desde su ficha. Mientras está
    /// abierta los controles del jugador se apagan, y quien lleva la escena detiene el reloj (IsOpen).
    public sealed class AnimalNaming : MonoBehaviour
    {
        private const int IdeaCount = 4;

        [SerializeField] private NameView _view;
        [SerializeField] private ArtLibrary _art;
        [SerializeField] private InputActionAsset _controls;

        private AnimalState _animal;
        private SanctuarySession _session;
        private Action _then;
        private int _seed;

        public bool IsOpen => _animal != null;

        private void OnEnable()
        {
            _view.Accepted += Accept;
            _view.MoreIdeas += ShowMoreIdeas;
            _view.Cancelled += Close;
        }

        private void OnDisable()
        {
            _view.Accepted -= Accept;
            _view.MoreIdeas -= ShowMoreIdeas;
            _view.Cancelled -= Close;
        }

        /// Abre la ventana y al cerrarla llama a then. isNew: recién rescatado (no se cancela, pero se puede dejar el propuesto).
        public void Open(AnimalState animal, SanctuarySession session, bool isNew, Action then = null)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (IsOpen) throw new InvalidOperationException("Ya se le está poniendo nombre a otro");
            (_animal, _session, _then, _seed) = (animal, session, then, animal.id * 7);
            _controls.FindActionMap("Jugador", true).Disable();
            _view.Show(animal.name, isNew, AnimalSheets.Portrait(_art, animal, session.Content.Species(animal.speciesId)), AnimalNames.MaxLength);
            ShowIdeas();
        }

        /// Guarda ese nombre y cierra; si no sirve, dice por qué y sigue abierta.
        public void Accept(string name)
        {
            if (!IsOpen) return;
            var error = AnimalNames.Rename(_animal, name, _session.Animals, Texts.Get("nombres_prohibidos"));
            if (error == NameError.None) Close();
            else _view.ShowMessage(Texts.Get("nombre_error_" + error));
        }

        /// Cierra sin cambiar el nombre.
        public void Close()
        {
            if (!IsOpen) return;
            _animal = null;
            _view.Hide();
            _controls.FindActionMap("Jugador", true).Enable();
            var then = _then;
            _then = null;
            then?.Invoke();
        }

        private void ShowMoreIdeas()
        {
            _seed += IdeaCount;
            ShowIdeas();
        }

        private void ShowIdeas() => _view.ShowIdeas(AnimalNames.Ideas(Texts.Get("nombres_" + _animal.sex), _session.Animals, IdeaCount, _seed));
    }
}
