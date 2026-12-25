using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Game;
using RescueRanch.Inventory;
using RescueRanch.Sanctuary;
using RescueRanch.Saving;
using RescueRanch.UI;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RescueRanch.Tests
{
    /// Recorre todas las pantallas, en PC y en móvil, con los textos y números más largos que pueden salir. Falla si algo se corta, se
    /// sale o se tapa (ScreenCheck), o si falta un texto.
    public class ReadabilityTests
    {
        private const int ManyCoins = 9_999_999;
        private const int LateDay = 999;
        private const int ManyAnimals = 100;
        private const string LongAnimalName = "Wenceslao Mm";
        private const string LongName = "Queltehue Mayor";

        private readonly List<string> _problems = new List<string>();
        private Dictionary<string, string> _texts, _faces;
        private readonly List<PanelSize> _panels = new List<PanelSize>();

        [SetUp]
        public void SetUp()
        {
            _problems.Clear();
            var file = Path.Combine(Application.dataPath, "_Proyecto", "Settings", "Localization", "textos_ui.tsv");
            var lines = File.ReadAllLines(file).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('\t')).ToList();
            _texts = lines.ToDictionary(p => p[0], p => p[1]);
            _faces = lines.Where(p => p.Length == 3).ToDictionary(p => p[0], p => p[2]);
        }

        [TearDown]
        public void TearDown()
        {
            // Si una corrutina falla, el using de la prueba no se cierra.
            foreach (var panel in _panels) panel.Dispose();
            _panels.Clear();
            if (GameRoot.Instance != null) Object.DestroyImmediate(GameRoot.Instance.gameObject);
        }

        [UnityTest]
        public IEnumerator Hud_EveryLevelAndNotice_ReadsWhole()
        {
            yield return LoadScene("PruebaDiaUno");
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            var hud = Object.FindAnyObjectByType<HudView>();
            foreach (var size in Captures.Sizes)
                using (Resize(size.width, size.height))
                {
                    for (var level = 1; level <= scene.Session.Content.Levels.MaxLevel; level++)
                    {
                        hud.Bind(LateGame(scene.Session, level));
                        yield return Check($"HUD {size.name}, nivel {level}", "monedas");
                    }

                    foreach (var key in Keys("guia_").Where(k => k != "guia_titulo"))
                    {
                        hud.SetGoal(key, LongAnimalName);
                        yield return Check($"Objetivo {size.name}, {key}", "objetivo-texto");
                    }

                    hud.SetGoal("");

                    foreach (var key in Keys("aviso_", "cama_", "caja_", "reja_", "rescate_encontrar_", "rescate_soltar_"))
                    {
                        var text = Filled(key);
                        // Al soltarlo, el aviso trae además su nombre.
                        hud.ShowNotice(key.StartsWith("rescate_soltar", StringComparison.Ordinal) ? text + " " + Filled("rescate_nombre") : text);
                        yield return Check($"Aviso {size.name}, {key}", "aviso-texto");
                    }
                }

            Report();
        }

        [UnityTest]
        public IEnumerator Summary_WorstDay_ReadsWhole()
        {
            yield return LoadScene("PruebaDiaUno");
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            var summary = Object.FindAnyObjectByType<SummaryView>();
            scene.SetHudVisible(false);
            scene.enabled = false;
            var species = scene.Session.Content.AllSpecies.Select(s => s.Id).ToList();
            foreach (var size in Captures.Sizes)
                using (Resize(size.width, size.height))
                    for (var i = 0; i <= species.Count; i++)
                    {
                        var level = i % scene.Session.Content.Levels.MaxLevel + 1;
                        var needs = (VisitorNeed[])Enum.GetValues(typeof(VisitorNeed));
                        summary.Show(SummaryModel.From(WorstDay(level, i < species.Count ? species[i] : null, needs[i % needs.Length], i % 2 == 0), LateGame(scene.Session, level)));
                        yield return new WaitForSecondsRealtime(SummaryView.EntrySeconds + 0.1f);
                        var body = summary.GetComponent<UIDocument>().rootVisualElement.Q<ScrollView>("cuerpo");
                        foreach (var part in new[] { 0f, 0.5f, 1f })
                        {
                            body.scrollOffset = new Vector2(0f, part * Mathf.Max(0f, body.contentContainer.layout.height - body.contentViewport.layout.height));
                            yield return Check($"Recuento {size.name}, nivel {level}, caso {i}, bajado {part}", "empezar");
                        }
                    }

            Report();
        }

        [UnityTest]
        public IEnumerator Catalog_EveryItemAndReason_ReadsWhole()
        {
            yield return LoadScene("Prueba");
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            var edit = Object.FindAnyObjectByType<EditModeController>();
            var view = Object.FindAnyObjectByType<EditView>();
            edit.SetEditing(true);
            yield return null;
            edit.enabled = false;
            foreach (var panel in Object.FindObjectsByType<EditPanel>(FindObjectsSortMode.None)) panel.enabled = false;
            var items = scene.Catalog.ForSale.Select(i => i.Definition).ToList();
            var longest = items.OrderByDescending(i => _texts["objeto_" + i.Id].Length).First();
            foreach (var size in Captures.Sizes)
                using (Resize(size.width, size.height))
                {
                    view.ShowTotals(ManyCoins, 9999f);
                    // Todo abierto y, después, todo cerrado: los dos textos de la tarjeta.
                    foreach (var unlocked in new[] { true, false })
                    {
                        view.Open(scene.Catalog.ForSale, _ => unlocked, 1);
                        foreach (var item in items)
                        {
                            view.ShowItem(item, false, EditError.None, false);
                            yield return Check($"Catálogo {size.name}, {item.Id}", "mensaje-titulo");
                        }
                    }

                    foreach (EditError error in Enum.GetValues(typeof(EditError)))
                        foreach (var moving in new[] { false, true })
                        {
                            view.ShowItem(longest, moving, error, error == EditError.None && moving);
                            yield return Check($"Construir {size.name}, {error}", "mensaje-detalle");
                        }
                }

            Report();
        }

        [UnityTest]
        public IEnumerator Dialogs_EveryLine_ReadsWhole()
        {
            yield return LoadScene("PruebaDiaUno");
            Object.FindAnyObjectByType<SanctuaryController>().SetHudVisible(false);
            var dialog = Object.FindAnyObjectByType<StoryDialogView>();
            Object.FindAnyObjectByType<DialogPlayer>().enabled = false;
            var art = UnityEditor.AssetDatabase.LoadAssetAtPath<RescueRanch.View.ArtLibrary>("Assets/_Proyecto/Arte/Arte.asset");
            var root = dialog.GetComponent<UIDocument>().rootVisualElement;
            foreach (var size in Captures.Sizes)
                using (Resize(size.width, size.height))
                {
                    dialog.SetVisible(true);
                    dialog.SetDarkness(0f);
                    foreach (var key in Keys("mision_", "prologo_").Where(k => k != "prologo_despues"))
                    {
                        var text = Filled(key);
                        // Las líneas de los vecinos van con su retrato, que deja menos lugar.
                        dialog.SetPortrait(_faces.TryGetValue(key, out var face) ? art.Get("retratos/tito", face == "llave" ? "normal" : face) : null, 1f);
                        dialog.SetLine(_texts["persona_mujer_mayor"], text, text.Length);
                        yield return Check($"Diálogo {size.name}, {key}", "texto");
                        if (face != null && root.Q("retrato").worldBound.Overlaps(root.Q("saltar").worldBound)) _problems.Add($"{size.name}, {key}: el retrato tapa Saltar");
                    }

                    dialog.SetPortrait(null, 0f);
                    dialog.SetLine(null, null, 0);
                    dialog.SetCaption(_texts["prologo_despues"]);
                    yield return Check($"Título {size.name}", "titulo");
                    dialog.SetCaption("");
                }

            Report();
        }

        [UnityTest]
        public IEnumerator Field_EveryPrompt_ReadsWhole()
        {
            yield return LoadScene("Bosque");
            Object.FindAnyObjectByType<ForestController>().enabled = false;
            var session = Object.FindAnyObjectByType<ForestController>().Session;
            foreach (Forage kind in Enum.GetValues(typeof(Forage))) session.Forage.Backpack.Add(kind, 888 - session.Forage.Backpack.Count(kind));
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Bind(LateGame(session, 4));
            foreach (var size in Captures.Sizes)
                using (Resize(size.width, size.height))
                    foreach (var key in Keys("campo_", "parque_"))
                    {
                        hud.SetPrompt(key, Filling(key));
                        hud.SetProgress(0.5f);
                        hud.ShowNotice(Filled("caja_sin_recinto"));
                        yield return Check($"Letrero {size.name}, {key}", "letrero-texto");
                    }

            Report();
        }

        [UnityTest]
        public IEnumerator AnimalCard_EverySpeciesPersonalityAndNeed_ReadsWhole()
        {
            yield return LoadScene("PruebaDiaUno");
            var session = LateGame(Object.FindAnyObjectByType<SanctuaryController>().Session, 5);
            var card = Object.FindAnyObjectByType<AnimalCardView>();
            HideHud();
            foreach (var animal in session.Animals.Take(12)) (animal.enclosureId, animal.name) = (1, LongAnimalName);
            var one = session.Animals[0];
            var species = Keys("rasgo_").Select(k => k.Substring("rasgo_".Length)).ToList();
            var (personalities, favorites) = (Enum.GetValues(typeof(Animals.Personality)), Enum.GetValues(typeof(Animals.FavoriteDecoration)));
            foreach (var size in Captures.Sizes)
                using (Resize(size.width, size.height))
                    for (var i = 0; i < species.Count; i++)
                    {
                        (one.speciesId, one.weightKg, one.ageDays) = (species[i], 260f, i % 2 * 500);
                        one.sex = i % 2 == 0 ? Animals.Sex.Female : Animals.Sex.Male;
                        one.personality = (Animals.Personality)personalities.GetValue(i % personalities.Length);
                        one.favoriteDecoration = (Animals.FavoriteDecoration)favorites.GetValue(i % favorites.Length);
                        (one.isSick, one.food, one.water, one.fun) = (i % 5 == 0, i % 5 == 1 ? 0 : 100, i % 5 == 2 ? 0 : 100, i % 5 == 3 ? 0 : 100);
                        card.Show(AnimalCardModel.From(one, session), null);
                        yield return Check($"Ficha {size.name}, {species[i]}", "consejo");
                    }

            Report();
        }

        [UnityTest]
        public IEnumerator Naming_EveryMessage_ReadsWhole()
        {
            yield return LoadScene("PruebaDiaUno");
            var view = Object.FindAnyObjectByType<NameView>();
            HideHud();
            foreach (var size in Captures.Sizes)
                using (Resize(size.width, size.height))
                    foreach (var key in Keys("nombre_error_"))
                    {
                        view.Show(LongAnimalName, key == "nombre_error_Rude", null, AnimalNames.MaxLength);
                        view.ShowIdeas(Enumerable.Repeat(LongAnimalName, 4));
                        view.ShowMessage(_texts[key]);
                        yield return Check($"Nombre {size.name}, {key}", "mensaje");
                    }

            Report();
        }

        [UnityTest]
        public IEnumerator MenuAndOptions_ReadWhole()
        {
            yield return LoadScene("Boot");
            yield return GameFlowTests.WaitForScene(GameRoot.MenuScene);
            var menu = Object.FindAnyObjectByType<MenuView>();
            var options = Object.FindAnyObjectByType<OptionsView>();
            var saved = new SaveData { day = LateDay, level = 4 };
            for (var i = 0; i < 188; i++) saved.animals.Add(new Animals.AnimalState());
            foreach (var size in Captures.Sizes)
                using (Resize(size.width, size.height))
                {
                    menu.Show(MenuModel.From(null, false));
                    yield return Check($"Menú {size.name}, primera vez", "nueva-detalle");
                    menu.Show(MenuModel.From(saved, false));
                    yield return Check($"Menú {size.name}, con partida", "continuar-detalle");
                    using (var click = NavigationSubmitEvent.GetPooled())
                    {
                        var button = menu.GetComponent<UIDocument>().rootVisualElement.Q<Button>("nueva");
                        click.target = button;
                        button.SendEvent(click);
                    }

                    Assert.IsTrue(menu.IsConfirming);
                    yield return Check($"Menú {size.name}, confirmar", "nueva-texto");
                    var root = menu.GetComponent<UIDocument>().rootVisualElement;
                    root.style.display = DisplayStyle.None;
                    options.SetVisible(true);
                    foreach (var tab in new[] { "sonido", "pantalla", "controles" })
                    {
                        var panels = options.GetComponent<UIDocument>().rootVisualElement;
                        panels.Q("panel-sonido").EnableInClassList("oculto", tab != "sonido");
                        panels.Q("panel-pantalla").EnableInClassList("oculto", tab != "pantalla");
                        panels.Q("panel-controles").EnableInClassList("oculto", tab != "controles");
                        // El valor más largo, sin mover los deslizadores: guardan en las preferencias de este PC.
                        foreach (var volume in OptionsView.Volumes) panels.Q<Label>(volume + "-valor").text = "100 %";
                        yield return Check($"Opciones {size.name}, {tab}", "volver");
                    }

                    options.SetVisible(false);
                    root.style.display = DisplayStyle.Flex;
                }

            Report();
        }

        // La ventana tapa el HUD a propósito.
        private static void HideHud() => Object.FindAnyObjectByType<HudView>().GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;

        private PanelSize Resize(int width, int height)
        {
            var panel = new PanelSize(width, height);
            _panels.Add(panel);
            return panel;
        }

        private static IEnumerator LoadScene(string name)
        {
            yield return CaptureTests.Load($"Assets/_Proyecto/Escenas/{name}.unity");
            for (var i = 0; i < 5; i++) yield return null;
        }

        // La misma partida, muy avanzada: monedas, día y metas con todos sus dígitos.
        private static SanctuarySession LateGame(SanctuarySession session, int level)
        {
            var data = session.Capture();
            (data.level, data.coins, data.day, data.satisfiedVisitors, data.daysWithoutSick) = (level, ManyCoins, LateDay, 1888, 3);
            (data.openedDay, data.rescueDay) = (0, 0);
            // Cien de cada ánimo: tristes, normales, felices y enfermos.
            data.animals.RemoveAll(a => a.id > ManyAnimals);
            for (var i = data.animals.Count; i < 4 * ManyAnimals; i++)
                data.animals.Add(new Animals.AnimalState
                {
                    id = 10_000 + i,
                    name = $"Animal {i}",
                    speciesId = "Conejo",
                    isSick = i % 4 == 0,
                    food = 33f * (i % 4),
                    water = 33f * (i % 4),
                    fun = 33f * (i % 4)
                });
            return SanctuarySession.Load(session.Content, data);
        }

        private static DaySummary WorstDay(int level, string favorite, VisitorNeed missing, bool paid)
        {
            var day = new DaySummary
            {
                Day = LateDay,
                Level = level,
                Visitors = 288,
                SatisfiedVisitors = 288,
                Satisfaction = 1f,
                FavoriteSpeciesId = favorite,
                MissingNeed = missing,
                TicketIncome = 28800,
                ShopIncome = 18888,
                SnackIncome = 18888,
                AntlerIncome = 8888,
                RationCost = 8888,
                RationsPaid = paid,
                SickAnimals = 88,
                Conceptions = 28,
                WagesDue = 8888,
                WagesPaid = paid ? 8888 : 0,
                LitterOnGround = 188,
                LeveledUp = true,
                CoinsAtEnd = ManyCoins
            };
            for (var i = 0; i < 28; i++) day.Births.Add(new Animals.AnimalState());
            return day;
        }

        private IEnumerable<string> Keys(params string[] prefixes) => _texts.Keys.Where(k => prefixes.Any(p => k.StartsWith(p, StringComparison.Ordinal)));

        // El texto con datos largos en vez de {0}, {1} y {2}.
        private string Filled(string key)
        {
            var text = Texts.Get(key);
            if (key.StartsWith("rescate_encontrar", StringComparison.Ordinal) || key.StartsWith("rescate_soltar", StringComparison.Ordinal))
                return string.Format(text, _texts["un_MonoCapuchino"], _texts["el_MonoCapuchino"], "El mono capuchino");
            return string.Format(text, Filling(key));
        }

        private object[] Filling(string key) =>
            new object[] { key.StartsWith("campo_", StringComparison.Ordinal) ? "8" : key.StartsWith("parque_", StringComparison.Ordinal) ? LongAnimalName : LongName, key == "caja_sin_recinto" ? _texts["objeto_AviarioMediano"] : "8" };

        // shows: el texto que tiene que verse; sin él, una pantalla escondida pasaría.
        private IEnumerator Check(string where, string shows)
        {
            for (var i = 0; i < Captures.FramesToSettle; i++) yield return null;
            var documents = Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None);
            if (!ScreenCheck.Shows(documents, shows)) _problems.Add($"{where}: no se ve {shows}");
            _problems.AddRange(ScreenCheck.Problems(documents).Select(p => $"{where}: {p}"));
        }

        private void Report()
        {
            var file = Path.Combine(Application.dataPath, "..", "Logs", $"legibilidad-{TestContext.CurrentContext.Test.MethodName}.txt");
            File.WriteAllLines(file, _problems);
            // El mismo problema se repite en muchos casos: con unos pocos basta para saber qué arreglar.
            Assert.IsEmpty(_problems, $"{_problems.Count} problemas (todos en Logs/legibilidad-*.txt):\n" + string.Join("\n", _problems.Take(12)));
        }
    }
}
