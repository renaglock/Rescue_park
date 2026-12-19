using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Saving
{
    // Guardar y cargar la partida: un solo JSON con versión en Application.persistentDataPath.
    public static class SaveGame
    {
        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "partida.json");

        // Los animales van por referencia: escribe el JSON enseguida.
        public static SaveData Capture(Wallet wallet, GameClock clock, ParkGrid grid, CleaningSystem cleaning, IEnumerable<AnimalState> animals)
        {
            return new SaveData
            {
                version = SaveData.CurrentVersion,
                coins = wallet.Coins,
                day = clock.Day,
                secondsIntoDay = clock.SecondsIntoDay,
                gridWidth = grid.Width,
                gridHeight = grid.Height,
                placements = grid.Placements
                    .Select(p => new PlacedItemSave { id = p.Id, itemId = p.Item.Id, x = p.X, y = p.Y, paidCost = p.PaidCost })
                    .ToList(),
                poops = cleaning.AllPoops.OrderBy(kv => kv.Key)
                    .Select(kv => new PoopSave { enclosureId = kv.Key, count = kv.Value })
                    .ToList(),
                animals = animals.ToList()
            };
        }

        public static string ToJson(SaveData data) => JsonUtility.ToJson(data, true);

        public static SaveData FromJson(string json)
        {
            SaveData data;
            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (ArgumentException e)
            {
                throw new InvalidDataException("La partida no es un JSON válido", e);
            }

            if (data == null || data.version < 1) throw new InvalidDataException("La partida no tiene versión");
            if (data.version > SaveData.CurrentVersion)
                throw new InvalidDataException($"La partida es de una versión más nueva ({data.version}) que la del juego ({SaveData.CurrentVersion})");
            return data;
        }

        // Escribe primero un .tmp y después lo cambia por el archivo, para no perder la partida si algo falla a medias.
        public static void WriteFile(SaveData data, string path)
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, ToJson(data));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        // null si todavía no hay partida guardada.
        public static SaveData ReadFile(string path)
        {
            return File.Exists(path) ? FromJson(File.ReadAllText(path)) : null;
        }

        // Arma los sistemas desde la partida. La grilla se valida con ParkGrid.Validate, la misma regla del editor:
        // lo que no cabe se quita y se devuelve lo que se pagó.
        public static LoadedGame Restore(SaveData data, Func<string, ItemDefinition> findItem, AnimalSettings settings)
        {
            var result = new LoadedGame { Grid = new ParkGrid(data.gridWidth, data.gridHeight) };
            var refund = 0;

            // Los recintos primero, para que lo de adentro encuentre su recinto.
            var placements = (data.placements ?? new List<PlacedItemSave>())
                .Select(p => (save: p, item: findItem(p.itemId)))
                .OrderBy(p => p.item != null && p.item.Kind == ItemKind.Enclosure ? 0 : 1)
                .ThenBy(p => p.save.id);
            foreach (var (save, item) in placements)
            {
                string problem = null;
                if (item == null) problem = "no existe en el catálogo";
                else if (save.id <= 0 || result.Grid.GetPlacement(save.id) != null) problem = "id repetido o inválido";
                else
                {
                    var error = result.Grid.Validate(item, save.x, save.y, int.MaxValue); // ya está pagado
                    if (error != EditError.None) problem = error.ToString();
                }

                if (problem == null)
                {
                    result.Grid.Place(item, save.x, save.y, Math.Max(0, save.paidCost), save.id);
                    continue;
                }

                refund += Math.Max(0, save.paidCost);
                result.Repairs.Add($"Se quitó {save.itemId} #{save.id} en ({save.x},{save.y}): {problem}");
            }

            result.Wallet = new Wallet(checked(Math.Max(0, data.coins) + refund));

            var day = Math.Max(1, data.day);
            var seconds = data.secondsIntoDay >= 0 && data.secondsIntoDay < GameClock.SecondsPerDay ? data.secondsIntoDay : 0;
            if (day != data.day || seconds != data.secondsIntoDay) result.Repairs.Add($"Reloj inválido: día {data.day}, {data.secondsIntoDay} s");
            result.Clock = new GameClock(day, seconds);

            result.Cleaning = new CleaningSystem(settings);
            foreach (var poop in data.poops ?? new List<PoopSave>())
            {
                if (IsEnclosure(result.Grid, poop.enclosureId)) result.Cleaning.SetPoops(poop.enclosureId, poop.count);
                else result.Repairs.Add($"Heces en el recinto {poop.enclosureId}, que ya no existe");
            }

            result.Animals = data.animals ?? new List<AnimalState>();
            foreach (var animal in result.Animals)
            {
                if (animal.enclosureId == 0 || IsEnclosure(result.Grid, animal.enclosureId)) continue;
                result.Repairs.Add($"{animal.name} (#{animal.id}) vuelve a la caja de transporte: su recinto {animal.enclosureId} ya no existe");
                animal.enclosureId = 0;
            }

            return result;
        }

        private static bool IsEnclosure(ParkGrid grid, int id) => grid.GetPlacement(id)?.Item.Kind == ItemKind.Enclosure;
    }
}
