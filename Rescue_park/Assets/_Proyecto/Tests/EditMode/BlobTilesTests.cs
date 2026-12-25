using System.Collections.Generic;
using NUnit.Framework;
using RescueRanch.View;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class BlobTilesTests
    {
        [Test]
        public void EveryNeighbourhood_HasAPiece()
        {
            // Las 256 combinaciones de vecinas dan una de las 47 piezas, sin repetir ninguna máscara inválida.
            var used = new HashSet<int>();
            for (var bits = 0; bits < 256; bits++)
            {
                var b = bits;
                bool Same(int x, int y) => (x, y) switch
                {
                    (0, 1) => (b & 1) != 0, (1, 1) => (b & 2) != 0, (1, 0) => (b & 4) != 0, (1, -1) => (b & 8) != 0,
                    (0, -1) => (b & 16) != 0, (-1, -1) => (b & 32) != 0, (-1, 0) => (b & 64) != 0, (-1, 1) => (b & 128) != 0,
                    _ => true
                };
                used.Add(BlobTiles.Index(BlobTiles.Mask(Same, 0, 0)));
            }

            Assert.AreEqual(BlobTiles.Count, used.Count);
        }

        [Test]
        public void Mirror_KeepsTheSameNeighbours()
        {
            for (var bits = 0; bits < 256; bits++)
            {
                var b = bits;
                bool Same(int x, int y) => (b & (1 << ((x + 1) * 3 + y + 1 > 4 ? (x + 1) * 3 + y : (x + 1) * 3 + y + 1))) != 0;
                var mask = BlobTiles.Mask(Same, 0, 0);
                var scale = BlobTiles.Mirror(mask);
                Assert.AreEqual(mask, BlobTiles.Mask((x, y) => Same(x * (int)scale.x, y * (int)scale.y), 0, 0), $"La pieza {mask} en espejo {scale}");
            }

            Assert.AreEqual(new Vector3(-1f, 1f, 1f), BlobTiles.Mirror(BlobTiles.East | BlobTiles.West), "Un tramo de lado a lado");
            Assert.AreEqual(new Vector3(1f, -1f, 1f), BlobTiles.Mirror(BlobTiles.North | BlobTiles.South), "Un tramo de arriba a abajo");
            Assert.AreEqual(Vector3.one, BlobTiles.Mirror(BlobTiles.North | BlobTiles.East | BlobTiles.NorthEast), "Una esquina no se puede");
        }

        [Test]
        public void Alone_IsTheFirstPieceAndSurrounded_IsTheLast()
        {
            Assert.AreEqual(0, BlobTiles.Index(BlobTiles.Mask((x, y) => false, 0, 0)));
            Assert.AreEqual(BlobTiles.Count - 1, BlobTiles.Index(BlobTiles.Mask((x, y) => true, 0, 0)));
        }

        [Test]
        public void ADiagonalWithoutItsSides_DoesNotCount()
        {
            // Solo la vecina del noreste: no cuenta, la casilla queda sola.
            Assert.AreEqual(0, BlobTiles.Mask((x, y) => x == 1 && y == 1, 0, 0));
            // Norte y este con la diagonal: cuenta.
            Assert.AreEqual(BlobTiles.North | BlobTiles.East | BlobTiles.NorthEast, BlobTiles.Mask((x, y) => (x, y) is (0, 1) or (1, 0) or (1, 1), 0, 0));
        }
    }
}
