using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace RescueRanch.EditorTools
{
    /// Escribe una partitura como MIDI (formato 1): una pista con el tempo y otra con nombre por cada capa, para abrirla en LMMS
    /// o en cualquier editor de música.
    public static class MidiFile
    {
        private const int TicksPerQuarter = 480;
        private const int TicksPerStep = TicksPerQuarter / 4;
        private const int DrumChannel = 9;

        /// Los bytes del .mid de la partitura.
        public static byte[] Write(Score score)
        {
            using var stream = new MemoryStream();
            Chunk(stream, "MThd", new byte[] { 0, 1, 0, (byte)(score.Layers.Count + 1), TicksPerQuarter >> 8, TicksPerQuarter & 0xFF });
            Chunk(stream, "MTrk", Conductor(score));
            for (var i = 0; i < score.Layers.Count; i++) Chunk(stream, "MTrk", Layer(score, score.Layers[i], i >= DrumChannel ? i + 1 : i));
            return stream.ToArray();
        }

        private static byte[] Conductor(Score score)
        {
            var microseconds = (int)Math.Round(60000000.0 / score.Tempo);
            var events = new List<(int tick, byte[] data)>
            {
                (0, Text(3, score.Title)),
                (0, new byte[] { 0xFF, 0x51, 3, (byte)(microseconds >> 16), (byte)(microseconds >> 8), (byte)microseconds }),
                (0, new byte[] { 0xFF, 0x58, 4, (byte)score.BeatsPerBar, (byte)Math.Log(score.BeatUnit, 2), 24, 8 })
            };
            return Track(events, score);
        }

        private static byte[] Layer(Score score, ScoreLayer layer, int channel)
        {
            var program = MusicInstruments.Get(layer.Instrument).Program;
            if (layer.IsPercussion) channel = DrumChannel;
            var events = new List<(int tick, byte[] data)> { (0, Text(3, layer.Name)) };
            if (!layer.IsPercussion) events.Add((0, new[] { (byte)(0xC0 | channel), (byte)program }));
            // Primero se apagan las notas y después se prenden: así dos iguales seguidas no se comen.
            var notes = layer.Notes.Select(n => (Tick(n.End), new[] { (byte)(0x80 | channel), (byte)n.Pitch, (byte)0 }, 0))
                .Concat(layer.Notes.Select(n => (Tick(n.Start), new[] { (byte)(0x90 | channel), (byte)n.Pitch, (byte)Math.Round(n.Velocity * 127f) }, 1)))
                .OrderBy(e => e.Item1).ThenBy(e => e.Item3);
            events.AddRange(notes.Select(e => (e.Item1, e.Item2)));
            return Track(events, score);
        }

        private static int Tick(float step) => (int)Math.Round(step * TicksPerStep);

        // Todas las pistas terminan en el mismo compás, aunque su última nota acabe antes.
        private static byte[] Track(List<(int tick, byte[] data)> events, Score score)
        {
            using var stream = new MemoryStream();
            var last = 0;
            foreach (var (tick, data) in events.Append((score.Steps * TicksPerStep, new byte[] { 0xFF, 0x2F, 0 })))
            {
                WriteVariable(stream, tick - last);
                stream.Write(data, 0, data.Length);
                last = tick;
            }

            return stream.ToArray();
        }

        private static byte[] Text(byte type, string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            return new byte[] { 0xFF, type, (byte)bytes.Length }.Concat(bytes).ToArray();
        }

        // Los tiempos van en grupos de 7 bits, del más alto al más bajo, con el bit 8 prendido en todos menos el último.
        private static void WriteVariable(Stream stream, int value)
        {
            for (var shift = 21; shift > 0; shift -= 7)
                if (value >> shift != 0) stream.WriteByte((byte)(((value >> shift) & 0x7F) | 0x80));
            stream.WriteByte((byte)(value & 0x7F));
        }

        private static void Chunk(Stream stream, string id, byte[] data)
        {
            stream.Write(Encoding.ASCII.GetBytes(id), 0, 4);
            stream.Write(new[] { (byte)(data.Length >> 24), (byte)(data.Length >> 16), (byte)(data.Length >> 8), (byte)data.Length }, 0, 4);
            stream.Write(data, 0, data.Length);
        }
    }
}
