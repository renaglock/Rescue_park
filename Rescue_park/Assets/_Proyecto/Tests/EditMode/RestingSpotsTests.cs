using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.View;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Un recinto lleno no amontona a los animales (tanda del 24 de diciembre, tarea 4).
    public class RestingSpotsTests
    {
        // Con esto se ve bien a los dos: a lo más se tocan los bordes.
        private const float Enough = 0.75f;
        private const int Turns = 600;

        // Recinto, cuántos caben y el animal más grande que vive ahí (catalogo.csv), con los objetos que lleva: cada letra es una casilla
        // de la fila, de arriba a abajo, y # está ocupada (EnclosureKit y los estanques).
        [TestCase("###|...|#.#", 3, 1f, 0.9f)]
        [TestCase("#.##.|.....|.....|#....", 5, 1f, 0.95f)]
        [TestCase("##.#.#|...##.|...##.|......", 5, 1.4f, 1f)]
        [TestCase("##.##..#|........|.....##.|.....##.|........|........", 6, 1.5f, 1.8f)]
        public void AFullEnclosure_KeepsThemApart_OffTheItems_AndMoving(string plan, int animals, float animalWidth, float animalHeight)
        {
            var random = new System.Random(24);
            var rows = plan.Split('|');
            var home = new Rect(10f, 20f, rows[0].Length, rows.Length);
            var size = new Vector2(animalWidth, animalHeight);
            var items = (from y in Enumerable.Range(0, rows.Length) from x in Enumerable.Range(0, rows[0].Length) where rows[y][x] == '#'
                select new Vector2Int(10 + x, 20 + rows.Length - 1 - y)).ToList();
            var spots = new List<(Vector2 spot, Vector2 size)>();
            for (var i = 0; i < animals; i++) spots.Add((RestingSpots.Pick(home, size, spots, items, Next), size));

            var walks = new int[animals];
            for (var turn = 0; turn < Turns; turn++)
            {
                var mover = turn % animals;
                var others = spots.Where((_, i) => i != mover).ToList();
                var spot = RestingSpots.Pick(home, size, others, items, Next, spots[mover].spot);
                Assert.IsTrue(home.Contains(spot));
                Assert.IsFalse(RestingSpots.OnItem(spot, items), $"Turno {turn}: encima de un objeto");
                foreach (var other in others) Assert.GreaterOrEqual(RestingSpots.Separation(spot, size, other.spot, other.size), Enough, $"Turno {turn}: se amontonan");
                if (Vector2.Distance(spot, spots[mover].spot) > 0.5f) walks[mover]++;
                spots[mover] = (spot, size);
            }

            // Nadie se queda pegado a su lugar: en el recinto más chico, donde no hay por dónde rodear los muebles, uno de cada seis turnos es un paseo.
            foreach (var count in walks) Assert.GreaterOrEqual(count, Turns / animals / 6, $"Paseos: {string.Join(" ", walks)}");

            float Next() => (float)random.NextDouble();
        }

        [Test]
        public void Separation_DependsOnTheOneInFront()
        {
            var (small, tall) = (new Vector2(1f, 1f), new Vector2(1f, 2f));
            Assert.AreEqual(1f, RestingSpots.Separation(Vector2.zero, small, Vector2.right, small), 1e-5f, "Lado a lado");
            var tallInFront = RestingSpots.Separation(Vector2.zero, tall, Vector2.up, small);
            var smallInFront = RestingSpots.Separation(Vector2.zero, small, Vector2.up, tall);
            Assert.Less(tallInFront, smallInFront, "El alto de adelante tapa más");
        }

        [Test]
        public void WithoutAFreeSpot_ItGivesTheBestOne()
        {
            var home = new Rect(0f, 0f, 1f, 1f);
            var spot = RestingSpots.Pick(home, new Vector2(2f, 2f), new List<(Vector2, Vector2)> { (home.center, Vector2.one) }, new List<Vector2Int> { Vector2Int.zero }, () => 0.5f);
            Assert.AreEqual(home.center.y, spot.y, 0.5f);
        }
    }
}
