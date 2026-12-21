using System;
using System.IO;
using System.Text;

namespace RescueRanch.EditorTools
{
    /// Escribe y lee WAV, con muestras de -1 a 1 y un arreglo por canal.
    public static class Wav
    {
        private const int Pcm = 1;
        private const int Float = 3;
        private const int Extensible = 0xFFFE;

        /// Un sonido mono como WAV de 16 bits.
        public static byte[] Encode(float[] samples, int rate) => Encode(new[] { samples }, rate);

        /// Los canales, todos del mismo largo, como WAV de 16 bits.
        public static byte[] Encode(float[][] channels, int rate)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            var frame = channels.Length * 2;
            var dataBytes = channels[0].Length * frame;
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataBytes);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)Pcm);
            writer.Write((short)channels.Length);
            writer.Write(rate);
            writer.Write(rate * frame);
            writer.Write((short)frame);
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataBytes);
            for (var i = 0; i < channels[0].Length; i++)
                foreach (var samples in channels) writer.Write((short)Math.Round(Math.Max(-1f, Math.Min(1f, samples[i])) * short.MaxValue));
            writer.Flush();
            return stream.ToArray();
        }

        /// Lee un WAV de 16 o 24 bits, o de 32 en coma flotante (los que exporta LMMS).
        public static float[][] Decode(byte[] wav, out int rate)
        {
            if (wav.Length < 12 || Encoding.ASCII.GetString(wav, 0, 4) != "RIFF") throw new InvalidDataException("No es un WAV");
            int format = 0, count = 0, bits = 0;
            rate = 0;
            for (var at = 12; at + 8 <= wav.Length;)
            {
                var id = Encoding.ASCII.GetString(wav, at, 4);
                // Un programa que se cierra antes de tiempo deja un largo de más: se lee lo que haya.
                var size = Math.Min((long)BitConverter.ToUInt32(wav, at + 4), wav.Length - at - 8);
                at += 8;
                if (id == "fmt ")
                {
                    format = BitConverter.ToUInt16(wav, at);
                    count = BitConverter.ToUInt16(wav, at + 2);
                    rate = BitConverter.ToInt32(wav, at + 4);
                    bits = BitConverter.ToUInt16(wav, at + 14);
                    if (format == Extensible) format = BitConverter.ToUInt16(wav, at + 24);
                }
                else if (id == "data") return Samples(wav, at, (int)size, format, count, bits);
                at += (int)(size + size % 2);
            }

            throw new InvalidDataException("El WAV no trae sonido");
        }

        private static float[][] Samples(byte[] wav, int start, int size, int format, int count, int bits)
        {
            if (!(format == Pcm && (bits == 16 || bits == 24)) && !(format == Float && bits == 32)) throw new InvalidDataException($"WAV de {bits} bits, formato {format}: no lo sé leer");
            var bytes = bits / 8;
            var channels = new float[count][];
            for (var c = 0; c < count; c++)
            {
                channels[c] = new float[size / (bytes * count)];
                for (var i = 0; i < channels[c].Length; i++)
                {
                    var at = start + (i * count + c) * bytes;
                    channels[c][i] = bits == 16 ? BitConverter.ToInt16(wav, at) / 32768f
                        : bits == 32 ? BitConverter.ToSingle(wav, at)
                        : ((wav[at] << 8) | (wav[at + 1] << 16) | (wav[at + 2] << 24)) / 2147483648f;
                }
            }

            return channels;
        }
    }
}
