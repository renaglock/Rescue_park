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
        private MenuModel _model;
        private bool _confirming;

        public event Action NewGame;
        public event Action Continue;
        public event Action Options;
        public event Action Quit;

        private void Awake()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            Texts.Localize(_root);
            _root.Q<Button>("nueva").clicked += PressNewGame;
            _root.Q<Button>("continuar").clicked += () => Continue?.Invoke();
            _root.Q<Button>("opciones").clicked += () => Options?.Invoke();
            _root.Q<Button>("salir").clicked += () => Quit?.Invoke();
        }

        /// "Nueva partida". Con una partida guardada, el primer toque pide confirmar: el segundo la reemplaza.
        public void PressNewGame()
        {
            if (_model != null && _model.ShowContinue && !_confirming)
            {
                _confirming = true;
                // En la línea principal: en el móvil el menú aprieta los botones y una segunda línea se corta.
                _root.Q<Label>("nueva-texto").text = Texts.Get("menu_nueva_confirmar", _model.SavedDay);
                return;
            }

            NewGame?.Invoke();
        }

        /// Si "Nueva partida" está esperando el segundo toque.
        public bool IsConfirming => _confirming;

        public void Show(MenuModel model)
        {
            _model = model;
            _confirming = false;
            _root.Q("continuar").style.display = model.ShowContinue ? DisplayStyle.Flex : DisplayStyle.None;
            if (model.ShowContinue)
                _root.Q<Label>("continuar-detalle").text = Texts.Get(model.SavedAnimals == 1 ? "menu_continuar_detalle_uno" : "menu_continuar_detalle",
                    model.SavedDay, Texts.Get($"nivel_{model.SavedLevel}"), model.SavedAnimals);
            var newGame = _root.Q("nueva");
            // La primera vez, "Nueva partida" es el botón verde y lleva el aviso de Rosa.
            newGame.EnableInClassList("boton-verde", model.FirstTime);
            newGame.EnableInClassList("boton-doble", model.FirstTime);
            _root.Q<Label>("nueva-texto").text = Texts.Get("menu_nueva");
            _root.Q("nueva-detalle").style.display = model.FirstTime ? DisplayStyle.Flex : DisplayStyle.None;
            _root.Q("salir").style.display = model.ShowQuit ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetVisible(bool visible) => _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
