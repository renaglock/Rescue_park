using System;

namespace RescueRanch.Animals
{
    // El estado propio de un animal: lo único que se guarda. Los datos de su especie se buscan por speciesId.
    // Campos públicos para que JsonUtility los serialice.
    [Serializable]
    public class AnimalState
    {
        public int id;
        public string name;
        public string speciesId;
        public Sex sex;
        public float ageDays;
        public float weightKg;
        public Personality personality;
        public FavoriteDecoration favoriteDecoration;
        // 0 = sin padre o madre conocidos (llegó por misión o rescate).
        public int motherId;
        public int fatherId;
        // 0 = sin recinto (espera en la caja de transporte). Es el id del recinto en ParkGrid.
        public int enclosureId;
        // 0 = no está preñada.
        public float pregnancyDaysLeft;
        public int pregnancyFatherId;
        // Días seguidos feliz (para las crías hacen falta 5) y días de descanso de la madre después del parto.
        public int happyDays;
        public int restDaysLeft;
        // Anoche comió comida básica porque no alcanzó para las raciones: hoy queda a lo más en normal (decisiones.md, 8).
        public bool ateBasicFood;

        public float food = NeedsRules.Max;
        public float water = NeedsRules.Max;
        public float fun = NeedsRules.Max;

        // Tiempo desde la última hez (CleaningSystem).
        public float daysSincePoop;

        // Salud (HealthRules). daysAtZero: tiempo seguido con la comida o el agua en 0.
        public float daysAtZero;
        public bool isSick;
        public bool inClinic;
        public float recoveryDaysLeft;
        public bool herbsGiven;
    }
}
