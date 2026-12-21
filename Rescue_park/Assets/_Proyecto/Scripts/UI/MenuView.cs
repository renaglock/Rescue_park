using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// El menú principal (maquetas Menu y MenuMovil). Avisa qué botón se tocó; la escena decide qué hacer.
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuView : MonoBehaviour
    {
        private VisualElement _root;

        public event Action NewGame;
        public event Action Continue;
        public event Action Options;
        public event Action Quit;

        private void Awake()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            Texts.Localize(_root);
            _root.Q<Button>("nueva").clicked += () => NewGame?.Invoke();
            _root.Q<Button>("continuar").clicked += () => Continue?.Invoke();
            _root.Q<Button>("opciones").clicked += () => Options?.Invoke();
            _root.Q<Button>("salir").clicked += () => Quit?.Invoke();
        }

        public void Show(MenuModel model)
        {
            _root.Q("continuar").style.display = model.ShowContinue ? DisplayStyle.Flex : DisplayStyle.None;
            if (model.ShowContinue)
                _root.Q<Label>("continuar-detalle").text = Texts.Get(model.SavedAnimals == 1 ? "menu_continuar_detalle_uno" : "menu_continuar_detalle",
                    model.SavedDay, Texts.Get($"nivel_{model.SavedLevel}"), model.SavedAnimals);
            var newGame = _root.Q("nueva");
            // La primera vez, "Nueva partida" es el botón verde y lleva el aviso de Rosa.
            newGame.EnableInClassList("boton-verde", model.FirstTime);
            newGame.EnableInClassList("boton-doble", model.FirstTime);
            _root.Q("nueva-detalle").style.display = model.FirstTime ? DisplayStyle.Flex : DisplayStyle.None;
            _root.Q("salir").style.display = model.ShowQuit ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetVisible(bool visible) => _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
