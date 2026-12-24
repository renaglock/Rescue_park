using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Game;
using RescueRanch.Missions;
using RescueRanch.Sanctuary;
using RescueRanch.Saving;

namespace RescueRanch.Playtest
{
    /// El parque de muestra de la escena de prueba: una Reserva (nivel 5) con las 16 especies, sus caminos, servicios, negocios,
    /// decoraciones y la clínica, y terreno libre arriba para probar el modo edición. Es una partida como cualquiera: pasa por
    /// SanctuarySession.Load.
    public static class SampleParkData
    {
        private const int Seed = 7;
        private const int ParkDay = 3;
        private const float StartHour = 10f;
        private const float NeedsAtStart = 75f;

        /// El parque de muestra con el bosque por hacer: las misiones 2 y 3 abiertas (el nivel ya alcanza) y todo por recolectar.
        public static SanctuarySession ForForest(GameContent content)
        {
            var data = Build(content);
            for (var i = 2; i < data.missions.Length; i += 2) data.missions[i] = MissionSystem.Closed;
            var session = SanctuarySession.Load(content, data);
            session.Forage.ReplenishZones();
            return session;
        }

        // Cada recinto con su especie, la casilla de su esquina, cuántos adultos y si hay una cría. Todos tocan una calle.
        private static readonly (string species, int x, int y, int adults, bool baby)[] Enclosures =
        {
            ("Conejo", 2, 5, 2, true), ("Erizo", 5, 5, 2, false), ("Ardilla", 12, 5, 3, false), ("Tortuga", 16, 5, 2, false),
            ("Mapache", 20, 5, 3, false), ("ZorroRojo", 26, 4, 2, true), ("PandaRojo", 33, 4, 3, false), ("Coati", 40, 4, 4, false),
            ("Ciervo", 2, 9, 3, true), ("Tapir", 12, 9, 3, false), ("Okapi", 26, 9, 3, false), ("Capibara", 36, 9, 3, true),
            ("Perezoso", 43, 9, 3, false), ("Tucan", 2, 22, 4, false), ("Guacamayo", 9, 18, 4, false), ("MonoCapuchino", 16, 18, 4, false)
        };

        // Las calles y el agua, como rectángulos. Donde se topan con algo colocado antes, esa casilla se salta.
        private static readonly (string item, int x, int y, int width, int height)[] Strips =
        {
            ("CaminoDePiedra", 0, 0, 50, 1), ("CaminoDePiedra", 0, 1, 1, 26), ("CaminoDePiedra", 0, 8, 50, 1), ("CaminoDeTierra", 0, 17, 50, 1),
            ("CaminoDeTierra", 0, 26, 50, 1), ("CaminoDePiedra", 24, 1, 1, 25), ("CaminoDeTierra", 42, 9, 1, 5), ("CaminoDeTierra", 42, 16, 1, 1),
            ("Arroyo", 38, 14, 9, 2), ("Seto", 34, 9, 1, 5)
        };

        private static readonly (string item, int x, int y)[] Objects =
        {
            // La entrada, la clínica y los negocios.
            ("EntradaDecorada", 0, 0), ("ClinicaVeterinaria", 3, 1), ("TiendaDeSouvenirs", 12, 1), ("Bano", 17, 1), ("PuestoDeComida", 20, 1),
            ("ArcoDeFlores", 10, 8), ("CartelDeMadera", 6, 1), ("Flores", 7, 1), ("Basurero", 8, 1), ("Banca", 9, 1), ("Farol", 16, 1), ("Basurero", 19, 1),
            ("Flores", 22, 1), ("Farol", 23, 1), ("Arbol", 23, 3), ("Hongos", 22, 3), ("Arbusto", 9, 7), ("Flores", 10, 7), ("Flores", 15, 7), ("Farol", 19, 7),
            // La plaza, a la derecha.
            ("Farol", 25, 1), ("Glorieta", 26, 1), ("Basurero", 29, 1), ("MesaDePicnic", 30, 1), ("Fuente", 33, 1), ("Flores", 32, 1), ("Flores", 35, 1),
            ("Mirador", 36, 1), ("Estatua", 39, 1), ("Banca", 42, 1), ("Basurero", 44, 1), ("Farol", 45, 1), ("ArbolGrande", 47, 2), ("JardinDeFlores", 47, 5),
            ("Arbol", 25, 6), ("Arbusto", 32, 7), ("Arbusto", 39, 7),
            // Entre los recintos grandes.
            ("Banca", 3, 16), ("Basurero", 6, 16), ("Banca", 8, 16), ("Farol", 11, 16), ("Banca", 13, 16), ("Basurero", 16, 16), ("Flores", 18, 16),
            ("Arbol", 11, 13), ("Arbusto", 11, 11), ("Banderines", 21, 9), ("ArbolGrande", 21, 11), ("TroncoCaido", 21, 14), ("Pajarera", 21, 16), ("RelojDeSol", 22, 16),
            ("Banca", 28, 16), ("Farol", 31, 16), ("Basurero", 33, 16), ("Bano", 34, 15), ("PuenteDeMadera", 42, 14), ("Flores", 41, 16), ("Flores", 43, 16),
            ("Arbol", 36, 14), ("Arbol", 48, 14),
            // El jardín de arriba.
            ("ArbolGrande", 3, 18), ("Arbol", 6, 19), ("Hongos", 7, 18), ("JardinDeFlores", 9, 23), ("Banca", 12, 25), ("Fuente", 16, 23), ("Banca", 19, 25),
            ("Farol", 15, 25), ("Basurero", 22, 25), ("RocaDecorativa", 23, 22), ("ArbolGrande", 26, 19), ("Flores", 29, 18), ("MesaDePicnic", 31, 18), ("Basurero", 33, 18),
            ("PuestoDeComida", 35, 18), ("Farol", 38, 18), ("JardinDeFlores", 40, 19), ("Bano", 43, 18), ("Arbol", 46, 20), ("Arbol", 48, 19)
        };

