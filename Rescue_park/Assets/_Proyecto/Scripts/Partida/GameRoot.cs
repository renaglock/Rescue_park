using System;
using System.Collections;
using System.IO;
using RescueRanch.Saving;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

namespace RescueRanch.Game
{
    /// Vive en la escena Boot y dura todo el juego (DontDestroyOnLoad): arma el contenido una vez, espera a Localization,
    /// abre el menú y lleva la partida entre escenas, con fundidos. Dormir guarda (Save) y "Continuar" carga.
    [DefaultExecutionOrder(-200)]
    public sealed class GameRoot : MonoBehaviour
    {
        public const string MenuScene = "MenuPrincipal";
        public const string PrologueScene = "Prologo";
        public const string SanctuaryScene = "Santuario";
        public const string ForestScene = "Bosque";

        [SerializeField] private GameContentAssets _content;
        [SerializeField] private SceneFader _fader;
        [SerializeField] private UnityEngine.Audio.AudioMixer _mixer;
        [SerializeField] private GameMusic _music;

        /// El que está vivo; null si se abrió una escena directo en el Editor, sin pasar por Boot.
        public static GameRoot Instance { get; private set; }

        public GameContent Content { get; private set; }
        /// La música del juego: dura entre escenas, así que las pistas se cruzan al viajar.
        public GameMusic Music => _music;
        /// La partida en juego; null en el menú.
        public SanctuarySession Session { get; private set; }
        /// El jugador viene del bosque: aparece junto al letrero y no en medio del parque.
        public bool ReturnedFromField { get; private set; }
        /// Dónde se guarda. Las pruebas lo cambian para no tocar la partida del jugador.
        public string SavePath { get; set; }
        /// Si hay un cambio de escena en curso.
        public bool IsLoading { get; private set; }
        /// La pantalla empieza a oscurecerse para cambiar de escena.
        public event Action Leaving;

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            SavePath = SaveGame.DefaultPath;
            Content = _content.Build();
        }

        private IEnumerator Start()
        {
            // Los volúmenes guardados en Opciones valen desde el arranque.
            foreach (var slider in UI.OptionsView.Volumes) Audio.AudioVolumes.Apply(_mixer, slider, UI.OptionsView.Volume(slider));
            // En la Web los textos no se pueden pedir sin esperar: se cargan aquí antes de mostrar nada.
            yield return LocalizationSettings.InitializationOperation;
            if (SceneManager.GetActiveScene().name != MenuScene) yield return Go(MenuScene);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// La partida guardada, o null si no hay o no se puede leer (entonces el menú no ofrece "Continuar").
        public SaveData ReadSave()
        {
            try
            {
                return SaveGame.ReadFile(SavePath);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
            {
                Debug.LogWarning($"[GameRoot] No se pudo leer la partida en {SavePath}: {e.Message}");
                return null;
            }
        }

        /// Empieza una partida: la guarda y muestra el prólogo, que después llama a EnterSanctuary.
        public void NewGame()
        {
            if (IsLoading) return;
            Session = SanctuarySession.NewGame(Content, new NewGameOptions { RescueFirstAnimal = true });
            Save();
            StartCoroutine(Go(PrologueScene));
        }

        /// Sale del parque al bosque.
        public void EnterForest()
        {
            if (IsLoading || Session == null) return;
            StartCoroutine(Go(ForestScene));
        }

        /// Entra al parque con la partida en curso, al terminar el prólogo o al volver del bosque.
        public void EnterSanctuary()
        {
            if (IsLoading || Session == null) return;
            StartCoroutine(Go(SanctuaryScene));
        }

        public void Continue()
        {
            if (IsLoading) return;
            var data = ReadSave();
            if (data == null) return;
            Session = SanctuarySession.Load(Content, data);
            foreach (var repair in Session.Repairs) Debug.LogWarning($"[GameRoot] Reparado al cargar: {repair}");
            StartCoroutine(Go(SanctuaryScene));
        }

        /// Guarda la partida en curso. Devuelve false si no hay partida o si el archivo no se pudo escribir (un antivirus o
        /// la nube pueden tenerlo tomado): la partida anterior queda intacta y quien llama avisa al jugador.
        public bool Save()
        {
            if (Session == null) return false;
            try
            {
                SaveGame.WriteFile(Session.Capture(), SavePath);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[GameRoot] No se pudo guardar la partida en {SavePath}: {e.Message}");
                return false;
            }
        }

        /// Guarda y vuelve al menú (GDD: "guardar y salir al menú"). Si no se pudo guardar, se queda en el juego y devuelve
        /// false, para no perder el día.
        public bool BackToMenu()
        {
            if (IsLoading) return true;
            if (!Save()) return false;
            Session = null;
            StartCoroutine(Go(MenuScene));
            return true;
        }

        public static void Quit() => Application.Quit();

        private IEnumerator Go(string scene)
        {
            IsLoading = true;
            Leaving?.Invoke();
            yield return _fader.FadeOut();
            ReturnedFromField = SceneManager.GetActiveScene().name == ForestScene;
            yield return SceneManager.LoadSceneAsync(scene);
            if (scene == MenuScene) _music.EnterMenu();
            yield return _fader.FadeIn();
            IsLoading = false;
        }
    }
}
