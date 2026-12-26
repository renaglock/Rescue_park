using System;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Sanctuary;
using RescueRanch.Story;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;

namespace RescueRanch.Game
{
    /// Rosa en el parque: el primer día acompaña paso a paso (FirstDay), con lo que toca hacer en el HUD y una flecha; los demás días espera
    /// junto al letrero cuando hay una misión.
    public sealed class RosaGuide : MonoBehaviour
    {
        /// Un diálogo del primer día y el momento en que va.
        [Serializable]
        public struct Moment
        {
            public string name;
            public StoryData story;
        }

        [SerializeField] private SanctuaryController _scene;
        [SerializeField] private EditModeController _editMode;
        [SerializeField] private ForestGate _gate;
        [SerializeField] private AnimalsView _animals;
        [SerializeField] private HudView _hud;
        [SerializeField] private DialogPlayer _dialog;
        [SerializeField] private CharacterView _rosa;
        [SerializeField] private GuideArrow _arrow;
        [SerializeField] private FeelSettings _feel;
        [SerializeField] private Transform _home;
        [SerializeField] private Transform _sign;
        [SerializeField] private Transform _box;
        [SerializeField] private Moment[] _moments = Array.Empty<Moment>();

        private float _wait;
        private RouteWalker _walker;
        // Lo que dice el HUD, para no volver a armar el texto en cada cuadro.
        private (FirstDayStep step, AnimalNeed need, string name) _goal;

        private SanctuarySession Session => _scene.Session;

        /// A qué distancia está Rosa; infinito si no está en el parque.
        public float DistanceTo(Vector2 player) => _rosa.gameObject.activeSelf ? Vector2.Distance(player, _rosa.transform.position) : float.PositiveInfinity;

        private void Update()
        {
            var step = Session.FirstDay.Refresh();
            var visible = step != FirstDayStep.None || _gate.WaitingMission() != null;
            _rosa.gameObject.SetActive(visible);
            if (visible) Walk(step);
            ShowGoal(step);
            _arrow.Target = _editMode.IsEditing || _dialog.IsOpen || Session.SummaryOpen ? null : TargetOf(step);
            var root = GameRoot.Instance;
            if (_dialog.IsOpen || _scene.IsCardOpen) _wait = _feel.rosaPause;
            if (_gate.Muted || _dialog.IsOpen || _scene.IsCardOpen || Session.SummaryOpen || _editMode.IsEditing || (root != null && root.IsLoading) || (_wait -= Time.deltaTime) > 0f) return;
            var story = Session.FirstDay.TakeStory();
            if (story != null) Tell(story);
        }

        /// El jugador le habla: repite lo último que dijo. Con el primer animal en la caja, lo que toca hacer: la carta ya pasó.
        public void Talk()
        {
            var mission = _gate.WaitingMission();
            var step = Session.FirstDay.Step;
            if (step == FirstDayStep.None && mission != null) _dialog.Play(mission.LetterStory, mission.AnimalName);
            else if (step == FirstDayStep.Return) _scene.ShowNotice(_hud.Goal);
            else Tell(Session.FirstDay.LastStory);
        }

        private void Tell(string moment)
        {
            var mission = Session.Missions.Get(FirstDay.Mission);
            var story = moment == "letter" ? mission.LetterStory : moment == "home" ? mission.HomeStory : _moments.First(m => m.name == moment).story;
            _dialog.Play(story, FirstAnimalName());
        }

        // Copito puede llamarse como quiera el jugador.
        private string FirstAnimalName() => Session.Animals.Count > 0 ? Session.Animals[0].name : Session.Missions.Get(FirstDay.Mission).AnimalName;

        private void Walk(FirstDayStep step)
        {
            var spot = SpotOf(step);
            if (_walker == null)
            {
                _walker = new RouteWalker(_scene.Walk);
                _walker.Appear(BesideSign(), spot);
                _rosa.transform.position = _walker.Position;
                _rosa.Teleport();
                return;
            }

            _walker.Step(spot, _feel.rosaSpeed * Time.deltaTime);
            _rosa.transform.position = _walker.Position;
        }

        // Al lado de lo que toca hacer, sin taparlo.
        private Vector2 SpotOf(FirstDayStep step)
        {
            switch (step)
            {
                case FirstDayStep.NeedsPen:
                case FirstDayStep.Return: return (Vector2)_box.position + new Vector2(1.2f, 0.3f);
                case FirstDayStep.Care:
                    var needs = Session.FirstDay.Needs();
                    var enclosure = needs == null ? null : Session.Grid.GetPlacement(needs.enclosureId);
                    return enclosure == null ? BesideSign() : new Vector2(enclosure.X + enclosure.Item.Width + 0.8f, enclosure.Y + 0.6f);
                // Junto al camino por el que entran.
                case FirstDayStep.Visitors:
                case FirstDayStep.Build: return new Vector2(1.8f, -0.8f);
                case FirstDayStep.Free:
                case FirstDayStep.Sleep: return (Vector2)_home.position + new Vector2(-1.9f, 0.2f);
                default: return BesideSign();
            }
        }

        private Vector2 BesideSign() => (Vector2)_sign.position + new Vector2(1.5f, 0.5f);

        private Vector2? TargetOf(FirstDayStep step)
        {
            switch (step)
            {
                case FirstDayStep.Rescue: return (Vector2)_sign.position + Vector2.up * 0.6f;
                case FirstDayStep.Return: return (Vector2)_box.position + Vector2.up * 0.6f;
                case FirstDayStep.Sleep: return (Vector2)_home.position + Vector2.up * 1.6f;
                case FirstDayStep.Care:
                    var view = _animals.ViewOf(Session.FirstDay.Needs());
                    // Sobre su burbuja.
                    return view == null ? (Vector2?)null : (Vector2)view.transform.position + Vector2.up * 1.6f;
                default: return null;
            }
        }

        private void ShowGoal(FirstDayStep step)
        {
            if (!_hud.IsBound) return;
            var needs = step == FirstDayStep.Care ? Session.FirstDay.Needs() : step == FirstDayStep.Return || step == FirstDayStep.NeedsPen ? Session.Rescues.Boxed : null;
            var goal = (step, step == FirstDayStep.Care ? Session.Care.NeedOf(needs) : AnimalNeed.None, needs?.name);
            if (_goal == goal) return;
            _goal = goal;
            _hud.SetGoal(step == FirstDayStep.None ? "" : step == FirstDayStep.Care ? "guia_Care_" + goal.Item2 : "guia_" + step, goal.name);
        }
    }
}
