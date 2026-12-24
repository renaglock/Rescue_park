using System;
using System.Linq;
using RescueRanch.Animals;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// La ficha del animal (maquetas Ficha y FichaMovil). Solo muestra y avisa lo que se toca.
    [RequireComponent(typeof(UIDocument))]
    public sealed class AnimalCardView : MonoBehaviour
    {
        private VisualElement _root;

        /// Tocó el botón de cuidar.
        public event Action CareRequested;
        /// Tocó el lápiz.
        public event Action RenameRequested;
        public event Action Closed;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            Texts.Localize(_root);
            _root.Q<Button>("cuidar").clicked += () => CareRequested?.Invoke();
            _root.Q<Button>("renombrar").clicked += () => RenameRequested?.Invoke();
            _root.Q<Button>("cerrar").clicked += () => Closed?.Invoke();
            Hide();
        }

        /// Muestra la ficha, o la pone al día si ya se ve.
        public void Show(AnimalCardModel model, Sprite portrait)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));
            Set("nombre", model.Name);
            Set("sexo", Texts.Get(model.SexKey));
            Set("especie", Texts.Get(model.SpeciesKey));
            Set("edad", Texts.Get(model.AgeKey, model.DaysToGrow));
            Set("peso", model.Weight);
            Set("estado", Texts.Get(model.MoodKey));
            foreach (Mood mood in Enum.GetValues(typeof(Mood))) _root.Q("estado").EnableInClassList("ficha-" + mood, mood == model.Mood);
            foreach (Sex sex in Enum.GetValues(typeof(Sex))) _root.Q("sexo").EnableInClassList("ficha-" + sex, sex == model.Sex);
            Set("personalidad", Texts.Get(model.PersonalityKey));
            Set("personalidad-efecto", Texts.Get(model.PersonalityEffectKey));
            Set("felicidad", Texts.Get("ficha_felicidad", model.Happiness));
            Set("consejo", Texts.Get(model.AdviceKey));
            Set("favorita", Texts.Get(model.HasFavorite ? "ficha_favorita_si" : "ficha_favorita_no", Texts.Get(model.FavoriteKey)));
            Set("rasgo", Texts.Get(model.TraitKey));
            Set("falta", model.MissingKeys.Count == 0 ? "" : Texts.Get("ficha_falta", string.Join(", ", model.MissingKeys.Select(Texts.Get))));
            _root.Q("falta").EnableInClassList("oculto", model.MissingKeys.Count == 0);
            Set("companeros", Mates(model));
            Bars(model);
            var care = _root.Q<Button>("cuidar");
            care.text = Texts.Get(model.CareKey);
            _root.Q("retrato").style.backgroundImage = new StyleBackground(portrait);
            _root.style.display = DisplayStyle.Flex;
            // Para el mando y el teclado: se cuida con el mismo botón que afuera.
            if (!IsOpen) care.schedule.Execute(() => care.Focus());
            IsOpen = true;
        }

        public void Hide()
        {
            IsOpen = false;
            // Lo escondido no puede quedarse con los botones del mando.
            (_root.focusController?.focusedElement as VisualElement)?.Blur();
            _root.style.display = DisplayStyle.None;
        }

        private void Set(string label, string text) => _root.Q<Label>(label).text = text;

        private static string Mates(AnimalCardModel model)
        {
            if (model.Mates.Count == 0) return Texts.Get("ficha_solo");
            var names = string.Join(", ", model.Mates);
            return model.OtherMates == 0 ? names : Texts.Get("ficha_y_mas", names, model.OtherMates);
        }

        private void Bars(AnimalCardModel model)
        {
            var bars = _root.Q("barras");
            bars.Clear();
            foreach (var need in model.Bars)
            {
                var row = new VisualElement();
                row.AddToClassList("fila");
                row.AddToClassList("ficha-barra");
                var name = new Label(Texts.Get(need.Key));
                name.AddToClassList("ficha-barra-nombre");
                var bar = new VisualElement();
                bar.AddToClassList("barra");
                var fill = new VisualElement();
                fill.AddToClassList("barra-relleno");
                fill.EnableInClassList("barra-baja", need.IsLow);
                fill.style.width = Length.Percent(need.Value);
                bar.Add(fill);
                var value = new Label(Mathf.RoundToInt(need.Value).ToString(System.Globalization.CultureInfo.InvariantCulture));
                value.AddToClassList("ficha-barra-valor");
                row.Add(name);
                row.Add(bar);
                row.Add(value);
                bars.Add(row);
            }
        }
    }
}
