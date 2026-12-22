using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RescueRanch.Core;

namespace RescueRanch.EditorTools
{
    /// Arma los archivos de una pista a partir de sus tomas, vengan del sintetizador o de LMMS.
    public static class MusicFiles
    {
        /// El archivo de una pista que suena entera.
        public const string MixName = "mezcla";
        /// LMMS deja OGG y el sintetizador, WAV.
        public static readonly IReadOnlyList<string> Extensions = new[] { ".ogg", ".wav" };

        /// Los sufijos de la melodía de cada estación, en el orden de Core.Season.
        public static readonly IReadOnlyList<string> SeasonNames = new[] { "primavera", "verano", "otono", "invierno" };

        // Las campanitas tocan la melodía una octava arriba: a la altura de los acordes no se oyen.
        private const int WinterRise = 12;

        /// Las tomas que hay que tocar: una por capa, y cuatro de la melodía si cambia con la estación.
        public static List<MusicTake> Takes(Score score) =>
            score.Layers.SelectMany(layer => layer.Seasonal
                ? MusicInstruments.MelodyBySeason.Select((instrument, season) => new MusicTake($"{layer.Name}_{SeasonNames[season]}", season == (int)Season.Winter ? layer.Raised(WinterRise) : layer, instrument))
                : new[] { new MusicTake(layer.Name, layer, layer.Instrument) }).ToList();

        /// Los nombres de los archivos que el juego necesita de esa pista.
        public static IEnumerable<string> Names(Score score) => score.Stems ? Takes(score).Select(t => t.Name) : new[] { MixName };

        /// Cuántas muestras duran sus archivos: un loop, justo sus compases; lo demás lleva su cola al final.
        public static int LengthOf(Score score, int rate) => score.Samples(rate) + (score.Loops ? 0 : (int)(rate * MusicMix.JingleTailSeconds));

        /// La primera de esas carpetas que tiene todos los archivos de la pista; null si ninguna. A medias no sirve: faltarían capas.
        public static string FindFolder(Score score, params string[] folders) =>
            folders.FirstOrDefault(folder => Names(score).All(name => Extensions.Any(e => File.Exists($"{folder}/{name}{e}"))));

        /// Los archivos listos para el juego. play devuelve una toma como salió, con su cola después del final. Con balance en false
        /// respeta la mezcla que traen las tomas y solo lleva la pista completa a la meta.
        public static MusicBuild Build(Score score, int rate, double targetLufs, Func<MusicTake, float[][]> play, bool balance = true)
        {
            var takes = Takes(score);
            var raw = new float[takes.Count][][];
            Parallel.For(0, takes.Count, i => raw[i] = play(takes[i]));
            var clipped = takes.Where((t, i) => MusicMix.IsClipped(raw[i])).Select(t => t.Name).ToList();
            var fitted = takes.Select((t, i) => new MusicFile(t.Name, t, MusicMix.Fit(MusicInstruments.Get(t.Instrument).Mono ? MusicMix.ToMono(raw[i]) : raw[i], score.Samples(rate), score.Loops, rate))).ToList();
            var gains = fitted.ToDictionary(f => f.Name, f => balance ? MusicMix.SetLoudness(f.Audio, MusicMix.LayerLufs(targetLufs, f.Take.Layer.Volume), rate) : 1);
            var mix = MusicMix.Sum(fitted.Where(f => f.Take.IsMain).Select(f => f.Audio).ToList());
            var whole = MusicMix.GainTo(targetLufs, mix, rate);
            foreach (var file in fitted)
            {
                MusicMix.Scale(file.Audio, whole);
                gains[file.Name] *= whole;
            }

            if (score.Stems) return new MusicBuild(score, fitted, fitted, gains, clipped);
            MusicMix.Scale(mix, whole);
            return new MusicBuild(score, Mixed(score, mix), fitted, gains, clipped);
        }

        /// La pista que llega ya mezclada, de principio a fin: solo se ajustan su largo y su volumen.
        public static MusicBuild FromMix(Score score, int rate, double targetLufs, float[][] raw)
        {
            var mix = MusicMix.Fit(raw, score.Samples(rate), score.Loops, rate);
            MusicMix.SetLoudness(mix, targetLufs, rate);
            return new MusicBuild(score, Mixed(score, mix), Array.Empty<MusicFile>(), new Dictionary<string, double>(), MusicMix.IsClipped(raw) ? new[] { MixName } : Array.Empty<string>());
        }

        private static MusicFile[] Mixed(Score score, float[][] mix)
        {
            if (!score.Loops) MusicMix.TrimStart(mix);
            return new[] { new MusicFile(MixName, null, mix) };
        }
    }
}
