using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Exploration;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Dónde va cada árbol del bosque: cierra el paso donde no se camina, no tapa lo que se usa y no queda en hileras.
    public class ForestLayoutTests
    {
        private const int Margin = 14;
        private ZoneMap _map;
        private Dictionary<Vector2Int, TreeKind> _trees;

        [SetUp]
        public void SetUp()
        {
            _map = ZoneMap.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "_Proyecto", "Datos", "Mapas", "Bosque.txt")));
            _trees = ForestLayout.Plant(_map, Margin).ToDictionary(t => t.cell, t => t.kind);
        }

        [Test]
        public void Plant_OnlyWhereTheForestIsClosed()
        {
            foreach (var cell in _trees.Keys)
            {
                Assert.AreEqual(ZoneMap.Tree, _map[cell.x, cell.y], cell.ToString());
                Assert.IsFalse(_map.IsPath(cell.x, cell.y), $"{cell} es el sendero de la entrada");
            }
        }

        [Test]
        public void Plant_EveryEdgeShowsWhyYouCannotPass()
        {
            var edges = 0;
            for (var x = 0; x < _map.Width; x++)
                for (var y = 0; y < _map.Height; y++)
                {
                    if (_map[x, y] != ZoneMap.Tree || _map.IsPath(x, y) || !ForestLayout.IsEdge(_map, x, y)) continue;
                    edges++;
                    var near = new[] { Vector2Int.zero, Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
                    Assert.IsTrue(near.Any(d => _trees.ContainsKey(new Vector2Int(x, y) + d)), $"La orilla ({x}, {y}) se ve abierta");
                }

            Assert.Greater(edges, 50);
        }

        [Test]
        public void Plant_NothingTallInFrontOfWhatIsUsed()
        {
            foreach (var kind in new[] { ZoneMap.Berry, ZoneMap.Herb, ZoneMap.Branch, ZoneMap.Stone, ZoneMap.Daily, '1', '2', '3' })
                foreach (var cell in _map.Cells(kind))
                    for (var dx = -1; dx <= 1; dx++)
                        for (var dy = 1; dy <= 2; dy++)
                            if (_trees.TryGetValue(new Vector2Int(cell.x + dx, cell.y - dy), out var tree))
                                Assert.AreEqual(TreeKind.Thicket, tree, $"Un árbol tapa {kind} en {cell}");
        }

        [Test]
        public void Plant_MixesTheKindsWithoutRows()
        {
            foreach (TreeKind kind in System.Enum.GetValues(typeof(TreeKind))) Assert.Greater(_trees.Values.Count(k => k == kind), 5, kind.ToString());
            // Ninguna fila repite el mismo paso entre árboles de lado a lado.
            foreach (var row in _trees.Keys.GroupBy(c => c.y))
            {
                var columns = row.Select(c => c.x).OrderBy(x => x).ToList();
                if (columns.Count < 8) continue;
                Assert.Greater(columns.Zip(columns.Skip(1), (a, b) => b - a).Distinct().Count(), 1, $"La fila {row.Key} es una hilera pareja");
            }
        }

        [Test]
        public void Plant_IsAlwaysTheSame() => CollectionAssert.AreEqual(ForestLayout.Plant(_map, Margin), ForestLayout.Plant(_map, Margin));
    }
}
