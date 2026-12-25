using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Game;
using RescueRanch.Sanctuary;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace RescueRanch.Tests
{
    /// El jugador camina de verdad, con el joystick, contra cada cosa que se construye y cada cosa del patio, por sus 4 lados
    /// (decisión 26). La tabla con lo que choca y lo que se pisa queda en Logs/choques.md.
    public class SolidParkTests
    {
        private const string DayOne = "Assets/_Proyecto/Escenas/PruebaDiaUno.unity";
        private const string Sample = "Assets/_Proyecto/Escenas/Prueba.unity";
        private const float Fast = 8f;
        // Desde dónde camina, a cuántas casillas del objeto.
        private const float RunUp = 1.2f;

        private static readonly (string name, Vector2 direction)[] Sides =
        {
            ("izquierda", Vector2.right), ("derecha", Vector2.left), ("abajo", Vector2.up), ("arriba", Vector2.down)
        };

        private SanctuaryController _scene;
        private Transform _player;
        private Gamepad _pad;
        private bool _entered, _crossed;

        [SetUp]
        public void SetUp() => _pad = InputSystem.AddDevice<Gamepad>();

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            InputSystem.RemoveDevice(_pad);
        }

        private IEnumerator Load(string path)
        {
            yield return CaptureTests.Load(path);
            for (var i = 0; i < 5; i++) yield return null;
            _scene = Object.FindAnyObjectByType<SanctuaryController>();
            _player = Object.FindAnyObjectByType<PlayerMover>().transform;
            _scene.Gate.Muted = true;
        }

        // Camina hacia el rectángulo por un lado, a la altura de lane (0 a 1 a lo largo de ese lado).
        private IEnumerator WalkAt(Rect solid, Vector2 direction, float lane)
        {
            var along = new Vector2(Mathf.Lerp(solid.xMin, solid.xMax, lane), Mathf.Lerp(solid.yMin, solid.yMax, lane));
            var start = direction.x != 0f ? new Vector2(direction.x > 0f ? solid.xMin - RunUp : solid.xMax + RunUp, along.y)
                : new Vector2(along.x, direction.y > 0f ? solid.yMin - RunUp : solid.yMax + RunUp);
            var length = 2f * RunUp + (direction.x != 0f ? solid.width : solid.height);
            // Si ahí hay otra cosa (el arbusto junto a la cabaña), parte de más lejos: en el juego tampoco se puede estar ahí.
            for (; _scene.Walk.IsBlocked(start) || _scene.Walk.IsBlocked(start + 0.5f * direction); length += 0.25f) start -= 0.25f * direction;
            (_entered, _crossed) = (false, false);
            _player.position = start;
            InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = direction });
            // Un poco más de lo que tarda en cruzarlo; al salir por el otro lado ya se sabe.
            for (var time = 0f; time < length / 4f + 0.3f && !_crossed; time += Time.deltaTime)
            {
                yield return null;
                Vector2 at = _player.position;
                _entered |= at.x > solid.xMin && at.x < solid.xMax && at.y >= solid.yMin && at.y < solid.yMax;
                _crossed = Vector2.Dot(at - start, direction) > length - RunUp;
            }

            Assert.Greater(Vector2.Distance(start, _player.position), 0.3f, $"No caminó hacia {solid} desde {start}");
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return null;
        }

        // Los puentes primero: el agua que los sostiene no se puede quitar antes.
        private static void Clear(ParkGrid grid)
        {
            foreach (var placed in grid.Placements.Reverse().OrderBy(p => p.Item.Kind != ItemKind.Bridge).ToList()) grid.Remove(placed.Id, false);
        }

        private static bool IsWalked(ItemDefinition item) =>
            item.Kind == ItemKind.Path || item.Kind == ItemKind.Bridge || item.CountsAsPath || ParkWalk.IsWalkedOver(item);

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator EveryItem_FromItsFourSides_StopsThePlayerOrIsWalkedOver()
        {
            yield return Load(DayOne);
            var grid = _scene.Session.Grid;
            Clear(grid);
            Time.timeScale = Fast;
            var table = new List<string> { "| Objeto | Izquierda | Derecha | Abajo | Arriba |", "| --- | --- | --- | --- | --- |" };
            var wrong = new List<string>();
            foreach (var item in _scene.Session.Content.Items)
            {
                var (x, y) = item.Id == EntranceRules.DecoratedEntranceItem ? (0, 0) : (12, 8);
                var placed = new List<PlacedItem>();
                if (item.Kind == ItemKind.Bridge)
                    for (var i = 0; i < item.Width * item.Height; i++) placed.Add(grid.Place(_scene.Session.Content.Item("Arroyo"), x + i % item.Width, y + i / item.Width, 0));
                placed.Add(grid.Place(item, x, y, 0));
                var row = $"| {item.Id} |";
                foreach (var (name, direction) in Sides)
                {
                    // La entrada decorada está en la esquina del parque: a su izquierda no se camina.
                    if (x == 0 && direction == Vector2.right)
                    {
                        row += " borde |";
                        continue;
                    }

                    // Por la primera casilla: en los recintos, lejos de la puerta, que queda abajo al centro.
                    yield return WalkAt(new Rect(x, y, item.Width, item.Height), direction, 0.5f / (direction.x != 0f ? item.Height : item.Width));
                    // Al otro lado de la entrada se acaba el parque: se pisa sin cruzarla.
                    if (x == 0 && direction == Vector2.left) _crossed = _entered;
                    row += _crossed ? " se pisa |" : _entered ? " ENTRA |" : " choca |";
                    if (IsWalked(item) ? !_crossed : _entered || _crossed) wrong.Add($"{item.Id} desde {name}");
                }

                table.Add(row);
                for (var i = placed.Count - 1; i >= 0; i--) grid.Remove(placed[i].Id, false);
            }

            File.WriteAllLines(Path.Combine(Application.dataPath, "..", "Logs", "choques.md"), table);
            Assert.AreEqual(63, _scene.Session.Content.Items.Count(i => !i.IsGift), "Los 63 del catálogo, y además los regalos");
            CollectionAssert.IsEmpty(wrong);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator EveryYardThing_FromItsFourSides_StopsThePlayer()
        {
            var table = new List<string>();
            var wrong = new List<string>();
            foreach (var path in new[] { DayOne, Sample })
            {
                yield return Load(path);
                // Sin recinto, Copito espera en la caja de transporte.
                if (path == DayOne) _scene.Session.Animals[0].enclosureId = 0;

                // El parque vacío, para que solo choque lo del patio.
                Clear(_scene.Session.Grid);
                yield return null;
                yield return null;
                Time.timeScale = Fast;
                foreach (var (name, solid) in YardThings())
                {
                    var row = $"| {name} |";
                    foreach (var (side, direction) in Sides)
                    {
                        yield return WalkAt(solid, direction, 0.5f);
                        row += _entered || _crossed ? " ENTRA |" : " choca |";
                        if (_entered || _crossed) wrong.Add($"{name} desde {side}");
                    }

                    table.Add(row);
                }

                Time.timeScale = 1f;
            }

            File.WriteAllLines(Path.Combine(Application.dataPath, "..", "Logs", "choques_patio.md"), table.Distinct());
            foreach (var name in new[] { "Reja vieja", "Letrero del bosque", "Arbusto de bayas", "Carpa", "Cabaña", "Caja de transporte" })
                Assert.IsTrue(table.Any(r => r.Contains(name)), $"Falta probar: {name}");
            CollectionAssert.IsEmpty(wrong);
        }

        // Lo que se ve parado en el patio: el pie de su dibujo.
        private static IEnumerable<(string name, Rect solid)> YardThings()
        {
            var names = new[] { "Reja vieja", "Letrero del bosque", "Arbusto de bayas", "Carpa", "Cabaña", "Caja de transporte" };
            foreach (var renderer in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                var name = names.FirstOrDefault(n => n == renderer.name || (renderer.name == "Sprite" && n == renderer.transform.parent.name));
                if (name == null) continue;
                Vector2 foot = renderer.transform.position;
                yield return (name, new Rect(foot.x - renderer.bounds.extents.x + 0.15f, foot.y, 2f * renderer.bounds.extents.x - 0.3f, 0.5f));
            }
        }

        [UnityTest]
        public IEnumerator BorderTrees_CannotBeWalkedThrough()
        {
            yield return Load(DayOne);
            var grid = _scene.Session.Grid;
            var trees = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(r => r.name == "Árbol").Select(r => (Vector2)r.transform.position).ToList();
            Assert.Greater(trees.Count, 20);
            // Todo lo que se alcanza caminando, cada cuarto de casilla.
            for (var x = -3f; x < grid.OpenWidth + 3f; x += 0.25f)
                for (var y = -7f; y < grid.OpenHeight + 3f; y += 0.25f)
                {
                    var at = grid.ClampToOpenLand(new Vector2(x, y));
                    foreach (var tree in trees) Assert.IsFalse(Mathf.Abs(at.x - tree.x) < 0.4f && Mathf.Abs(at.y - tree.y) < 0.3f, $"Pisa el árbol de {tree} en {at}");
                }

            Time.timeScale = Fast;
            foreach (var (_, direction) in Sides)
            {
                _player.position = new Vector3(8.5f, 6.5f);
                InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = direction });
                yield return new WaitForSeconds(8f);
                Assert.IsTrue(trees.All(t => Vector2.Distance(t, _player.position) > 0.4f), $"Contra el borde, hacia {direction}");
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator VisitorsAndAnimals_NeverStepOnWhatIsBuilt()
        {
            yield return Load(Sample);
            var session = _scene.Session;
            var animals = Object.FindAnyObjectByType<AnimalsView>();
            Time.timeScale = 6f;
            var (walked, wandered) = (0, 0);
            var items = new List<Vector2Int>();
            for (var time = 0f; time < 120f; time += Time.deltaTime)
            {
                yield return null;
                foreach (var visitor in session.Crowd.Visitors)
                {
                    var cell = Core.Cells.At(visitor.Position + new Vector2(0.5f, 0.3f));
                    Assert.IsTrue(session.Grid.IsWalkable(cell.x, cell.y), $"Un visitante pisa {cell}");
                    walked++;
                }

                foreach (var animal in session.Animals)
                {
                    var view = animals.ViewOf(animal);
                    if (view == null) continue;
                    Vector2 at = view.transform.position;
                    Assert.AreEqual(animal.enclosureId, session.Grid.EnclosureAt(at), $"{animal.name} salió de su recinto");
                    items.Clear();
                    foreach (var placed in session.Care.ItemsIn(animal.enclosureId))
                        for (var x = 0; x < placed.Item.Width; x++)
                            for (var y = 0; y < placed.Item.Height; y++) items.Add(new Vector2Int(placed.X + x, placed.Y + y));
                    // Se dibuja ajustado al píxel: puede quedar a medio píxel de la casilla de al lado.
                    var inner = items.Any(i => at.x > i.x + 0.07f && at.x < i.x + 0.93f && at.y > i.y + 0.07f && at.y < i.y + 0.93f);
                    Assert.IsFalse(inner, $"{animal.name} pisa algo en {at}");
                    if (view.StateName == "Hopping") wandered++;
                }
            }

            Assert.Greater(walked, 100);
            Assert.Greater(wandered, 100, "Y siguen paseando");
        }

        [UnityTest]
        public IEnumerator Rosa_WalksAroundWhatIsBuilt()
        {
            var savePath = Path.Combine(Application.temporaryCachePath, $"rosa-{System.Guid.NewGuid():N}.json");
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Boot.unity");
            yield return GameFlowTests.WaitForScene(GameRoot.MenuScene);
            GameRoot.Instance.SavePath = savePath;
            GameRoot.Instance.NewGame();
            yield return GameFlowTests.SkipPrologue();
            yield return GameFlowTests.RescueCopito();
            _scene = Object.FindAnyObjectByType<SanctuaryController>();
            _scene.Gate.Muted = true;
            var rosa = GameObject.Find("Rosa").transform;
            // Entre ella y Copito, una fila de setos.
            var pen = _scene.Session.Grid.GetPlacement(_scene.Session.Animals[0].enclosureId);
            for (var x = 1; x < _scene.Session.Grid.OpenWidth - 1; x++) _scene.Session.Editor.Place(_scene.Session.Content.Item("Seto"), x, 0);
            var from = (Vector2)rosa.position;
            Time.timeScale = 4f;
            for (var time = 0f; time < 40f; time += Time.deltaTime)
            {
                yield return null;
                Assert.IsFalse(_scene.Walk.IsBlocked(rosa.position), $"Rosa atraviesa algo en {rosa.position}");
            }

            Assert.Greater(Vector2.Distance(from, rosa.position), 1f, "Caminó");
            Assert.Less(Vector2.Distance(rosa.position, new Vector2(pen.X + pen.Item.Width, pen.Y)), 3f, "Y llegó junto a Copito");
            Object.DestroyImmediate(GameRoot.Instance.gameObject);
            if (File.Exists(savePath)) File.Delete(savePath);
        }
    }
}
