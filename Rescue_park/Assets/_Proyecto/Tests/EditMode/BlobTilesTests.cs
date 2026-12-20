using System.Collections.Generic;
using NUnit.Framework;
using RescueRanch.View;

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
