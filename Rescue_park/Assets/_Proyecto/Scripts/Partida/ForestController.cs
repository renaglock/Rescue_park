using System.Collections.Generic;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Exploration;
using RescueRanch.Missions;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Game
{
    /// La escena Bosque: camina por el mapa, recolecta, rescata y vuelve al parque. La partida viene de GameRoot; al abrir la escena
    /// sola en el Editor la partida la da SessionSource (el parque de muestra con las misiones 2 y 3 sin hacer).
    [DefaultExecutionOrder(-100)]
    public sealed class ForestController : MonoBehaviour
    {
        // Desde dónde se ve al animal y desde dónde se deja de oír su música.
        private const float FindDistance = 4f;
        private const float LeaveDistance = 8f;

        [SerializeField] private InputActionAsset _controls;
        [SerializeField] private GameContentAssets _content;
        [SerializeField] private TextAsset _mapText;
        [SerializeField] private Audio.SoundPlayer _sounds;
        [SerializeField] private Audio.Ambience _ambience;
        [SerializeField] private FieldMapView _mapView;
        [SerializeField] private PlayerMover _player;
        [SerializeField] private RescueSites _sites;
        [SerializeField] private ForageView _forageView;
        [SerializeField] private DayLightView _dayLight;
        [SerializeField] private HudView _hud;
        [SerializeField] private FieldView _field;
        [SerializeField] private DialogPlayer _dialog;
        [Tooltip("La flecha del primer día")]
        [SerializeField] private GuideArrow _arrow;
        [SerializeField] private AnimalNaming _naming;
        [SerializeField] private float _interactDistance = 1.4f;
        [Tooltip("GDD: de 2 a 3 segundos para soltar la red sin asustarlo")]
        [SerializeField] private float _holdSeconds = 2.5f;
        [Tooltip("Solo al abrir la escena sola en el Editor: con qué partida empieza")]
        [SerializeField] private SessionSource _source;

        private InputAction _interact, _pause;
        private ZoneMap _map;
        private ForageLayout _forage;
        private HoldTimer _hold;
        private Vector2 _entrance;
        private Season _season;
        private bool _passageOpen, _dayChanged;
        private RescueSiteView _near;
        // Lo que dice el letrero, para no volver a armar el texto en cada cuadro.
        private (string key, int a, int b) _prompt;
        private FirstDayStep _goal;

        public SanctuarySession Session { get; private set; }
        public DialogPlayer Dialog => _dialog;
        public ZoneMap Map => _map;
        /// Los animales que esperan, para las pruebas.
        public IReadOnlyList<RescueSiteView> Sites => _sites.All;
        public ForageLayout Forage => _forage;

        private void Awake()
        {
            var root = GameRoot.Instance;
            Session = root != null && root.Session != null ? root.Session : NewSession();
            if (root == null) gameObject.AddComponent<AudioListener>();
            _map = ZoneMap.Parse(_mapText.text);
            _passageOpen = Session.Rescues.PassageOpen(Zone.Forest);
            DrawMap();
            var entrance = _map.Cells(ZoneMap.Entrance)[0];
            _entrance = new Vector2(entrance.x + 0.5f, entrance.y + 0.5f);
            _player.transform.position = _entrance + Vector2.right * 1.5f;
            _player.Limit = (from, to) => _map.Slide(from, to, _passageOpen);
            _dayLight.Clock = Session.Clock;
            _ambience.Bind(Session.Clock, (x, y) => _map[x, y] == ZoneMap.Water);
            _forage = new ForageLayout(_map, Session.Forage.Forest, Session.Clock.Day);
            _forageView.Show(_forage, _season);
            _sites.Show(Session, _map);
            _hold = new HoldTimer(_holdSeconds);
            _player.GetComponent<SnowTrail>().IsSnow = IsSnow;
            _interact = _controls.FindAction("Jugador/Interactuar", true);
            _pause = _controls.FindAction("Jugador/Pausa", true);
        }

        private bool IsSnow(Vector2 point)
        {
            var cell = Cells.At(point);
            return _season == Season.Winter && !_map.IsPath(cell.x, cell.y) && _map[cell.x, cell.y] != ZoneMap.Debris && _map[cell.x, cell.y] != ZoneMap.Water;
        }

        private SanctuarySession NewSession()
        {
            var content = _content.Build();
            return _source != null ? _source.Create(content) : SanctuarySession.NewGame(content, new NewGameOptions());
        }

        private void DrawMap()
        {
            _season = Session.Clock.Season;
            _map.Frozen = _season == Season.Winter;
            _mapView.Show(_map, _season, _passageOpen);
        }

        // La UI se conecta en Start: los UIDocument arman su árbol en su OnEnable.
        private void Start()
        {
            _hud.Bind(Session, false);
            _hud.MenuRequested += BackToMenu;
            _field.Bind(Session.Forage.Backpack);
            if (GameRoot.Instance != null) GameRoot.Instance.Music.Enter(Session, Audio.MusicPlace.Forest);
        }

        private void OnEnable()
        {
            _controls.FindActionMap("Jugador", true).Enable();
            Session.Rescues.Changed += OnRescuesChanged;
            if (GameRoot.Instance != null) GameRoot.Instance.Leaving += _ambience.Leave;
        }

        private void OnDisable()
        {
            _controls.Disable();
            Session.Rescues.Changed -= OnRescuesChanged;
            if (GameRoot.Instance != null) GameRoot.Instance.Leaving -= _ambience.Leave;
        }

        private void OnRescuesChanged() => _dayChanged = true;

        private void Update()
        {
            var root = GameRoot.Instance;
            if (_dialog.IsOpen || _naming.IsOpen || (root != null && root.IsLoading))
            {
                _arrow.Target = null;
                return;
            }

            Session.Tick(Time.deltaTime);
            if (_dayChanged) StartNewDay();
            if (_pause.WasPressedThisFrame())
            {
                BackToMenu();
                return;
            }

            ShowGuide();
            Vector2 player = _player.transform.position;
            _near = _sites.Closest(player, out var distance);
            if (_near != null && distance <= FindDistance && Find(_near.Site)) return;
            if (root != null) root.Music.SetRescue(_near != null && _near.Site.found && distance <= LeaveDistance);
            // Con la caja ocupada no se puede rescatar: que no impida recoger lo que hay al lado.
            var canGather = Session.Rescues.Boxed != null && _forage.Nearest(player, _interactDistance) != null;
            if (_near != null && distance <= _interactDistance && !canGather) Rescue(player);
            else Explore(player);
        }

        // El primer día: a dónde ir.
        private void ShowGuide()
        {
            var step = Session.FirstDay.Refresh();
            // El recinto que falta se arma en el parque: igual hay que volver.
            if (step == FirstDayStep.NeedsPen) step = FirstDayStep.Return;
            var site = step == FirstDayStep.Rescue ? _sites.OfMission(FirstDay.Mission) : null;
            _arrow.Target = step == FirstDayStep.Return ? _entrance + Vector2.up * 0.6f : site == null ? (Vector2?)null : (Vector2)site.transform.position + Vector2.up;
            if (_goal == step) return;
            _goal = step;
            _hud.SetGoal(step == FirstDayStep.Rescue || step == FirstDayStep.Return ? "guia_campo_" + step : "", Session.Rescues.Boxed?.name);
        }

        private void StartNewDay()
        {
            _dayChanged = false;
            if (_season != Session.Clock.Season)
            {
                DrawMap();
                // Si el hielo se derritió con el jugador encima, sale a la entrada.
                var cell = Cells.At(_player.transform.position);
                if (!_map.IsWalkable(cell.x, cell.y, _passageOpen)) _player.transform.position = _entrance;
            }

            _forage.Refill(Session.Clock.Day);
            _forageView.Show(_forage, _season);
            _sites.Show(Session, _map);
        }

        // La primera vez que lo ve: Rosa habla, o aparece el aviso. Devuelve si se abrió una conversación.
        private bool Find(RescueSite site)
        {
            if (!Session.Rescues.Find(site)) return false;
            if (site.mission == 0)
            {
                _hud.ShowNotice(RescueTexts.Get("encontrar", site));
                return false;
            }

            var mission = Session.Missions.Get(site.mission);
            _dialog.Play(mission.FindStory, mission.AnimalName);
            return _dialog.IsOpen;
        }

        private void Rescue(Vector2 player)
        {
            var site = _near.Site;
            if (Session.Rescues.Boxed != null)
            {
                ShowPrompt("campo_caja_ocupada");
                return;
            }

            if (site.type == RescueType.NetOrFence)
            {
                ShowPrompt("campo_red");
                var done = _hold.Advance(_interact.IsPressed(), Time.deltaTime);
                _hud.SetProgress(done ? 1f : _hold.Progress);
                if (done) Help(player);
                return;
            }

            ShowPrompt(site.type == RescueType.Storm ? "campo_tormenta" : "campo_basura", site.progress, site.goal);
            _hud.SetProgress((float)site.progress / site.goal);
            if (_interact.WasPressedThisFrame()) Help(player);
        }

        private void Help(Vector2 player)
        {
            var view = _near;
            var result = Session.Rescues.Work(view.Site);
            if (result == RescueWork.BoxFull) return;
            view.RemoveNearest(player);
            _sounds.Play(Audio.Sfx.Pop);
            if (result == RescueWork.Freed) Free(view);
        }

        private void Free(RescueSiteView view)
        {
            _sites.Free(view);
            var animal = Session.Rescues.Boxed;
            RescueTexts.Name(animal, Session.Animals);
            if (!_passageOpen && Session.Rescues.PassageOpen(Zone.Forest))
            {
                _passageOpen = true;
                _mapView.OpenPassage();
            }

            // GDD: al terminar se abre la ventana del nombre, con uno ya escrito que se acepta con un toque.
            if (view.Site.mission != 0) _dialog.Play(Session.Missions.Get(view.Site.mission).FreeStory, animal.name, () => _naming.Open(animal, Session, true));
            else _naming.Open(animal, Session, true, () => _hud.ShowNotice(RescueTexts.Get("soltar", view.Site) + " " + Texts.Get("rescate_nombre", animal.name)));
        }

        private void Explore(Vector2 player)
        {
            _hold.Reset();
            _hud.SetProgress(-1f);
            var forage = _forage.Nearest(player, _interactDistance);
            if (forage != null)
            {
                ShowPrompt("campo_recoger_" + forage.Forage);
                if (!_interact.WasPressedThisFrame() || !_forage.Gather(forage, Session.Forage.Backpack)) return;
                _forageView.Refresh(forage);
                _sounds.Play(Audio.Sfx.Pop);
                return;
            }

            if (Vector2.Distance(player, _entrance) > _interactDistance)
            {
                ShowPrompt("");
                return;
            }

            ShowPrompt("campo_volver");
            if (_interact.WasPressedThisFrame()) GoHome();
        }

        private void GoHome()
        {
            _sounds.Play(Audio.Sfx.Click);
            if (GameRoot.Instance != null) GameRoot.Instance.EnterSanctuary();
            else _hud.ShowNotice(Session.Rescues.Boxed == null ? "Escena de prueba: aquí se vuelve al santuario"
                : Session.Rescues.House() ? "Escena de prueba: el animal llegó a su recinto" : "Escena de prueba: no hay recinto con lugar");
        }

        private void ShowPrompt(string key, int a = 0, int b = 0)
        {
            if (_prompt == (key, a, b)) return;
            _prompt = (key, a, b);
            _hud.SetPrompt(key, a, b);
            if (key.Length == 0) _hud.SetProgress(-1f);
        }

        private void BackToMenu()
        {
            if (GameRoot.Instance != null && !GameRoot.Instance.BackToMenu()) _hud.ShowNotice(Texts.Get("aviso_no_guardo"));
        }
    }
}
