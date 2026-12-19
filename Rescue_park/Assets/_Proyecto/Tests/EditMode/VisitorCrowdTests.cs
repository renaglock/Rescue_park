using System.Linq;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Los visitantes caminando: llegan de día, solo pisan caminos, miran y se van.
    public class VisitorCrowdTests
    {
        private ParkGrid _grid;
        private EconomySettings _settings;
        private VisitorCrowd _crowd;
        private int _enclosure;

        [SetUp]
        public void SetUp()
        {
            // Camino de (0,0) a (5,0) y un recinto que lo toca por abajo.
            _grid = new ParkGrid(12, 8);
            for (var x = 0; x <= 5; x++) _grid.Place(ParkGridTests.Path, x, 0, 0);
            _enclosure = _grid.Place(ParkGridTests.SmallEnclosure, 3, 1, 0).Id;
            _settings = new EconomySettings();
            _crowd = new VisitorCrowd(_grid, _settings);
        }

        // Avanza el día a cuartos de hora, de "from" a "to", revisando que nadie pise fuera del camino.
        private void Run(float from, float to)
        {
            for (var hour = from; hour < to; hour += 0.25f)
            {
                _crowd.Advance(hour + 0.25f, 0.25f);
                foreach (var visitor in _crowd.Visitors)
                {
                    var cell = Vector2Int.RoundToInt(visitor.Position);
                    Assert.IsTrue(ParkPaths.IsVisitorWalkable(_grid, cell.x, cell.y), $"A las {hour}: fuera del camino en {cell}");
                }
            }
        }

        [Test]
        public void StartDay_ArrivalsDuringOpeningHours()
        {
            _crowd.StartDay(20, new System.Random(1));
            Run(0f, _settings.openHour - 0.25f);
            Assert.AreEqual(0, _crowd.EnteredToday, "Nadie entra antes de abrir");
            Run(_settings.openHour - 0.25f, _settings.closeHour - _settings.visitHours);
            Assert.AreEqual(20, _crowd.EnteredToday);
            Assert.AreEqual(20, _crowd.ExpectedToday);
        }

        [Test]
        public void Visitors_GoToTheEnclosure_LookAndLeaveBeforeClosing()
        {
            _crowd.StartDay(5, new System.Random(2));
            var looked = false;
            for (var hour = 0f; hour < _settings.closeHour + 1f; hour += 0.1f)
            {
                _crowd.Advance(hour, 0.1f);
                looked |= _crowd.Visitors.Any(v => v.IsLooking && v.TargetId == _enclosure);
            }

            Assert.IsTrue(looked, "Alguien se detuvo frente al recinto");
            Assert.AreEqual(5, _crowd.EnteredToday);
            Assert.IsEmpty(_crowd.Visitors, "Se fueron todos al cerrar");
        }

        [Test]
        public void Visitors_StayAboutTheVisitHours()
        {
            _crowd.StartDay(1, new System.Random(3));
            float? entered = null, left = null;
            for (var hour = 0f; hour < 24f && left == null; hour += 0.05f)
            {
                _crowd.Advance(hour, 0.05f);
                if (entered == null && _crowd.EnteredToday == 1) entered = hour;
                if (entered != null && _crowd.Visitors.Count == 0) left = hour;
            }

            Assert.IsNotNull(left);
            Assert.AreEqual(_settings.visitHours, left.Value - entered.Value, 0.5f, "La visita dura unas visitHours (más el camino de salida)");
        }

        [Test]
        public void ParkWithoutPaths_VisitorsLeaveRightAway()
        {
            var grid = new ParkGrid(10, 10);
            var crowd = new VisitorCrowd(grid, _settings);
            crowd.StartDay(3, new System.Random(4));
            crowd.Advance(_settings.closeHour, 0.1f);
            Assert.AreEqual(3, crowd.EnteredToday);
            Assert.IsEmpty(crowd.Visitors);
        }

        [Test]
        public void ParkChanged_PathRemovedUnderAVisitor_StillWalksOnPaths()
        {
            // Una rama sin destino: quitarla no corta nada, y quien estaba ahí vuelve a los caminos.
            for (var y = 1; y <= 4; y++) _grid.Place(ParkGridTests.Path, 0, y, 0);
            _crowd.StartDay(30, new System.Random(5));
            Run(0f, 12f);
            Assert.IsNotEmpty(_crowd.Visitors);
            _grid.Remove(_grid.GetPlacementAt(0, 4).Id);
            _crowd.ParkChanged();
            Run(12f, _settings.closeHour + 1f);
            Assert.IsEmpty(_crowd.Visitors);
        }

        [Test]
        public void Validation_RejectsNegatives()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _crowd.StartDay(-1, new System.Random(1)));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _crowd.Advance(10f, -1f));
            Assert.Throws<System.ArgumentNullException>(() => _crowd.StartDay(1, null));
        }

        [Test]
        public void FiftyVisitorsAtOnce_ADayOfFramesIsFast()
        {
            // RNF-02: 300 al día son unos 50 a la vez. Un día entero a 30 cuadros por segundo (15 min reales) en la grilla de la Reserva.
            var grid = new ParkGrid(50, 34);
            for (var y = 0; y < 34; y += 3)
                for (var x = 0; x < 50; x++) grid.Place(ParkGridTests.Path, x, y, 0);
            for (var y = 0; y < 34; y++)
                if (grid.GetCell(0, y).Content != CellContent.Path) grid.Place(ParkGridTests.Path, 0, y, 0);
            // Bancas junto a cada calle: destinos repartidos por todo el parque.
            for (var x = 2; x + 2 <= 50; x += 4)
                for (var y = 1; y < 34; y += 3)
                    if (grid.Validate(ParkGridTests.Bench, x, y, int.MaxValue) == EditError.None) grid.Place(ParkGridTests.Bench, x, y, 0);
            var crowd = new VisitorCrowd(grid, _settings);
            crowd.StartDay(300, new System.Random(6));
            const int frames = 15 * 60 * 30;
            var hoursPerFrame = 24f / frames;
            int most = 0, middleFrames = 0;
            long middleSum = 0;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (var frame = 0; frame < frames; frame++)
            {
                crowd.Advance(frame * hoursPerFrame, hoursPerFrame);
                most = Mathf.Max(most, crowd.Visitors.Count);
                var hour = frame * hoursPerFrame;
                if (hour < _settings.openHour + _settings.visitHours || hour > _settings.closeHour - _settings.visitHours) continue;
                middleSum += crowd.Visitors.Count;
                middleFrames++;
            }

            watch.Stop();
            Assert.AreEqual(300, crowd.EnteredToday);
            Assert.That(middleSum / (float)middleFrames, Is.InRange(40f, 60f), "Unos 50 a la vez en promedio (economia.csv)");
            Assert.Less(most, 100, "Los picos del azar no se disparan");
            // 27.000 cuadros: menos de 0,1 ms por cuadro en promedio deja todo el cuadro para dibujar.
            Assert.Less(watch.ElapsedMilliseconds, 2700, $"Un día tardó {watch.ElapsedMilliseconds} ms");
        }

        [Test]
        public void StartDay_VisitorsStillInside_LeaveBeforeTheNewDay()
        {
            _crowd.StartDay(10, new System.Random(7));
            Run(0f, 12f);
            Assert.IsNotEmpty(_crowd.Visitors);
            _crowd.StartDay(0, new System.Random(8));
            Assert.IsTrue(_crowd.Visitors.All(v => v.IsLeaving));
            Run(0f, 1f);
            Assert.IsEmpty(_crowd.Visitors);
        }

        [Test]
        public void Advance_OpeningLate_SkipsVisitsAlreadyOver()
        {
            _crowd.StartDay(30, new System.Random(9));
            _crowd.Advance(_settings.closeHour, 0.01f);
            Assert.AreEqual(30, _crowd.EnteredToday);
            Assert.IsTrue(_crowd.Visitors.Count < 30, "Solo aparecen los que seguirían de visita");
        }

        [Test]
        public void LongWindingPath_VisitorsStillLeaveBeforeClosing()
        {
            // Un camino en zigzag de unas 125 casillas hasta un puesto al final (0, 11): ida y vuelta toman más de 4 horas.
            var grid = new ParkGrid(20, 12);
            for (var y = 0; y < 12; y += 2)
            {
                for (var x = 0; x < 20; x++) grid.Place(ParkGridTests.Path, y % 4 == 0 ? x : 19 - x, y, 0);
                if (y + 2 < 12) grid.Place(ParkGridTests.Path, y % 4 == 0 ? 19 : 0, y + 1, 0);
            }

            grid.Place(new ItemDefinition(ParkServices.FoodStallItem, 200, 3f, 1, 1, ItemKind.Object), 0, 11, 0);
            var settings = new EconomySettings { visitHours = 4f };
            var crowd = new VisitorCrowd(grid, settings);
            crowd.StartDay(20, new System.Random(10));
            for (var hour = 0f; hour < settings.closeHour; hour += 0.05f) crowd.Advance(hour, 0.05f);
            Assert.IsEmpty(crowd.Visitors, "Nadie se queda después del cierre por una ruta larga");
        }

        [Test]
        public void ParkChanged_TargetRemoved_PicksAnother()
        {
            var bench = _grid.Place(ParkGridTests.Bench, 1, 1, 0).Id;
            _crowd.StartDay(30, new System.Random(11));
            Run(0f, 10f);
            _grid.Remove(bench);
            _crowd.ParkChanged();
            Assert.IsFalse(_crowd.Visitors.Any(v => !v.IsLeaving && !v.IsLooking && v.TargetId == bench), "Nadie sigue caminando hacia la banca quitada");
            Run(10f, _settings.closeHour + 1f);
            Assert.IsEmpty(_crowd.Visitors);
        }
    }
}
