using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace RescueRanch.EditorTools
{
    /// Escribe una partitura como proyecto de LMMS 1.2 (.mmp, que es XML): una pista por capa, cada una en su canal del
    /// mezclador. Los instrumentos acústicos salen del SoundFont GeneralUser GS y las ondas, de TripleOscillator.
    public static class LmmsProject
    {
        // LMMS divide el compás de 4/4 en 192 partes: 12 por semicorchea.
        private const int TicksPerStep = 12;
        // LMMS cuenta las notas desde el Do que en MIDI es el 12.
        private const int KeyOffset = 12;
        private const int DrumBank = 128;
        private const int InstrumentTrack = 0;
        // El SoundFont suena bajo: así las capas llegan al compresor con el mismo volumen que las ondas.
        private const double SoundFontGain = 2.5;

        /// El archivo del SoundFont (herramientas/musica/bajar_soundfont.ps1 lo baja).
        public const string SoundFontName = "GeneralUser-GS.sf2";

        // El kit de escobillas: su bombo es blando y se apaga en una décima de segundo. El de orquesta resuena un segundo entero y
        // embarra los graves.
        private const int BrushKit = 40;

        // Cuánta sala lleva cada instrumento, de 0 a 1.
        private static readonly Dictionary<string, double> Rooms = new Dictionary<string, double>
        {
            ["guitarra"] = 0.16, ["onda_cuadrada"] = 0.2, ["onda_triangular"] = 0.03, ["marimba"] = 0.18, ["flauta"] = 0.28, ["acordeon"] = 0.16,
            ["caja_de_musica"] = 0.32, ["campanitas"] = 0.3, ["colchon"] = 0.3, ["percusion"] = 0.1
        };

        /// El proyecto de la partitura, con una pista por toma. volume da el volumen de cada una en el mezclador, de 0 a 1. El
        /// SoundFont va solo con su nombre, sin carpeta: ForRendering pone la de cada PC.
        public static XDocument Write(Score score, Func<string, double> volume)
        {
            var takes = MusicFiles.Takes(score);
            var tracks = takes.Select((t, i) => Track(score, t, i + 1));
            var channels = takes.Select((t, i) => Channel(i + 1, t.Name, volume(t.Name), t.Instrument));
            return new XDocument(new XDocumentType("lmms-project", null, null, null),
                new XElement("lmms-project", new XAttribute("version", "1.0"), new XAttribute("type", "song"), new XAttribute("creator", "LMMS"), new XAttribute("creatorversion", "1.2.2"),
                    Element("head", ("bpm", score.Tempo), ("timesig_numerator", score.BeatsPerBar), ("timesig_denominator", score.BeatUnit), ("mastervol", 100), ("masterpitch", 0)),
                    new XElement("song",
                        new XElement("trackcontainer", new XAttribute("type", "song"), new XAttribute("visible", 1), new XAttribute("x", 5), new XAttribute("y", 5), new XAttribute("width", 900), new XAttribute("height", 420), tracks),
                        new XElement("fxmixer", new XAttribute("visible", 1), new XAttribute("x", 5), new XAttribute("y", 440), new XAttribute("width", 900), new XAttribute("height", 332), Master(), channels))));
        }

        /// Si lo guardó LMMS y no el código: la lista de controladores va siempre en lo que guarda LMMS y nunca en lo de Write.
        public static bool IsSavedByUser(XDocument project) => project.Descendants("controllers").Any();

        /// Si tiene justo las notas de la partitura: así se sabe si un proyecto generado quedó viejo.
        public static bool HasTheNotesOf(XDocument project, Score score) => Notes(project).SequenceEqual(Notes(Write(score, _ => 1)));

        /// Por qué ese proyecto no calza con la partitura, o null. El juego cambia de pista contando los compases de la partitura: con
        /// otro tempo o con otro largo, el loop quedaría corrido o doblado sobre sí mismo.
        public static string Mismatch(XDocument project, Score score)
        {
            foreach (var (name, title, expected) in new[] { ("bpm", "tempo", score.Tempo), ("timesig_numerator", "compás (arriba)", score.BeatsPerBar), ("timesig_denominator", "compás (abajo)", score.BeatUnit) })
            {
                var value = Head(project, name);
                if (value == null) return $"no tiene {title}: ¿es un proyecto de LMMS?";
                if (Math.Abs(value.Value - expected) > 0.01) return $"el {title} es {value.Value:0.##} y en la partitura es {expected:0.##}. Cámbialo también en herramientas/musica/partituras/{score.Name}.txt";
            }

            var (bars, scoreBars) = (NoteBars(project), NoteBars(Write(score, _ => 1)));
            return bars == scoreBars ? null : $"sus notas llegan al compás {bars} y las de la partitura, al {scoreBars}. Cambia también la partitura, o deja el mismo largo";
        }

        /// Lee un proyecto guardado por LMMS: .mmp es XML y .mmpz, el mismo XML comprimido.
        public static XDocument Load(string path)
        {
            if (!path.EndsWith(".mmpz", StringComparison.OrdinalIgnoreCase)) return XDocument.Load(path);
            using var file = File.OpenRead(path);
            // Los primeros 4 bytes son el largo y los 2 que siguen, la cabecera de zlib.
            file.Seek(6, SeekOrigin.Begin);
            using var xml = new DeflateStream(file, CompressionMode.Decompress);
            return XDocument.Load(xml);
        }

        /// El proyecto listo para tocar en este PC: con el SoundFont en su lugar, porque el archivo guarda la ruta del PC donde se
        /// hizo; con las cuatro melodías de estación sonando, si se toca por pistas (LMMS se salta las que están en silencio); todo corrido un compás,
        /// porque a veces un efecto parte con un clic (LmmsRenderer.Read lo descarta); y con un compás vacío al final de cada pista,
        /// para que todas duren lo mismo y alcance a sonar la cola. Un SoundFont elegido por el usuario se respeta.
        public static XDocument ForRendering(XDocument project, string soundFont, bool whole = false)
        {
            var copy = new XDocument(project);
            foreach (var track in whole ? Enumerable.Empty<XElement>() : copy.Descendants("track").Where(t => MusicFiles.SeasonNames.Any(s => ((string)t.Attribute("name") ?? "").EndsWith("_" + s, StringComparison.Ordinal))))
                track.SetAttributeValue("muted", 0);
            foreach (var player in copy.Descendants("sf2player"))
                if (UsesOurSoundFont(player)) player.SetAttributeValue("src", soundFont.Replace('\\', '/'));
            var bar = BarTicks(copy);
            var clips = Clips(copy).ToList();
            foreach (var clip in clips) clip.SetAttributeValue("pos", (int)clip.Attribute("pos") + bar);
            var bars = clips.Select(c => EndBar(c, bar)).DefaultIfEmpty(1).Max();
            foreach (var track in copy.Descendants("track").Where(t => (int)t.Attribute("type") == InstrumentTrack))
                track.Add(Element("pattern", ("type", 1), ("name", ""), ("muted", 0), ("steps", 16), ("pos", bars * bar), ("len", bar)));
            return copy;
        }

        /// Si ese instrumento usa el SoundFont del juego, esté donde esté.
        public static bool UsesOurSoundFont(XElement player)
        {
            var file = Path.GetFileName((string)player.Attribute("src") ?? "");
            return file.Length == 0 || file == SoundFontName;
        }

        // Si algo del encabezado está automatizado, LMMS lo guarda como elemento y no como atributo.
        private static double? Head(XDocument project, string name)
        {
            var head = project.Root?.Element("head");
            var text = (string)head?.Attribute(name) ?? (string)head?.Element(name)?.Attribute("value");
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : (double?)null;
        }

        private static int BarTicks(XDocument project) => (int)((Head(project, "timesig_numerator") ?? 4) * 16 / (Head(project, "timesig_denominator") ?? 4)) * TicksPerStep;

        private static IEnumerable<XElement> Clips(XDocument project) => project.Descendants("track").Elements().Where(e => e.Attribute("pos") != null);

        // El compás en que termina un trozo. LMMS no siempre guarda su largo: entonces dura hasta su última nota.
        private static int EndBar(XElement clip, int bar)
        {
            var notes = clip.Elements("note").Select(n => (int)n.Attribute("pos") + Math.Max(0, (int)n.Attribute("len"))).DefaultIfEmpty(0).Max();
            return ((int)clip.Attribute("pos") + Math.Max(notes, (int?)clip.Attribute("len") ?? 0) + bar - 1) / bar;
        }

        private static IEnumerable<string> Notes(XDocument project) => project.Descendants("note").Select(n => $"{(string)n.Attribute("key")} {(string)n.Attribute("pos")} {(string)n.Attribute("len")} {(string)n.Attribute("vol")}");

        // Hasta qué compás llegan las notas, sin contar los trozos vacíos.
        private static int NoteBars(XDocument project)
        {
            var bar = BarTicks(project);
            return Clips(project).SelectMany(c => c.Elements("note").Select(n => (int)c.Attribute("pos") + (int)n.Attribute("pos") + Math.Max(0, (int)n.Attribute("len")))).DefaultIfEmpty(0).Max(end => (end + bar - 1) / bar);
        }

        // Las ondas las hace TripleOscillator; lo demás, el SoundFont.
        private static bool IsWave(string instrument) => instrument.StartsWith("onda", StringComparison.Ordinal);

        private static XElement Track(Score score, MusicTake take, int channel)
        {
            var (name, instrument) = (take.Name, take.Instrument);
            var notes = take.Layer.Notes.Select(n => Element("note", ("key", n.Pitch - KeyOffset), ("pos", Tick(n.Start)), ("len", Math.Max(1, Tick(n.End) - Tick(n.Start))),
                ("vol", (int)Math.Round(n.Velocity * 125)), ("pan", 0)));
            var pattern = Element("pattern", ("type", 1), ("name", name), ("muted", 0), ("steps", 16), ("pos", 0), ("len", score.Steps * TicksPerStep));
            pattern.Add(notes);
            var body = Element("instrumenttrack", ("vol", 100), ("pan", (int)Math.Round(100 * MusicMix.PanOf(take.Layer.Name))), ("pitch", 0), ("pitchrange", 1), ("basenote", 57), ("usemasterpitch", 1), ("fxch", channel));
            body.Add(IsWave(instrument) ? Oscillators(instrument) : SoundFontPlayer(instrument, take.Layer.IsPercussion), Envelopes(instrument),
                Element("chordcreator", ("chord-enabled", 0), ("chord", 0), ("chordrange", 1)), Element("arpeggiator", ("arp-enabled", 0)),
                Element("midiport", ("basevelocity", 100), ("inputchannel", 0), ("outputchannel", 1), ("readable", 0), ("writable", 0)), Element("fxchain", ("enabled", 0), ("numofeffects", 0)));
            // De las cuatro melodías de estación suena la de la partitura: al abrir el proyecto se escucha la pista como es.
            var track = Element("track", ("type", InstrumentTrack), ("name", name), ("muted", take.IsMain ? 0 : 1), ("solo", 0));
            track.Add(body, pattern);
            return track;
        }

        private static XElement SoundFontPlayer(string instrument, bool drums) => new XElement("instrument", new XAttribute("name", "sf2player"),
            Element("sf2player", ("src", SoundFontName), ("bank", drums ? DrumBank : 0), ("patch", drums ? BrushKit : MusicInstruments.Get(instrument).Program), ("gain", SoundFontGain), ("reverbOn", 0), ("chorusOn", 0)));

        // Onda 1 es triángulo y 3, cuadrada. Dos osciladores apenas desafinados le dan cuerpo a la melodía; el bajo va solo.
        private static XElement Oscillators(string instrument)
        {
            var square = instrument == "onda_cuadrada";
            var wave = square ? 3 : 1;
            var element = Element("tripleoscillator", ("modalgo1", 2), ("modalgo2", 2), ("modalgo3", 2));
            for (var i = 0; i < 3; i++)
            {
                var on = i == 0 || (square && i == 1);
                foreach (var (key, value) in new (string, object)[]
                         {
                             ($"wavetype{i}", wave), ($"vol{i}", on ? 40 : 0), ($"pan{i}", 0), ($"coarse{i}", 0), ($"finel{i}", i == 1 ? 3 : 0), ($"finer{i}", i == 1 ? 3 : 0),
                             ($"phoffset{i}", 0), ($"stphdetun{i}", 0), ($"userwavefile{i}", "")
                         })
                    element.SetAttributeValue(key, value);
            }

            return new XElement("instrument", new XAttribute("name", "tripleoscillator"), element);
        }

        // Los tiempos van de 0 a 1 y LMMS los eleva al cuadrado (1 = 5 segundos). El SoundFont trae sus propias envolventes.
        private static XElement Envelopes(string instrument)
        {
            var wave = IsWave(instrument);
            var element = Element("eldata", ("fwet", wave ? 1 : 0), ("ftype", 0), ("fcut", instrument == "onda_cuadrada" ? 3200 : 1400), ("fres", 0.5));
            element.Add(Envelope("elvol", wave), Envelope("elcut", false), Envelope("elres", false));
            return element;
        }

        private static XElement Envelope(string name, bool on) => Element(name, ("pdel", 0), ("att", on ? 0.04 : 0), ("hold", on ? 0.05 : 0.5), ("dec", on ? 0.28 : 0.5), ("sustain", on ? 0.72 : 0.5),
            ("rel", on ? 0.13 : 0.1), ("amt", on ? 1 : 0), ("lamt", 0), ("lspd", 0.1), ("latt", 0), ("lpdel", 0), ("lshp", 0), ("x100", 0), ("ctlenvamt", 0));

        private static XElement Master() => ChannelElement(0, "Master", 1, Array.Empty<XElement>());

        // Primero la compresión, que empareja los golpes, y después la sala: al revés, la compresión subiría la cola.
        private static XElement Channel(int number, string name, double volume, string instrument)
        {
            var channel = ChannelElement(number, name, volume, new[] { Compressor(), Room(Rooms[instrument]) });
            channel.Add(Element("send", ("channel", 0), ("amount", 1)));
            return channel;
        }

        private static XElement ChannelElement(int number, string name, double volume, XElement[] effects)
        {
            var chain = Element("fxchain", ("enabled", effects.Length > 0 ? 1 : 0), ("numofeffects", effects.Length));
            chain.Add(effects);
            var channel = Element("fxchannel", ("num", number), ("name", name), ("volume", volume), ("muted", 0), ("soloed", 0));
            channel.Add(chain);
            return channel;
        }

        // SC4: ataque de 20 ms, caída de 200 ms, umbral de −24 dB y razón 2 a 1. Baja los golpes unos 3 dB sin que se note.
        private static XElement Compressor()
        {
            var controls = Element("ladspacontrols", ("ports", 7), ("link", 1));
            var values = new[] { 0.5, 20, 200, -24, 2, 6, 0 };
            for (var i = 0; i < values.Length; i++) controls.Add(Element($"port0{i}", ("data", values[i]), ("link", 1)));
            var effect = Effect("ladspaeffect", 1, controls);
            effect.Add(new XElement("key", Element("attribute", ("name", "file"), ("value", "sc4_1882.dll")), Element("attribute", ("name", "plugin"), ("value", "sc4"))));
            return effect;
        }

        private static XElement Room(double wet) => Effect("reverbsc", wet, Element("ReverbSCControls", ("input_gain", 0), ("size", 0.72), ("color", 6500), ("output_gain", 0)));

        private static XElement Effect(string name, double wet, XElement controls)
        {
            var effect = Element("effect", ("name", name), ("on", 1), ("wet", wet), ("autoquit", 1), ("gate", 0));
            effect.Add(controls);
            return effect;
        }

        private static int Tick(float step) => (int)Math.Round(step * TicksPerStep);

        private static XElement Element(string name, params (string key, object value)[] attributes) =>
            new XElement(name, attributes.Select(a => new XAttribute(a.key, Convert.ToString(a.value, CultureInfo.InvariantCulture))));
    }
}
