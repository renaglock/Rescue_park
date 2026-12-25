using System.Linq;
using RescueRanch.Core;
using RescueRanch.Game;
using UnityEngine;

namespace RescueRanch.View
{
    /// El patio de la entrada: dónde duerme el jugador (una carpa que después es una cabaña) y lo que ya estaba en el terreno, con la
    /// nieve del invierno. Solo escucha eventos.
    public sealed class YardView : MonoBehaviour
    {
        /// Desde este nivel la carpa es una cabaña (docs/tandas/2026-12-24.md, Preguntas).
        public const int CabinLevel = 3;

        [SerializeField] private ArtLibrary _art;
        [Tooltip("Dónde está la cama")]
        [SerializeField] private Transform _home;
        [Tooltip("La caja de transporte: solo está cuando espera un animal")]
        [SerializeField] private Transform _box;
        [SerializeField] private SeasonalProp[] _props = System.Array.Empty<SeasonalProp>();

        // Hasta dónde llega hacia atrás lo que se para en el patio, en casillas: por detrás se camina.
        private const float BaseDepth = 0.6f;
        // Lo que el dibujo deja vacío a cada lado.
        private const float SidePadding = 0.1f;

        private SanctuarySession _session;
        private SpriteRenderer _tent, _cabin;
        private bool _subscribed;

        /// Lo que ocupa en el suelo cada cosa del patio, para que no se atraviese. Cambia cuando la carpa pasa a cabaña y cuando llega la caja.
        public event System.Action<Rect[]> BasesChanged;

        /// Conecta la vista con la partida.
        public void Bind(SanctuarySession session)
        {
            Unsubscribe();
            _session = session;
            if (_tent == null)
            {
                _tent = AddHome("Carpa", _art.Get("efectos/sombra_carpa", "sombra_carpa"));
                _cabin = AddHome("Cabaña", _art.Get("efectos/sombra_48", "sombra_48"));
            }

            if (isActiveAndEnabled) Subscribe();
            Redraw();
        }

        private void OnEnable()
        {
            if (_session == null || _subscribed) return;
            Subscribe();
            Redraw();
        }

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            _session.Level.LevelChanged += OnChanged;
            _session.Clock.DayChanged += OnChanged;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            _session.Level.LevelChanged -= OnChanged;
            _session.Clock.DayChanged -= OnChanged;
        }

        private void OnChanged(int _) => Redraw();

        private void Redraw()
        {
            var season = _session.Clock.Season;
            foreach (var prop in _props) prop.Show(season);
            var cabin = _session.Level.Level >= CabinLevel;
            _tent.gameObject.SetActive(!cabin);
            _cabin.gameObject.SetActive(cabin);
            _tent.sprite = _art.Get(_art.ForSeason("objetos/carpa", season), "carpa");
            _cabin.sprite = _art.Get(_art.ForSeason("objetos/cabana", season), "cabana");
            TellBases();
        }

        /// Pone o saca la caja de transporte.
        public void ShowBox(bool visible)
        {
            if (_box.gameObject.activeSelf == visible) return;
            _box.gameObject.SetActive(visible);
            TellBases();
        }

        private void TellBases()
        {
            var solid = _props.Select(p => p.Renderer).Append(_cabin.gameObject.activeSelf ? _cabin : _tent);
            if (_box.gameObject.activeSelf) solid = solid.Append(_box.Find("Sprite").GetComponent<SpriteRenderer>());
            BasesChanged?.Invoke(solid.Select(BaseOf).ToArray());
        }

        private static Rect BaseOf(SpriteRenderer thing)
        {
            var (foot, width) = (thing.transform.position, thing.sprite.rect.width / thing.sprite.pixelsPerUnit - 2f * SidePadding);
            return new Rect(foot.x - width / 2f, foot.y, width, BaseDepth);
        }

        private SpriteRenderer AddHome(string name, Sprite shadow)
        {
            var home = new GameObject(name).AddComponent<SpriteRenderer>();
            home.transform.SetParent(_home, false);
            home.sortingOrder = SpriteSort.ForY(_home.position.y);
            SpriteSort.AddShadow(home.transform, shadow);
            return home;
        }
    }
}
