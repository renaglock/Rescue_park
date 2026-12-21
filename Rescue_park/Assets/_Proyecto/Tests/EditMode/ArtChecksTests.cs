using System;
using NUnit.Framework;
using RescueRanch.EditorTools;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Cada control del arte encuentra lo que busca, en cuadros chicos hechos a mano. ArtTests los corre sobre el arte del juego.
    public class ArtChecksTests
    {
        [Test]
        public void StrayPixels_FindsOnlyThePixelWithNoNeighbors()
        {
            var frame = Frame("xx...", "x....", "....x");
            CollectionAssert.AreEqual(new[] { new Vector2Int(4, 2) }, ArtChecks.StrayPixels(frame));
        }

        [Test]
        public void OutlineGaps_FindsTheBodyPixelThatTouchesTheOutside()
        {
            // El cuerpo (A) asoma por un hueco del contorno (x) en la fila de abajo.
            var frame = Frame(".xxx.", "xAAAx", "xAAAx", ".xAx.", ".....");
            CollectionAssert.AreEqual(new[] { new Vector2Int(2, 3) }, ArtChecks.OutlineGaps(frame, new[] { 'x' }));
        }

        [Test]
        public void FeetGap_CountsTheEmptyRowsUnderTheFigure()
        {
            Assert.AreEqual(2, ArtChecks.FeetGap(Frame(".x.", ".x.", "...", "...")));
            Assert.AreEqual(0, ArtChecks.FeetGap(Frame("...", ".x.")));
        }

        [Test]
        public void MirrorShift_IsTheDifferenceBetweenTheSideMargins()
        {
            Assert.AreEqual(0, ArtChecks.MirrorShift(Frame("...xx...")));
            Assert.AreEqual(2, ArtChecks.MirrorShift(Frame("..xx....")));
        }

        [Test]
        public void FacesOpposite_DetectsAFrameDrawnFacingTheOtherWay()
        {
            var right = Frame("..xx", ".xxx", "x.x.");
            var left = Frame("xx..", "xxx.", ".x.x");
            Assert.IsTrue(ArtChecks.FacesOpposite(right, left));
            Assert.IsFalse(ArtChecks.FacesOpposite(right, right));
        }

        [Test]
        public void LoneChanges_WholeBodyMoved_CountsNothing()
        {
            var a = Frame("xA..", "AA..", "....", "....");
            var b = Frame("....", ".xA.", ".AA.", "....");
            Assert.AreEqual(0, ArtChecks.LoneChanges(a, b));
        }

        [Test]
        public void LoneChanges_ScatteredPixels_AreCounted()
        {
            var a = Frame("AAAAA", "AAAAA", "AAAAA", "AAAAA", "AAAAA");
            var b = Frame("BAAAA", "AAAAA", "AAAAA", "AAAAA", "AAAAB");
            Assert.AreEqual(2, ArtChecks.LoneChanges(a, b));
        }

        [Test]
        public void LoneChanges_PixelsThatChangeTogether_AreNotLone()
        {
            var a = Frame("AAAA", "AAAA", "AAAA");
            var b = Frame("AAAA", "ABBA", "AAAA");
            Assert.AreEqual(0, ArtChecks.LoneChanges(a, b));
        }

        [Test]
        public void LoneChanges_FramesOfDifferentSize_Throw() =>
            Assert.Throws<ArgumentException>(() => ArtChecks.LoneChanges(Frame("A"), Frame("AA")));

        // Un cuadro desde sus filas, de arriba hacia abajo, como en las hojas de texto.
        private static char[,] Frame(params string[] rows)
        {
            var frame = new char[rows[0].Length, rows.Length];
            for (var y = 0; y < rows.Length; y++)
                for (var x = 0; x < rows[0].Length; x++)
                    frame[x, y] = rows[y][x];
            return frame;
        }
    }
}