        /// Los datos del parque, con las especies y los precios del contenido.
        public static SaveData Build(GameContent content)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            var data = new SaveData
            {
                version = SaveData.CurrentVersion,
                coins = new NewGameOptions().StartCoins,
                day = ParkDay,
                secondsIntoDay = StartHour * GameClock.SecondsPerHour,
                gridWidth = new NewGameOptions().GridWidth,
                gridHeight = new NewGameOptions().GridHeight,
                level = content.Levels.MaxLevel,
                missionSpecies = content.Missions.SelectMany(m => m.UnlockSpecies).ToList(),
                // Todas las misiones hechas: así los objetos que desbloquean se pueden colocar.
                missions = content.Missions.SelectMany(m => new[] { m.Steps.Count, 0 }).ToArray()
            };
            var taken = new HashSet<(int, int)>();
            foreach (var (id, x, y) in Objects) Put(data, content, taken, id, x, y);
            foreach (var strip in Strips)
                for (var x = strip.x; x < strip.x + strip.width; x++)
                    for (var y = strip.y; y < strip.y + strip.height; y++)
                        // El puente va sobre el arroyo.
                        if (strip.item == "Arroyo" || !taken.Contains((x, y))) Put(data, content, taken, strip.item, x, y);
            var random = new Random(Seed);
            foreach (var enclosure in Enclosures) AddEnclosure(data, content, taken, enclosure, random);
            MakeOneSick(data);
            return data;
        }

        private static void AddEnclosure(SaveData data, GameContent content, HashSet<(int, int)> taken,
            (string species, int x, int y, int adults, bool baby) enclosure, Random random)
        {
            var species = content.Species(enclosure.species);
            var item = content.Item(EnclosureRules.SmallestItem(species.MinEnclosure));
            var enclosureId = Put(data, content, taken, item.Id, enclosure.x, enclosure.y);
            foreach (var (id, cell) in EnclosureKit.For(species, item)) Put(data, content, taken, id, enclosure.x + cell.x, enclosure.y + cell.y);
            for (var i = 0; i < enclosure.adults + (enclosure.baby ? 1 : 0); i++)
            {
                var animal = RescueRules.NewAnimal(data.animals.Count + 1, species, random);
                animal.name = data.animals.Count == 0 ? new NewGameOptions().FirstAnimalName : $"{species.Id} {i + 1}";
                animal.enclosureId = enclosureId;
                animal.food = animal.water = animal.fun = NeedsAtStart;
                // Macho y hembra alternados, para que puedan nacer crías.
                animal.sex = i % 2 == 0 ? Sex.Male : Sex.Female;
                if (i >= enclosure.adults) animal.ageDays = 1f;
                data.animals.Add(animal);
            }
        }

        // Un erizo enfermo para probar la clínica, y algo que limpiar en el recinto de Copito.
        private static void MakeOneSick(SaveData data)
        {
            data.animals.First(a => a.speciesId == "Erizo").isSick = true;
            data.poops.Add(new PoopSave { enclosureId = data.animals[0].enclosureId, count = 2 });
        }

        private static int Put(SaveData data, GameContent content, HashSet<(int, int)> taken, string itemId, int x, int y)
        {
            var item = content.Item(itemId);
            var id = data.placements.Count + 1;
            data.placements.Add(new PlacedItemSave { id = id, itemId = itemId, x = x, y = y, paidCost = item.Cost });
            for (var cx = x; cx < x + item.Width; cx++)
                for (var cy = y; cy < y + item.Height; cy++)
                    taken.Add((cx, cy));
            return id;
        }
    }
}
