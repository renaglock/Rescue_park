using System;
using System.IO;
using System.Text;

namespace RescueRanch.EditorTools
{
    /// Escribe muestras de -1 a 1 como WAV PCM de 16 bits mono.
    public static class Wav
    {
        public static byte[] Encode(float[] samples, int rate)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            var dataBytes = samples.Length * 2;
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataBytes);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(rate);
            writer.Write(rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataBytes);
            foreach (var sample in samples) writer.Write((short)Math.Round(Math.Max(-1f, Math.Min(1f, sample)) * short.MaxValue));
            writer.Flush();
            return stream.ToArray();
        }
    }
}
