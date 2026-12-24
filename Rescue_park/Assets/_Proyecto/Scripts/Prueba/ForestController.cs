using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Exploration;
using RescueRanch.Game;
using RescueRanch.Missions;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Playtest
{
    /// La escena Bosque: camina por el mapa, recolecta, rescata y vuelve al parque. La partida viene de GameRoot; al abrir la escena
    /// sola en el Editor usa el parque de muestra con las misiones 2 y 3 y los rescates del día sin hacer.
    [DefaultExecutionOrder(-100)]
    public sealed class ForestController : MonoBehaviour
    {
        // Desde dónde se ve al animal y desde dónde se deja de oír su música.
        private const float FindDistance = 4f;
        private const float LeaveDistance = 8f;

        [SerializeField] private InputActionAsset _controls;
        [SerializeField] private GameContentAssets _content;
        [SerializeField] private TextAsset _mapText;
        [SerializeField] private ArtLibrary _art;
        [SerializeField] private FeelSettings _feel;
        [SerializeField] private Audio.SoundPlayer _sounds;
        [SerializeField] private FieldMapView _mapView;
        [SerializeField] private PlayerMover _player;
        [SerializeField] private CharacterView _rosa;
        [SerializeField] private DayLightView _dayLight;
        [SerializeField] private HudView _hud;
        [SerializeField] private FieldView _field;
        [SerializeField] private DialogPlayer _dialog;
        [SerializeField] private float _interactDistance = 1.4f;
        [Tooltip("GDD: de 2 a 3 segundos para soltar la red sin asustarlo")]
        [SerializeField] private float _holdSeconds = 2.5f;

        private readonly List<RescueSiteView> _sites = new List<RescueSiteView>();
        private InputAction _interact, _pause;
        private ZoneMap _map;
        private ForageSpots _forage;
        private Vector2 _entrance;
        private Season _season;
        private bool _passageOpen, _dayChanged;
        private float _held;
        private RescueSiteView _near;
        // Lo que dice el letrero, para no volver a armar el texto en cada cuadro.
        private (string key, int a, int b) _prompt;

        public SanctuarySession Session { get; private set; }
        public DialogPlayer Dialog => _dialog;
        public ZoneMap Map => _map;
        /// Los animales que esperan, para las pruebas.
        public IReadOnlyList<RescueSiteView> Sites => _sites;
        public ForageSpots Forage => _forage;

        private void Awake()
        {
            var root = GameRoot.Instance;
            Session = root != null && root.Session != null ? root.Session : SampleParkData.ForForest(_content.Build());
            if (root == null) gameObject.AddComponent<AudioListener>();
            _map = ZoneMap.Parse(_mapText.text);
            _passageOpen = Session.Rescues.PassageOpen(Zone.Forest);
            DrawMap();
            var entrance = _map.Cells(ZoneMap.Entrance)[0];
            _entrance = new Vector2(entrance.x + 0.5f, entrance.y + 0.5f);
            _player.transform.position = _entrance + Vector2.right * 1.5f;
            _player.Limit = (from, to) => _map.Slide(from, to, _passageOpen);
            _dayLight.Clock = Session.Clock;
            _forage = new ForageSpots(_map, _mapView, _art, Session.Forage.Forest, Session.Clock.Day);
            _interact = _controls.FindAction("Jugador/Interactuar", true);
            _pause = _controls.FindAction("Jugador/Pausa", true);
            ShowSites();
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
            _hud.Bind(Session);
            _hud.MenuRequested += BackToMenu;
            _field.Bind(Session.Forage.Backpack);
            if (GameRoot.Instance != null) GameRoot.Instance.Music.Enter(Session, Audio.MusicPlace.Forest);
        }

        private void OnEnable()
        {
            _controls.FindActionMap("Jugador", true).Enable();
            Session.Rescues.Changed += OnRescuesChanged;
        }

        private void OnDisable()
        {
            _controls.Disable();
            Session.Rescues.Changed -= OnRescuesChanged;
        }

        private void OnRescuesChanged() => _dayChanged = true;

        private void Update()
        {
            var root = GameRoot.Instance;
            if (_dialog.IsOpen || (root != null && root.IsLoading)) return;
            Session.Tick(Time.deltaTime);
            if (_dayChanged) StartNewDay();
            if (_pause.WasPressedThisFrame())
            {
                BackToMenu();
                return;
            }

            Vector2 player = _player.transform.position;
            _near = Closest(player, out var distance);
            if (_near != null && distance <= FindDistance && Find(_near.Site)) return;
            if (root != null) root.Music.SetRescue(_near != null && _near.Site.found && distance <= LeaveDistance);
            if (_near != null && distance <= _interactDistance) Rescue(player);
            else Explore(player);
        }

        private void StartNewDay()
        {
            _dayChanged = false;
            if (_season != Session.Clock.Season)
            {
                DrawMap();
                // Si el hielo se derritió con el jugador encima, sale a la entrada.
                var player = _player.transform.position;
                if (!_map.IsWalkable(Mathf.FloorToInt(player.x), Mathf.FloorToInt(player.y), _passageOpen)) _player.transform.position = _entrance;
            }

            _forage.Refill(Session.Clock.Day);
            ShowSites();
        }

        private void ShowSites()
        {
            foreach (var view in _sites) Destroy(view.gameObject);
            _sites.Clear();
            var daily = _map.Cells(ZoneMap.Daily);
            _rosa.gameObject.SetActive(false);
            foreach (var site in Session.Rescues.In(Zone.Forest))
            {
                // Los del día, en lugares distintos entre sí y del día anterior.
                var cell = site.mission != 0 ? _map.Cells((char)('0' + site.mission))[0] : daily[(Session.Clock.Day + Session.Rescues.Daily.IndexOf(site) * 2) % daily.Count];
                var view = new GameObject($"Rescate {site.speciesId}").AddComponent<RescueSiteView>();
                view.transform.SetParent(_mapView.transform, false);
                view.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.2f);
                var blocksPath = site.mission != 0 && site.type == RescueType.Storm;
                // Las ramas van delante de los troncos, empezando por las de más cerca.
                var pieces = blocksPath ? _map.Cells(ZoneMap.Debris).OrderBy(c => c.y).Select(c => new Vector2(c.x + 0.5f, c.y - 0.1f)).ToList() : null;
                view.Init(site, _mapView, _art, _feel, _sounds, pieces);
                _sites.Add(view);
                if (site.mission != 0 && !_rosa.gameObject.activeSelf) PlaceRosa(blocksPath ? pieces[0] : (Vector2)view.transform.position);
            }
        }

        // Rosa espera junto al animal de la misión, del lado por el que se llega.
        private void PlaceRosa(Vector2 site)
        {
            var spot = _map.SpotBeside(site);
            if (spot == null) return;
            _rosa.transform.position = spot.Value;
            _rosa.gameObject.SetActive(true);
            _rosa.Teleport();
        }

        private RescueSiteView Closest(Vector2 player, out float distance)
        {
            RescueSiteView closest = null;
            distance = float.MaxValue;
            foreach (var view in _sites)
            {
                var away = view.Distance(player);
                if (away >= distance) continue;
                (distance, closest) = (away, view);
            }

            return closest;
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
                // Soltar el botón antes de tiempo no la asusta: se vuelve a empezar.
                _held = _interact.IsPressed() ? _held + Time.deltaTime : 0f;
                _field.SetProgress(_held / _holdSeconds);
                if (_held >= _holdSeconds) Help(player);
                return;
            }

            ShowPrompt(site.type == RescueType.Storm ? "campo_tormenta" : "campo_basura", site.progress, site.goal);
            _field.SetProgress((float)site.progress / site.goal);
            if (_interact.WasPressedThisFrame()) Help(player);
        }

        private void Help(Vector2 player)
        {
            _held = 0f;
            var view = _near;
            var result = Session.Rescues.Work(view.Site);
            if (result == RescueWork.BoxFull) return;
            view.RemoveNearest(player);
            _sounds.Play(Audio.Sfx.Pop);
            if (result == RescueWork.Freed) Free(view);
        }

        private void Free(RescueSiteView view)
        {
            _sites.Remove(view);
            view.SetFree();
            var animal = Session.Rescues.Boxed;
            RescueTexts.Name(animal, Session.Animals);
            if (!_passageOpen && Session.Rescues.PassageOpen(Zone.Forest))
            {
                _passageOpen = true;
                _mapView.OpenPassage();
            }

            if (view.Site.mission != 0) _dialog.Play(Session.Missions.Get(view.Site.mission).FreeStory, animal.name);
            else _hud.ShowNotice(RescueTexts.Get("soltar", view.Site) + " " + Texts.Get("rescate_nombre", animal.name));
        }

        private void Explore(Vector2 player)
        {
            _held = 0f;
            _field.SetProgress(-1f);
            var forage = _forage.Nearest(player, _interactDistance);
            if (forage != null)
            {
                ShowPrompt("campo_recoger_" + forage.Value);
                if (_interact.WasPressedThisFrame() && _forage.Gather(player, _interactDistance, Session.Forage.Backpack)) _sounds.Play(Audio.Sfx.Pop);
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
            if (GameRoot.Instance != null) GameRoot.Instance.EnterSanctuary();
            else _hud.ShowNotice(Session.Rescues.Boxed == null ? "Escena de prueba: aquí se vuelve al santuario"
                : Session.Rescues.House() ? "Escena de prueba: el animal llegó a su recinto" : "Escena de prueba: no hay recinto con lugar");
        }

        private void ShowPrompt(string key, int a = 0, int b = 0)
        {
            if (_prompt == (key, a, b)) return;
            _prompt = (key, a, b);
            _field.SetPrompt(key.Length == 0 ? "" : Texts.Get(key, a, b));
            if (key.Length == 0) _field.SetProgress(-1f);
        }

        private void BackToMenu()
        {
            if (GameRoot.Instance != null && !GameRoot.Instance.BackToMenu()) _hud.ShowNotice(Texts.Get("aviso_no_guardo"));
        }
    }
}
