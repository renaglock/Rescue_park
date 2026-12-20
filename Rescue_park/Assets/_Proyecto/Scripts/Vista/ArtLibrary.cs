using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.View
{
    /// Todos los sprites del juego por hoja y por nombre de cuadro, y el sprite de cada objeto del catálogo. Lo arma
    /// Rescue Ranch > Generar arte: un sprite de Arte/Final gana siempre sobre el de Arte/Generado.
    public class ArtLibrary : ScriptableObject
    {
        [Serializable]
        public class Sheet
        {
            public string name;
            public string[] frames;
            public Sprite[] sprites;
        }

        [Serializable]
        public class ItemArt
        {
            public string itemId;
            public string sheet;
            public string frame;
        }

        [SerializeField] private Sheet[] _sheets = Array.Empty<Sheet>();
        [SerializeField] private ItemArt[] _items = Array.Empty<ItemArt>();
        [Tooltip("El sprite de los objetos sin arte todavía")]
        [SerializeField] private string _fallbackSheet = "objetos/objetos";
        [SerializeField] private string _fallbackFrame = "cartel";

        private Dictionary<string, Sheet> _byName;
        private Dictionary<string, ItemArt> _byItem;
        private readonly Dictionary<(string, string), Sprite[]> _sequences = new Dictionary<(string, string), Sprite[]>();

        /// Los objetos del catálogo con arte propio; los demás usan el de reemplazo.
        public IEnumerable<string> ItemsWithArt => Lookup().items.Keys;

        /// La hoja de la estación (por ejemplo tiles/suelo_otono) si existe; si no, la de siempre.
        public string ForSeason(string sheet, RescueRanch.Core.Season season)
        {
            var seasonal = $"{sheet}_{SeasonSuffix(season)}";
            return Has(seasonal) ? seasonal : sheet;
        }

        /// El sufijo de las hojas de cada estación.
        public static string SeasonSuffix(RescueRanch.Core.Season season) =>
            season switch
            {
                RescueRanch.Core.Season.Summer => "verano",
                RescueRanch.Core.Season.Autumn => "otono",
                RescueRanch.Core.Season.Winter => "invierno",
                _ => "primavera"
            };

        /// Lo llama el generador al terminar.
        public void Set(Sheet[] sheets, ItemArt[] items)
        {
            _sheets = sheets;
            _items = items;
            _byName = null;
            _byItem = null;
            _sequences.Clear();
        }

        /// Si existe la hoja.
        public bool Has(string sheet) => Lookup().sheets.ContainsKey(sheet);

        /// Un cuadro por su nombre; falla con un mensaje claro si no existe.
        public Sprite Get(string sheet, string frame)
        {
            var s = SheetOf(sheet);
            var i = Array.IndexOf(s.frames, frame);
            if (i < 0 || s.sprites[i] == null) throw new KeyNotFoundException($"La hoja {sheet} no tiene el cuadro {frame}");
            return s.sprites[i];
        }

        /// Un cuadro por su posición en la hoja (los tiles del camino y del agua).
        public Sprite At(string sheet, int index) => SheetOf(sheet).sprites[index];

        /// Cuántos cuadros tiene la hoja.
        public int Count(string sheet) => SheetOf(sheet).sprites.Length;

        /// Los cuadros de una animación, en orden: los que se llaman prefijo0, prefijo1… (por ejemplo "abajo_camina").
        public Sprite[] Sequence(string sheet, string prefix)
        {
            if (_sequences.TryGetValue((sheet, prefix), out var cached)) return cached;
            var s = SheetOf(sheet);
            var frames = new List<Sprite>();
            for (var i = 0; ; i++)
            {
                var index = Array.IndexOf(s.frames, prefix + i);
                if (index < 0) break;
                frames.Add(s.sprites[index]);
            }

            if (frames.Count == 0) throw new KeyNotFoundException($"La hoja {sheet} no tiene la animación {prefix}");
            return _sequences[(sheet, prefix)] = frames.ToArray();
        }

        /// El sprite de un objeto del catálogo, o el de reemplazo si todavía no tiene arte.
        public Sprite ForItem(string itemId) =>
            itemId != null && Lookup().items.TryGetValue(itemId, out var art) ? Get(art.sheet, art.frame) : Get(_fallbackSheet, _fallbackFrame);

        private Sheet SheetOf(string sheet) =>
            sheet != null && Lookup().sheets.TryGetValue(sheet, out var s) ? s : throw new KeyNotFoundException($"No existe la hoja de arte {sheet}: corre Rescue Ranch > Generar arte");

        private (Dictionary<string, Sheet> sheets, Dictionary<string, ItemArt> items) Lookup()
        {
            if (_byName != null) return (_byName, _byItem);
            _byName = new Dictionary<string, Sheet>();
            foreach (var sheet in _sheets) _byName[sheet.name] = sheet;
            _byItem = new Dictionary<string, ItemArt>();
            foreach (var item in _items) _byItem[item.itemId] = item;
            return (_byName, _byItem);
        }
    }
}
