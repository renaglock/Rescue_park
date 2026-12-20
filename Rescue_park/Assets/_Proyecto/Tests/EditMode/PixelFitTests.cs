using System;
using NUnit.Framework;
using RescueRanch.Core;

namespace RescueRanch.Tests
{
    public class PixelFitTests
    {
        [TestCase(1280, 720, 4, 320, 180)]
        [TestCase(1920, 1080, 6, 320, 180)]
        [TestCase(844, 390, 2, 422, 194)]
        [TestCase(2400, 1080, 6, 400, 180)]
        [TestCase(1366, 768, 4, 340, 192)]
        [TestCase(1024, 768, 3, 340, 256)]
        [TestCase(300, 150, 1, 300, 150)]
        public void For_Screen_UsesTheBiggestWholeZoomAndFillsTheRest(int w, int h, int zoom, int width, int height)
        {
            Assert.AreEqual((zoom, width, height), PixelFit.For(w, h));
        }

        [Test]
        public void For_AnyScreen_ShowsAtLeastTheReferenceAndLeavesLessThanTwoGamePixelsEmpty()
        {
            // Lo que no se llena es menor que dos píxeles del juego (la resolución sale par): nunca una franja negra.
            for (var w = 320; w < 3000; w += 37)
                for (var h = 180; h < 1600; h += 41)
                {
                    var (zoom, width, height) = PixelFit.For(w, h);
                    Assert.Less(w - width * zoom, 2 * zoom);
                    Assert.Less(h - height * zoom, 2 * zoom);
                    Assert.AreEqual(0, width % 2, $"{w}x{h}");
                    Assert.AreEqual(0, height % 2, $"{w}x{h}");
                    Assert.GreaterOrEqual(width, PixelFit.MinWidth - 1, $"{w}x{h}");
                    Assert.GreaterOrEqual(height, PixelFit.MinHeight - 1, $"{w}x{h}");
                }
        }

        [Test]
        public void For_EmptyScreen_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PixelFit.For(0, 720));
        }
    }
}
