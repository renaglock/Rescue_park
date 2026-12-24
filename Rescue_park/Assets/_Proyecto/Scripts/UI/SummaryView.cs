using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// El recuento del día (RF-14, maquetas Recuento y RecuentoMovil). Entra con los números subiendo desde 0 y las barras
    /// llenándose. Solo muestra: los datos salen de SummaryModel.
    [RequireComponent(typeof(UIDocument))]
    public sealed class SummaryView : MonoBehaviour
    {
        /// Cuánto dura la entrada animada.
        public const float EntrySeconds = 1.2f;

        private static readonly string[] MoodKeys = { "animo_feliz", "animo_normal", "animo_triste", "animo_enfermo" };
        // #E4F0D3, #F3EAD3, #E8E0EE y #F6DCD3 de la maqueta, como colores ya armados: nada que interpretar en el juego.
        private static readonly Color32[] MoodColors =
        {
            new Color32(0xE4, 0xF0, 0xD3, 0xFF), new Color32(0xF3, 0xEA, 0xD3, 0xFF), new Color32(0xE8, 0xE0, 0xEE, 0xFF), new Color32(0xF6, 0xDC, 0xD3, 0xFF)
        };

        private VisualElement _root;
        private SummaryModel _model;
        private float _elapsed;
        private Label _visitors, _total, _balance, _happy, _funFact;
        private VisualElement _happyFill, _goals;
        private readonly List<(Label label, int amount)> _amounts = new List<(Label, int)>();

        /// El jugador tocó "Empezar el día".
        public event Action Closed;

        public bool IsOpen => _model != null;
        /// Si la entrada animada ya terminó.
        public bool EntryDone => _elapsed >= EntrySeconds;

        private void Awake()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            Texts.Localize(_root);
            _visitors = _root.Q<Label>("visitantes");
            _total = _root.Q<Label>("total");
            _balance = _root.Q<Label>("saldo");
            _happy = _root.Q<Label>("felices");
            _funFact = _root.Q<Label>("dato");
            _happyFill = _root.Q("relleno-felices");
            _goals = _root.Q("metas");
            _root.Q<Button>("empezar").clicked += () => Closed?.Invoke();
            _root.style.display = DisplayStyle.None;
        }

        public void Show(SummaryModel model)
        {
            _model = model;
            _elapsed = 0f;
            _root.Q<Label>("titulo").text = Texts.Get("recuento_titulo", model.Day);
            _root.Q<Label>("subtitulo").text = model.Animals == 1 ? Texts.Get("recuento_subtitulo_uno") : Texts.Get("recuento_subtitulo", model.Animals);
            _root.Q<Label>("nivel").text = Texts.Get("hud_nivel", model.Level, Texts.Get($"nivel_{model.Level}"));
            _amounts.Clear();
            Rows(_root.Q("ingresos"), model.Income, "ingreso_nada");
            Rows(_root.Q("gastos"), model.Expenses, "gasto_nada");
            _root.Q<Label>("gusto").text = Texts.Get("recuento_gusto") + " " +
                                          Texts.Get(model.FavoriteKey);
            _root.Q<Label>("falto").text = Texts.Get("recuento_falto") + " " + Texts.Get(model.MissingKey);
            Moods(model);
            var events = _root.Q("eventos");
            events.Clear();
            foreach (var (key, arg) in model.Events) events.Add(new Label("• " + Texts.Get(key, arg)));
            var nextLevel = model.Goals.Count > 0;
            _root.Q<Label>("para-nivel").text = nextLevel ? Texts.Get("hud_para_nivel", model.Level + 1) : Texts.Get("hud_tope");
            _root.Q<Label>("nombre-nivel").text = nextLevel ? Texts.Get($"nivel_{model.Level + 1}") : "";
            var tomorrow = _root.Q("manana");
            tomorrow.Clear();
            foreach (var key in model.Tomorrow) tomorrow.Add(new Label("• " + Texts.Get(key)));
            _root.Q<Button>("empezar").text = Texts.Get("recuento_empezar", model.Day + 1);
            _root.style.display = DisplayStyle.Flex;
            Animate();
        }

        public void Hide()
        {
            _model = null;
            // Lo escondido no puede quedarse con los botones del mando.
            (_root.focusController?.focusedElement as VisualElement)?.Blur();
            _root.style.display = DisplayStyle.None;
        }

        private void Update()
        {
            if (_model == null || EntryDone) return;
            _elapsed += Time.unscaledDeltaTime;
            Animate();
        }

        private void Animate()
        {
            var t = Mathf.Min(1f, _elapsed / EntrySeconds);
            _visitors.text = TextFormat.Thousands(SummaryModel.CountUp(_model.Visitors, _elapsed, EntrySeconds));
            _total.text = TextFormat.Signed(SummaryModel.CountUp(_model.Total, _elapsed, EntrySeconds));
            _total.EnableInClassList("gasto", _model.Total < 0);
            _balance.text = Texts.Get("recuento_monedas", TextFormat.Thousands(SummaryModel.CountUp(_model.Balance, _elapsed, EntrySeconds)));
            _happy.text = Texts.Get("recuento_felices", SummaryModel.CountUp(_model.Happy, _elapsed, EntrySeconds), _model.HappyPercent);
            _happyFill.style.width = Length.Percent(_model.HappyPercent * t);
            _funFact.text = TextFormat.Thousands(SummaryModel.CountUp(_model.FunFact, _elapsed, EntrySeconds));
            foreach (var (label, amount) in _amounts) label.text = TextFormat.Signed(SummaryModel.CountUp(amount, _elapsed, EntrySeconds));
            GoalRows.Fill(_goals, _model.Goals, "meta", "meta-nombre", "meta-valor", t);
        }

        private void Rows(VisualElement container, List<SummaryRow> rows, string emptyKey)
        {
            container.Clear();
            if (rows.Count == 0)
            {
                var empty = new Label(Texts.Get(emptyKey));
                empty.AddToClassList("t-sec");
                container.Add(empty);
                return;
            }

            foreach (var row in rows)
            {
                var line = new VisualElement();
                line.AddToClassList("fila");
                line.AddToClassList("entre");
                line.Add(new Label(Texts.Get(row.Key, row.Args)));
                var amount = new Label();
                amount.AddToClassList("monto");
                amount.AddToClassList(row.Amount < 0 ? "gasto" : "ingreso");
                line.Add(amount);
                container.Add(line);
                _amounts.Add((amount, row.Amount));
            }
        }

        private void Moods(SummaryModel model)
        {
            var moods = _root.Q("animos");
            moods.Clear();
            for (var i = 0; i < MoodKeys.Length; i++)
            {
                var box = new VisualElement();
                box.AddToClassList("animo");
                box.style.backgroundColor = (Color)MoodColors[i];
                var count = new Label(model.Moods[i].ToString(System.Globalization.CultureInfo.InvariantCulture));
                count.AddToClassList("numero-grande");
                var name = new Label(Texts.Get(MoodKeys[i]));
                name.AddToClassList("chica");
                box.Add(count);
                box.Add(name);
                moods.Add(box);
            }
        }
    }
}
