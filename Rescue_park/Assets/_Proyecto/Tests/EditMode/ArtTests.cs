using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.EditorTools;
using RescueRanch.Exploration;
using RescueRanch.View;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Control del arte (tanda del 20, tarea 11, y tanda del 21, tarea 2): paleta, tamaños, sin semitransparencias, contorno
    /// cerrado, sin píxeles sueltos, pies en el suelo, sin temblor, espejo correcto y la hoja de contacto.
    public class ArtTests
    {
        // Los tamaños de cuadro de la guía de pixel art del GDD, por carpeta.
        private static readonly Dictionary<string, (int w, int h)[]> Sizes = new Dictionary<string, (int, int)[]>
        {
            ["personajes"] = new[] { (16, 24) },
            ["animales"] = new[] { (16, 16), (32, 32) },
            ["tiles"] = new[] { (16, 16), (16, 32), (512, 512), (48, 32), (1024, 448), (176, 128) },
            // Los edificios miden su huella (48×48 y 64×64) y lo que es más alto que ella crece hacia arriba.
            ["objetos"] = new[] { (16, 16), (16, 24), (16, 32), (32, 16), (32, 24), (32, 32), (32, 48), (48, 32), (48, 48), (64, 48), (64, 64), (96, 72) },
            ["efectos"] = new[] { (16, 16), (8, 8), (16, 8), (32, 8), (48, 8), (64, 8), (80, 8), (48, 17), (64, 17), (48, 35), (64, 51), (80, 67) },
            ["iconos"] = new[] { (16, 16) },
            // Los bustos del cuadro de diálogo.
            ["retratos"] = new[] { (72, 80) },
            // Las capas del prólogo: los fondos cubren la imagen de 320×180 con margen para pantallas alargadas y para el paneo.
            ["prologo"] = new[] { (480, 320), (136, 64), (96, 160), (74, 86), (64, 64), (56, 28), (56, 32), (40, 72), (32, 20) }
        };

        // Cuánto puede cambiar solo entre dos cuadros seguidos: un ojo que parpadea es un píxel.
        private const int MaxLoneChanges = 2;

        private Dictionary<char, Color32> _palette;
        private List<PixelSheet> _sheets;

        [OneTimeSetUp]
        public void Load()
        {
            _palette = PixelSheet.ParsePalette(File.ReadAllText(Path.Combine(ArtGenerator.SpritesFolder, "paleta.txt")));
            _sheets = ArtGenerator.LoadSheets(_palette);
        }

        [Test]
        public void Palette_HasBetween32And48ColorsAndNoBlack()
        {
            Assert.That(_palette.Count, Is.InRange(32, 48));
            Assert.IsFalse(_palette.Values.Any(c => c.r + c.g + c.b < 30), "El contorno no es negro");
        }

        [Test]
        public void EverySheet_UsesOnlyThePaletteAndHasTheGuideSizes()
        {
            // Parse ya falla con un carácter fuera de la paleta; aquí se revisan los tamaños de la guía.
            Assert.Greater(_sheets.Count, 20);
            foreach (var sheet in _sheets)
            {
                var folder = sheet.Name.Split('/')[0];
                Assert.IsTrue(Sizes.ContainsKey(folder), $"{sheet.Name}: carpeta sin tamaños en la guía");
                Assert.Contains((sheet.FrameWidth, sheet.FrameHeight), Sizes[folder], sheet.Name);
            }
        }

        [Test]
        public void CharactersAndAnimals_HaveAClosedOutline()
        {
            var outline = ArtChecks.OutlineColors.Select(h => _palette.First(p => "#" + ColorUtility.ToHtmlStringRGB(p.Value).ToLowerInvariant() == h).Key).ToList();
            foreach (var (sheet, i) in FigureFrames())
            {
                var frame = sheet.Frame(i);
                Assert.Less(ArtChecks.FeetGap(frame), sheet.FrameHeight, $"{sheet.Name} {sheet.Frames[i]} está vacío");
                // Mientras come, la comida puede asomar por la boca.
                var allowed = sheet.Frames[i].Contains("come") ? 3 : 0;
                var gaps = ArtChecks.OutlineGaps(frame, outline);
                Assert.LessOrEqual(gaps.Count, allowed, $"{sheet.Name} {sheet.Frames[i]}: borde sin contorno en {string.Join(" ", gaps)}");
            }
        }

        [Test]
        public void FiguresAndObjects_HaveNoStrayPixels()
        {
            // Los efectos (polvo, brillos) y los tiles (texturas) pueden tener píxeles sueltos a propósito.
            var sheets = _sheets.Where(s => !s.Name.StartsWith("efectos/") && !s.Name.StartsWith("tiles/") && !s.Name.Contains("jugador_"));
            foreach (var sheet in sheets)
                for (var i = 0; i < sheet.Frames.Count; i++)
                {
                    if (sheet.Frames[i] == "-") continue;
                    var stray = ArtChecks.StrayPixels(sheet.Frame(i));
                    Assert.IsEmpty(stray, $"{sheet.Name} {sheet.Frames[i]}: píxeles sueltos en {string.Join(" ", stray)}");
                }
        }

        [Test]
        public void CharactersAndAnimals_StandOnTheLastRow()
        {
            foreach (var (sheet, i) in FigureFrames())
            {
                // Al saltar sube el cuerpo y la sombra se queda en el suelo (docs/arte.md, "Animación").
                if (sheet.Frames[i].Contains("salta") || sheet.Frames[i].Contains("feliz")) continue;
                Assert.AreEqual(0, ArtChecks.FeetGap(sheet.Frame(i)), $"{sheet.Name} {sheet.Frames[i]} no apoya los pies en la última fila");
            }
        }

        [Test]
        public void Animations_HaveNoJitterBetweenFrames()
        {
            // Las capas del jugador también: un píxel que tiembla en una capa se ve en el juego.
            var checkedPairs = 0;
            foreach (var sheet in _sheets.Where(s => s.Name.StartsWith("personajes/") || s.Name.StartsWith("animales/")))
                foreach (var frames in Animations(sheet))
                    for (var k = 0; k < frames.Count; k++, checkedPairs++)
                    {
                        int a = frames[k], b = frames[(k + 1) % frames.Count];
                        var lone = ArtChecks.LoneChanges(sheet.Frame(a), sheet.Frame(b));
                        Assert.LessOrEqual(lone, MaxLoneChanges, $"{sheet.Name}: {lone} píxeles cambian solos de {sheet.Frames[a]} a {sheet.Frames[b]}");
                    }

            Assert.Greater(checkedPairs, 0, "No encontró animaciones: ¿cambió cómo se nombran los cuadros?");
        }

        [Test]
        public void SideFrames_DoNotMoveWhenMirrored()
        {
            // "lado" mira a la derecha y el juego lo espeja para la izquierda: si no está centrado, salta al darse vuelta.
            var side = FigureFrames().Where(f => f.sheet.Frames[f.index].StartsWith("lado")).ToList();
            Assert.IsNotEmpty(side);
            foreach (var (sheet, i) in side)
                Assert.LessOrEqual(ArtChecks.MirrorShift(sheet.Frame(i)), 1, $"{sheet.Name} {sheet.Frames[i]} se corre al espejarse");
        }

        [Test]
        public void SideFrames_FaceTheSameWayAsTheFrameBefore()
        {
            var checkedPairs = 0;
            foreach (var sheet in _sheets.Where(IsFigure))
                foreach (var frames in Animations(sheet).Where(f => sheet.Frames[f[0]].StartsWith("lado")))
                    for (var k = 1; k < frames.Count; k++, checkedPairs++)
                        Assert.IsFalse(ArtChecks.FacesOpposite(sheet.Frame(frames[k - 1]), sheet.Frame(frames[k])), $"{sheet.Name} {sheet.Frames[frames[k]]} mira al revés");

            Assert.Greater(checkedPairs, 0, "No encontró animaciones de lado");
        }

        [Test]
        public void ContactSheet_HasTheSheetAtEightTimesAndTwoCopiesAtRealSize()
        {
            var sheet = _sheets.First(s => s.Name == "animales/copito");
            var grass = _sheets.First(s => s.Name == "tiles/pasto").Frame(0);
            var contact = ContactSheet.Build(sheet, _palette, grass, _sheets.First(s => s.Name == "tiles/camino_centro").Frame(0));
            try
            {
                Assert.AreEqual(Mathf.Max(sheet.Width * ContactSheet.Scale, 2 * sheet.Width + 3 * ContactSheet.Margin), contact.width);
                Assert.AreEqual(sheet.Height * ContactSheet.Scale + sheet.Height + 2 * ContactSheet.Margin, contact.height);
                // Arriba a la izquierda Copito es transparente: en la copia a ×1 sobre pasto se ve el pasto.
                var topLeft = contact.GetPixels32()[(sheet.Height + ContactSheet.Margin - 1) * contact.width + ContactSheet.Margin];
                Assert.AreEqual(_palette[grass[0, 0]], topLeft);
            }
            finally
            {
                Object.DestroyImmediate(contact);
            }
        }

        [Test]
        public void GeneratedPngs_HaveNoSemiTransparentPixelsAndAreImportedForPixelArt()
        {
            var pngs = Directory.GetFiles(ArtGenerator.GeneratedFolder, "*.png", SearchOption.AllDirectories);
            Assume.That(pngs.Length, Is.GreaterThan(0), "Corre Rescue Ranch > Generar arte");
            foreach (var png in pngs)
            {
                var texture = new Texture2D(2, 2);
                texture.LoadImage(File.ReadAllBytes(png));
                Assert.IsTrue(texture.GetPixels32().All(c => c.a == 0 || c.a == 255), $"{png} tiene píxeles semitransparentes");
                Object.DestroyImmediate(texture);
                var importer = (TextureImporter)AssetImporter.GetAtPath(png.Replace('\\', '/'));
                Assert.AreEqual(16f, importer.spritePixelsPerUnit, png);
                Assert.AreEqual(FilterMode.Point, importer.filterMode, png);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, png);
            }
        }

        [Test]
        public void DrawnSize_LeavesOutTheEmptyMargins()
        {
            var sheet = PixelSheet.Parse("# hoja: prueba\n# cuadro: 4x4\n# columnas: 1\n# pivote: abajo\n# cuadros: a\n....\n.x..\n.xx.\n....", new Dictionary<char, Color32> { ['x'] = Color.white });
            // El alto se cuenta desde el suelo del cuadro.
            Assert.AreEqual(new Vector2Int(2, 3), sheet.DrawnSize());
        }

        [Test]
        public void Snow_CoversTheTopWithoutChangingTheShape()
        {
            var palette = "x10A".ToDictionary(c => c, _ => (Color32)Color.white);
            string Sheet(string pivot) => $"# hoja: prueba\n# cuadro: 2x8\n# columnas: 1\n# pivote: {pivot}\n# cuadros: a\nx.\nx.\nxx\nxx\nxx\nxx\nxx\nxx";
            var snowy = PixelSheet.Parse(Sheet("abajo"), palette).WithSnow("nevada", 2);
            Assert.AreEqual("nevada", snowy.Name);
            // La punta y los costados llevan la sombra fría, para que se vea sobre el suelo nevado.
            Assert.AreEqual("11xx", $"{snowy.At(0, 0)}{snowy.At(0, 1)}{snowy.At(0, 2)}{snowy.At(1, 7)}");
            Assert.AreEqual(PixelSheet.Transparent, snowy.At(1, 0));
            // Un tile que sigue en la casilla de arriba no junta nieve en esa columna.
            var tile = PixelSheet.Parse(Sheet("centro"), palette).WithSnow("tile", 2);
            Assert.AreEqual("x1", $"{tile.At(0, 0)}{tile.At(1, 2)}");
        }

        [Test]
        public void Snow_CoversTheRoofAroundTheChimney()
        {
            var palette = "x10A".ToDictionary(c => c, _ => (Color32)Color.white);
            var rows = Enumerable.Range(0, 24).Select(y => y < 6 ? "......xx......" : "xxxxxxxxxxxxxx");
            var sheet = PixelSheet.Parse("# hoja: casa\n# cuadro: 14x24\n# columnas: 1\n# pivote: abajo\n# cuadros: a\n" + string.Join("\n", rows), palette).WithSnow("nevada", 6);
            Assert.AreNotEqual('x', sheet.At(6, 0), "Arriba de la chimenea hay nieve");
            Assert.AreEqual('x', sheet.At(6, 4), "Pero no la tapa entera");
            Assert.AreNotEqual('x', sheet.At(6, 7), "Y el techo de atrás también está nevado");
            Assert.AreNotEqual('x', sheet.At(2, 7));
        }

        [Test]
        public void Winter_CoversThePark()
        {
            // La nieve es blanco azulado con sombras frías, no gris: el pasto de invierno usa solo su rampa.
            var winter = _sheets.First(s => s.Name == "tiles/pasto_invierno").Frame(0).Cast<char>().Distinct();
            CollectionAssert.AreEquivalent(new[] { '1', '0', 'A' }, winter);
            foreach (var sheet in new[] { "objetos/tienda", "objetos/clinica", "objetos/arbol", "objetos/cabana", "objetos/reja_vieja", "tiles/cerca", "objetos/bosque_altos", "objetos/invernadero", "objetos/letrero" })
                Assert.IsTrue(_sheets.Any(s => s.Name == sheet + "_invierno"), sheet);
        }

        [Test]
        public void ForestGround_MatchesTheMap()
        {
            // El sendero y la laguna salen de Bosque.txt: si cambia el mapa, hay que correr herramientas/arte/dibujar/bosque.py.
            var map = ZoneMap.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "_Proyecto", "Datos", "Mapas", "Bosque.txt")));
            var trail = _sheets.First(s => s.Name == "tiles/bosque_sendero");
            var pond = _sheets.First(s => s.Name == "tiles/bosque_laguna");
            var box = FieldMapView.PondBox(map);
            Assert.AreEqual((map.Width + FieldMapView.PathLead, map.Height), (trail.FrameWidth / 16, trail.FrameHeight / 16));
            Assert.AreEqual((box.width, box.height), (pond.FrameWidth / 16, pond.FrameHeight / 16));
            for (var x = 0; x < map.Width; x++)
                for (var y = 0; y < map.Height; y++)
                {
                    var row = (map.Height - 1 - y) * 16 + 8;
                    var painted = trail.At((x + FieldMapView.PathLead) * 16 + 8, row) != PixelSheet.Transparent;
                    if (map.IsPath(x, y)) Assert.IsTrue(painted, $"Falta sendero en ({x}, {y})");
                    // Lejos del sendero no hay sendero: en las curvas puede asomarse un poco a la casilla de al lado.
                    else if (!Near(map, x, y, map.IsPath)) Assert.IsFalse(painted, $"Sobra sendero en ({x}, {y})");
                    if (map[x, y] != ZoneMap.Water) continue;
                    var wet = pond.At((x - box.x) * 16 + 8, (box.yMax - 1 - y) * 16 + 8);
                    Assert.That(wet, Is.Not.EqualTo(PixelSheet.Transparent), $"Falta agua en ({x}, {y})");
                }
        }

        private static bool Near(ZoneMap map, int x, int y, System.Func<int, int, bool> kind) =>
            Enumerable.Range(-1, 3).Any(dx => Enumerable.Range(-1, 3).Any(dy => kind(x + dx, y + dy)));

        [Test]
        public void Grass_RepeatsWithoutASeam()
        {
            // El borde de la derecha sigue en el de la izquierda: ahí no cambian más píxeles que entre dos columnas del medio.
            var grass = _sheets.First(s => s.Name == "tiles/pasto").Frame(0);
            var size = grass.GetLength(0);
            int Changes(int a, int b, bool rows) => Enumerable.Range(0, size).Count(i => rows ? grass[i, a] != grass[i, b] : grass[a, i] != grass[b, i]);
            foreach (var rows in new[] { false, true })
                Assert.LessOrEqual(Changes(size - 1, 0, rows), Enumerable.Range(0, size - 1).Max(i => Changes(i, i + 1, rows)));
        }

        [Test]
        public void Species_AreAsTallAsTheGuideSays()
        {
            // docs/arte.md, "Escala": la persona mide 16 px.
            int Height(string sheet) => _sheets.First(s => s.Name == sheet).DrawnSize().y;
            var person = Height("personajes/visitante_1");
            Assert.AreEqual(16, person);
            foreach (var smaller in new[] { "panda_rojo", "mono_capuchino", "zorro", "coati", "perezoso", "mapache" }) Assert.Less(Height("animales/" + smaller), person, smaller);
            foreach (var species in _sheets.Where(s => s.Name.StartsWith("animales/") && s.Name.EndsWith("_cria")))
                Assert.Less(species.DrawnSize().y, Height(species.Name.Replace("_cria", "")), species.Name);
        }

        [Test]
        public void Library_HasEveryFrameAndTheSeasons()
        {
            var library = AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtGenerator.LibraryPath);
            Assume.That(library, Is.Not.Null, "Corre Rescue Ranch > Generar arte");
            foreach (var sheet in _sheets)
            {
                foreach (var frame in sheet.Frames.Where(f => f != "-")) Assert.IsNotNull(library.Get(sheet.Name, frame), $"{sheet.Name} {frame}");
                // De aquí salen la distancia entre animales, la altura de la burbuja y las sombras.
                Assert.AreEqual((Vector2)sheet.DrawnSize() / 16f, library.DrawnSize(sheet.Name), sheet.Name);
            }

            Assert.AreEqual("tiles/pasto_otono", library.ForSeason("tiles/pasto", Core.Season.Autumn));
            Assert.AreEqual("tiles/pasto", library.ForSeason("tiles/pasto", Core.Season.Spring));
            Assert.AreEqual(4, library.Sequence("personajes/jugador", "abajo_camina").Length);
        }

        // Personajes y animales completos: las capas del jugador (cuerpo, ropa y pelo) son partes sueltas a propósito.
        private static bool IsFigure(PixelSheet sheet) =>
            (sheet.Name.StartsWith("personajes/") || sheet.Name.StartsWith("animales/")) && !sheet.Name.Contains("jugador_");

        private IEnumerable<(PixelSheet sheet, int index)> FigureFrames() =>
            _sheets.Where(IsFigure).SelectMany(s => Enumerable.Range(0, s.Frames.Count).Where(i => s.Frames[i] != "-").Select(i => (s, i)));

        // Los cuadros de cada animación, en orden: "abajo_camina0" a "abajo_camina3" son la animación "abajo_camina".
        private static IEnumerable<List<int>> Animations(PixelSheet sheet) =>
            Enumerable.Range(0, sheet.Frames.Count).Where(i => sheet.Frames[i] != "-")
                .GroupBy(i => sheet.Frames[i].TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'))
                .Select(g => g.ToList()).Where(g => g.Count > 1);
    }
}
