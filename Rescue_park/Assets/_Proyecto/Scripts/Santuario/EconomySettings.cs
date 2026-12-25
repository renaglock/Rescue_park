using System;
using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// Números de la economía. Los que dicen "CSV" salen de economia.csv; los demás son propuestas a balancear.
    /// Campos públicos en minúscula porque es una clase de datos que se serializa dentro de EconomySettingsAsset.
    [Serializable]
    public class EconomySettings
    {
        [Header("Visitantes al día (CSV: 8 + 2,9 × atractivo^0,65, ±10 %; el factor es 2,6 por la decisión 28)")]
        public float visitorBase = 8f;
        public float visitorFactor = 2.6f;
        public float visitorExponent = 0.65f;
        [Tooltip("CSV: azar de ±10 % (0,1)")]
        public float visitorRandomRange = 0.1f;
        [Tooltip("CSV: verano +15 %")]
        public float summerVisitorMultiplier = 1.15f;
        [Tooltip("CSV: invierno −15 %")]
        public float winterVisitorMultiplier = 0.85f;
        [Tooltip("CSV: el día 1 (tutorial) llegan 3 visitantes")]
        public int firstDayVisitors = 3;

        [Header("Atractivo (a balancear: el GDD dice que restan, no cuánto)")]
        [Tooltip("Atractivo que resta cada basura en el suelo")]
        public float litterAttractivenessPenalty = 2f;
        [Tooltip("Atractivo que resta cada recinto sucio")]
        public float dirtyEnclosureAttractivenessPenalty = 5f;

        [Header("Satisfacción (CSV: 60 % + 40 % × felicidad media, −3 % por enfermo hasta 5, tope 97 %)")]
        public float satisfactionBase = 0.6f;
        public float satisfactionFromHappiness = 0.4f;
        public float sickAnimalPenalty = 0.03f;
        public int maxSickAnimalsCounted = 5;
        [Tooltip("CSV: cada necesidad activa que no alcanza para todos resta hasta 30 %")]
        public float unmetNeedMaxPenalty = 0.3f;
        [Tooltip("CSV: mirador +3 %")]
        public float viewpointBonus = 0.03f;
        [Tooltip("CSV: guacamayo feliz +3 %")]
        public float happyMacawBonus = 0.03f;
        public float satisfactionCap = 0.97f;

        [Header("Necesidades de los visitantes (CSV)")]
        [Tooltip("CSV: las necesidades cuentan desde el día 2")]
        public int needsFromDay = 2;
        public int litterNeedFromLevel = 1;
        public int restNeedFromLevel = 2;
        public int toiletNeedFromLevel = 2;
        public int foodNeedFromLevel = 3;

        [Header("Servicios (CSV)")]
        public int visitorsPerBin = 25;
        [Tooltip("Casillas hasta un camino, sin diagonales, para que los visitantes usen el basurero (catálogo y decisiones.md, 10)")]
        public int binReach = 4;
        public int visitorsPerSeat = 8;
        public int benchSeats = 2;
        public int picnicTableSeats = 4;
        public int gazeboSeats = 6;
        public int visitorsPerToilet = 40;
        public int salesPerFoodStall = 60;

        [Header("Tienda y snacks (CSV)")]
        public int shopFromLevel = 2;
        [Tooltip("CSV: compra el 25 % + 35 % × satisfacción")]
        public float shopBuyersBase = 0.25f;
        public float shopBuyersFromSatisfaction = 0.35f;
        [Tooltip("CSV: gasto medio 4 + 0,5 por especie + 2 por especie rara")]
        public float shopSpendBase = 4f;
        public float shopSpendPerSpecies = 0.5f;
        public float shopSpendPerRareSpecies = 2f;
        public float shopSpendCap = 12f;
        [Tooltip("CSV: tope de 15 en la Reserva, que trae más productos")]
        public float reserveShopSpendCap = 15f;
        public int buyersPerShop = 120;
        public int snacksFromLevel = 3;
        [Tooltip("CSV: la mitad de los visitantes tiene hambre")]
        public float hungryVisitors = 0.5f;
        public int snackPrice = 3;

        [Header("Raciones (CSV; la hibernación come ¼, en AjustesAnimales)")]
        public float winterRationMultiplier = 1.25f;

        [Header("Astas del ciervo (CSV: 80 por ciervo adulto al final de cada invierno, desde el nivel 4)")]
        public int antlerPrice = 80;
        public int antlerLevel = 4;

        [Header("Rescates (CSV)")]
        [Tooltip("CSV: el primer rescate diario es el día 2 (el día 1 es la misión de Copito)")]
        public int firstRescueDay = 2;
        [Tooltip("CSV: días 2 y 3, uno seguro cada día")]
        public int guaranteedRescueUntilDay = 3;
        [Tooltip("CSV: desde el día 4, 25 % de probabilidad de un segundo")]
        public float secondRescueChance = 0.25f;
        [Tooltip("CSV: las raras, en 1 de cada 10 rescates de su zona")]
        public float rareRescueChance = 0.1f;
        [Tooltip("CSV: 2 de cada 3 en la selva mientras falten sus animales para la Reserva")]
        public float jungleRescueShareWhileMissing = 2f / 3f;
        [Tooltip("CSV: después, mitad y mitad")]
        public float jungleRescueShareAfter = 0.5f;

        [Header("Basura (a balancear)")]
        [Tooltip("Basuras que deja en el suelo cada visitante que no alcanza a usar un basurero")]
        public float litterPerUnservedVisitor = 0.2f;

        [Header("Recolección (GDD, vecinos; la selva, a balancear)")]
        [Tooltip("Lo que repone el bosque cada mañana")]
        public int forestBranches = 8;
        public int forestStones = 6;
        public int forestHerbs = 4;
        public int forestBerries = 8;
        [Tooltip("Lo que repone la selva cada mañana (decisiones.md, 11)")]
        public int jungleFruits = 8;
        public int jungleBranches = 8;
        public int jungleHerbs = 4;
        [Tooltip("Raciones que reemplazan las bayas (bosque) y las frutas (selva) de la mochila cada día, por zona (economia.csv)")]
        public int freeRationsPerZone = 4;

        [Header("Empleados de la Reserva (CSV; el tope, a balancear)")]
        public int keeperWage = 150;
        public int cleanerWage = 100;
        public int janitorWage = 100;
        public int enclosuresPerKeeper = 6;
        public int enclosuresPerCleaner = 6;
        public int visitorsPerJanitor = 150;
        [Tooltip("A balancear: cuántos de cada tipo se pueden contratar")]
        public int maxEmployeesPerKind = 10;

        [Header("Áreas extra de la Reserva (CSV; los lugares, a balancear)")]
        public int[] extraAreaPrices = { 3000, 4500, 6500, 9000, 12500, 17000, 23000 };
        public int extraAreaSize = 12;
        [Tooltip("A balancear: la esquina de cada área. Por defecto, 4 sobre la Reserva (50×34) y 3 a su derecha; la grilla tiene que medir 62×46")]
        public Vector2Int[] extraAreaSlots =
        {
            new Vector2Int(0, 34), new Vector2Int(12, 34), new Vector2Int(24, 34), new Vector2Int(36, 34),
            new Vector2Int(50, 0), new Vector2Int(50, 12), new Vector2Int(50, 24)
        };

        [Header("Amistad (GDD; lo marcado, a balancear)")]
        public int talkPoints = 1;
        public int errandPoints = 3;
        [Tooltip("Puntos en total para cada corazón, de 1 a 5")]
        public int[] heartThresholds = { 5, 12, 21, 32, 45 };
        [Tooltip("Tito con 3 corazones: la comida de los animales cuesta menos (economia.csv)")]
        public float titoRationDiscount = 0.2f;
        [Tooltip("A balancear: Ana con 3 corazones, las curas en la clínica tardan esta fracción menos")]
        public float anaClinicSpeedup = 0.25f;
        [Tooltip("A balancear: después del sexto encargo se repiten pidiendo esta cantidad más por vuelta")]
        public int errandRepeatExtra = 1;

        [Header("Visitantes caminando (a balancear)")]
        [Tooltip("Hora en que abre el parque (el GDD dice que los visitantes llegan solo de día)")]
        public float openHour = 7f;
        [Tooltip("Hora en que se va el último visitante")]
        public float closeHour = 21f;
        [Tooltip("Desde qué hora se puede dormir (decisiones.md, 17); antes, la cama responde con una frase")]
        public float sleepFromHour = 20f;
        [Tooltip("A qué hora despierta el cuidador después de dormir (a balancear)")]
        public float wakeHour = 6f;
        [Tooltip("Horas que dura una visita, con la vuelta a la entrada: llegan durante 12 horas y con 300 al día hay unos 50 a la vez (economia.csv)")]
        public float visitHours = 2f;
        [Tooltip("Casillas que camina un visitante por hora de juego (1 hora = 37,5 s reales)")]
        public float visitorWalkCellsPerHour = 60f;
        [Tooltip("Horas que se detiene frente a cada recinto o servicio")]
        public float lookHours = 0.25f;

        /// Corrige valores que romperían la fórmula (un azar de 100 % o más puede dar cero visitantes).
        /// Lo llama EconomySettingsAsset.OnValidate al editar en el Inspector.
        public void Sanitize()
        {
            SanitizeVisitorFormula();
            SanitizeServices();
            SanitizeForageAndStaff();
            SanitizeReserveAndNeighbors();
            SanitizeHours();
            SanitizeShopAndRescues();
        }

        // La fórmula de visitantes y lo que resta atractivo o satisfacción.
        private void SanitizeVisitorFormula()
        {
            visitorBase = Math.Max(0f, visitorBase);
            visitorFactor = Math.Max(0f, visitorFactor);
            visitorExponent = Math.Max(0f, visitorExponent);
            visitorRandomRange = Math.Max(0f, Math.Min(0.9f, visitorRandomRange));
            summerVisitorMultiplier = Math.Max(0f, summerVisitorMultiplier);
            winterVisitorMultiplier = Math.Max(0f, winterVisitorMultiplier);
            firstDayVisitors = Math.Max(0, firstDayVisitors);
            litterAttractivenessPenalty = Math.Max(0f, litterAttractivenessPenalty);
            dirtyEnclosureAttractivenessPenalty = Math.Max(0f, dirtyEnclosureAttractivenessPenalty);
            satisfactionCap = Math.Max(0f, Math.Min(1f, satisfactionCap));
            maxSickAnimalsCounted = Math.Max(0, maxSickAnimalsCounted);
            unmetNeedMaxPenalty = Math.Max(0f, Math.Min(1f, unmetNeedMaxPenalty));
        }

        // Los servicios: basureros, asientos, baños, comida y tienda.
        private void SanitizeServices()
        {
            visitorsPerBin = Math.Max(1, visitorsPerBin);
            binReach = Math.Max(0, binReach);
            visitorsPerSeat = Math.Max(1, visitorsPerSeat);
            visitorsPerToilet = Math.Max(1, visitorsPerToilet);
            salesPerFoodStall = Math.Max(1, salesPerFoodStall);
            buyersPerShop = Math.Max(1, buyersPerShop);
            hungryVisitors = Math.Max(0f, Math.Min(1f, hungryVisitors));
            snackPrice = Math.Max(0, snackPrice);
            shopSpendCap = Math.Max(0f, shopSpendCap);
            reserveShopSpendCap = Math.Max(0f, reserveShopSpendCap);
            winterRationMultiplier = Math.Max(0f, winterRationMultiplier);
            litterPerUnservedVisitor = Math.Max(0f, litterPerUnservedVisitor);
        }

        // La recolección y los empleados.
        private void SanitizeForageAndStaff()
        {
            forestBranches = Math.Max(0, forestBranches);
            forestStones = Math.Max(0, forestStones);
            forestHerbs = Math.Max(0, forestHerbs);
            forestBerries = Math.Max(0, forestBerries);
            jungleFruits = Math.Max(0, jungleFruits);
            jungleBranches = Math.Max(0, jungleBranches);
            jungleHerbs = Math.Max(0, jungleHerbs);
            freeRationsPerZone = Math.Max(0, freeRationsPerZone);
            keeperWage = Math.Max(0, keeperWage);
            cleanerWage = Math.Max(0, cleanerWage);
            janitorWage = Math.Max(0, janitorWage);
            enclosuresPerKeeper = Math.Max(1, enclosuresPerKeeper);
            enclosuresPerCleaner = Math.Max(1, enclosuresPerCleaner);
            visitorsPerJanitor = Math.Max(1, visitorsPerJanitor);
            maxEmployeesPerKind = Math.Max(0, maxEmployeesPerKind);
        }

        // Las áreas extra, las astas y los vecinos.
        private void SanitizeReserveAndNeighbors()
        {
            extraAreaPrices ??= System.Array.Empty<int>();
            for (var i = 0; i < extraAreaPrices.Length; i++) extraAreaPrices[i] = Math.Max(0, extraAreaPrices[i]);
            extraAreaSize = Math.Max(1, extraAreaSize);
            extraAreaSlots ??= System.Array.Empty<Vector2Int>();
            antlerPrice = Math.Max(0, antlerPrice);
            antlerLevel = Math.Max(1, antlerLevel);
            talkPoints = Math.Max(0, talkPoints);
            errandPoints = Math.Max(0, errandPoints);
            heartThresholds ??= System.Array.Empty<int>();
            titoRationDiscount = Math.Max(0f, Math.Min(1f, titoRationDiscount));
            anaClinicSpeedup = Math.Max(0f, Math.Min(0.9f, anaClinicSpeedup));
            errandRepeatExtra = Math.Max(0, errandRepeatExtra);
        }

        // Los horarios: abrir, cerrar, despertar y dormir, en ese orden.
        private void SanitizeHours()
        {
            openHour = Math.Max(0f, Math.Min(23f, openHour));
            closeHour = Math.Max(openHour + 1f, Math.Min(24f, closeHour));
            visitHours = Math.Max(0.1f, Math.Min(closeHour - openHour, visitHours));
            // Horas enteras: el aviso de "ya puedes dormir" llega con el cambio de hora (GameClock.HourChanged).
            wakeHour = (float)Math.Round(Math.Max(0f, Math.Min(22f, wakeHour)), MidpointRounding.AwayFromZero);
            sleepFromHour = (float)Math.Round(Math.Max(wakeHour + 1f, Math.Min(23f, sleepFromHour)), MidpointRounding.AwayFromZero);
            visitorWalkCellsPerHour = Math.Max(1f, visitorWalkCellsPerHour);
            lookHours = Math.Max(0f, lookHours);
        }

        // La satisfacción, la tienda y los rescates.
        private void SanitizeShopAndRescues()
        {
            satisfactionBase = Math.Max(0f, satisfactionBase);
            satisfactionFromHappiness = Math.Max(0f, satisfactionFromHappiness);
            sickAnimalPenalty = Math.Max(0f, sickAnimalPenalty);
            benchSeats = Math.Max(0, benchSeats);
            picnicTableSeats = Math.Max(0, picnicTableSeats);
            gazeboSeats = Math.Max(0, gazeboSeats);
            shopBuyersBase = Math.Max(0f, shopBuyersBase);
            shopBuyersFromSatisfaction = Math.Max(0f, shopBuyersFromSatisfaction);
            shopSpendBase = Math.Max(0f, shopSpendBase);
            shopSpendPerSpecies = Math.Max(0f, shopSpendPerSpecies);
            shopSpendPerRareSpecies = Math.Max(0f, shopSpendPerRareSpecies);
            firstRescueDay = Math.Max(1, firstRescueDay);
            guaranteedRescueUntilDay = Math.Max(firstRescueDay - 1, guaranteedRescueUntilDay);
            secondRescueChance = Math.Max(0f, Math.Min(1f, secondRescueChance));
            rareRescueChance = Math.Max(0f, Math.Min(1f, rareRescueChance));
            jungleRescueShareWhileMissing = Math.Max(0f, Math.Min(1f, jungleRescueShareWhileMissing));
            jungleRescueShareAfter = Math.Max(0f, Math.Min(1f, jungleRescueShareAfter));
        }
    }
}
