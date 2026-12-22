using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;

namespace RescueRanch.EditorTools
{
    /// Escribe y lee OGG Vorbis con la libsndfile que trae LMMS, para que la música pese poco en git sin instalar nada más. Es
    /// solo para el Editor de Windows.
    public static class Ogg
    {
        private const int ReadMode = 0x10;
        private const int WriteMode = 0x20;
        private const int OggVorbis = 0x200000 | 0x0060;
        private const int SetVbrQuality = 0x1300;
        // Busca las demás bibliotecas (ogg, vorbis y FLAC) en la carpeta de LMMS.
        private const uint SearchNextToTheLibrary = 0x8;
        private const int Block = 65536;

        [StructLayout(LayoutKind.Sequential)]
        private struct Info
        {
            public long frames;
            public int samplerate, channels, format, sections, seekable;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr OpenFile([MarshalAs(UnmanagedType.LPWStr)] string path, int mode, ref Info info);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int Command(IntPtr file, int command, ref double data, int size);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate long MoveFrames(IntPtr file, [In, Out] float[] samples, long frames);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int CloseFile(IntPtr file);

        /// Escribe los canales en path. quality va de 0 a 1; folder es la carpeta de LMMS.
        public static void Write(string path, float[][] channels, int rate, double quality, string folder)
        {
            var library = Open(folder);
            try
            {
                var info = new Info { samplerate = rate, channels = channels.Length, format = OggVorbis };
                var file = Function<OpenFile>(library, "sf_wchar_open")(Path.GetFullPath(path), WriteMode, ref info);
                if (file == IntPtr.Zero) throw new IOException($"libsndfile no pudo crear {path}");
                long written;
                try
                {
                    Function<Command>(library, "sf_command")(file, SetVbrQuality, ref quality, sizeof(double));
                    written = WriteBlocks(Function<MoveFrames>(library, "sf_writef_float"), file, channels);
                }
                finally
                {
                    Function<CloseFile>(library, "sf_close")(file);
                }

                if (written != channels[0].Length) throw new IOException($"{path}: se escribieron {written} de {channels[0].Length} muestras");
            }
            finally
            {
                FreeLibrary(library);
            }
        }

        // De a pedazos: el codificador guarda en la pila lo que recibe de una vez, y un loop entero la revienta.
        private static long WriteBlocks(MoveFrames write, IntPtr file, float[][] channels)
        {
            var written = 0L;
            var block = new float[Block * channels.Length];
            for (var start = 0; start < channels[0].Length; start += Block)
            {
                var count = Math.Min(Block, channels[0].Length - start);
                for (var i = 0; i < count; i++)
                    for (var c = 0; c < channels.Length; c++) block[i * channels.Length + c] = channels[c][start + i];
                written += write(file, block, count);
            }

            return written;
        }

        /// Lee un OGG, para revisar lo que de verdad quedó escrito.
        public static float[][] Read(string path, out int rate, string folder)
        {
            var library = Open(folder);
            try
            {
                var info = new Info();
                var file = Function<OpenFile>(library, "sf_wchar_open")(Path.GetFullPath(path), ReadMode, ref info);
                if (file == IntPtr.Zero) throw new IOException($"libsndfile no pudo abrir {path}");
                try
                {
                    rate = info.samplerate;
                    return ReadBlocks(Function<MoveFrames>(library, "sf_readf_float"), file, info, path);
                }
                finally
                {
                    Function<CloseFile>(library, "sf_close")(file);
                }
            }
            finally
            {
                FreeLibrary(library);
            }
        }

        private static float[][] ReadBlocks(MoveFrames read, IntPtr file, Info info, string path)
        {
            var channels = new float[info.channels][];
            for (var c = 0; c < channels.Length; c++) channels[c] = new float[info.frames];
            var block = new float[Block * info.channels];
            long at = 0;
            for (long count; at < info.frames && (count = read(file, block, Math.Min(Block, info.frames - at))) > 0; at += count)
                for (var i = 0; i < count; i++)
                    for (var c = 0; c < channels.Length; c++) channels[c][at + i] = block[i * channels.Length + c];
            return at == info.frames ? channels : throw new IOException($"{path}: se leyeron {at} de {info.frames} muestras");
        }

        private static IntPtr Open(string folder)
        {
            var library = LoadLibraryEx(Path.Combine(folder, "libsndfile-1.dll"), IntPtr.Zero, SearchNextToTheLibrary);
            return library != IntPtr.Zero ? library : throw new Win32Exception(Marshal.GetLastWin32Error(), $"No se pudo abrir libsndfile-1.dll de {folder}");
        }

        private static T Function<T>(IntPtr library, string name) where T : Delegate
        {
            var address = GetProcAddress(library, name);
            if (address == IntPtr.Zero) throw new EntryPointNotFoundException($"libsndfile no tiene {name}");
            return Marshal.GetDelegateForFunctionPointer<T>(address);
        }

        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadLibraryEx(string file, IntPtr reserved, uint flags);

        [DllImport("kernel32", CharSet = CharSet.Ansi, BestFitMapping = false, ThrowOnUnmappableChar = true)]
        private static extern IntPtr GetProcAddress(IntPtr library, string name);

        [DllImport("kernel32")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FreeLibrary(IntPtr library);
    }
}
