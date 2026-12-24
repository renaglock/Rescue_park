using System.Collections.Generic;
using RescueRanch.Animals;

namespace RescueRanch.Sanctuary
{
    /// Los datos del recuento del día (RF-14): caja, visitantes, lo que más gustó y lo que faltó, animales y metas.
    /// La pantalla del recuento los muestra; los textos van en Localization.
    public class DaySummary
    {
        public int Day { get; set; }
        public float Attractiveness { get; set; }
        public int Visitors { get; set; }
        /// De 0 a 1.
        public float Satisfaction { get; set; }
        public int SatisfiedVisitors { get; set; }
        /// La necesidad de los visitantes que más faltó; None si alcanzó todo.
        public VisitorNeed MissingNeed { get; set; }
        /// La especie que más atractivo sumó ("lo que más gustó"); null si ninguna sumó.
        public string FavoriteSpeciesId { get; set; }
        public int TicketIncome { get; set; }
        public int ShopIncome { get; set; }
        public int SnackIncome { get; set; }
        /// Las astas de los ciervos adultos, solo el último día del invierno.
        public int AntlerIncome { get; set; }
        /// Ingresos del día.
        public int Income => TicketIncome + ShopIncome + SnackIncome + AntlerIncome;
        public int RationCost { get; set; }
        /// Raciones que cubrieron las bayas y frutas de la mochila (ya descontadas de RationCost).
        public int FreeRations { get; set; }
        /// false: no alcanzaron las monedas y los que no comieron bayas ni frutas comieron comida básica gratis; al día siguiente
        /// quedan a lo más en normal (decisiones.md, 8).
        public bool RationsPaid { get; set; }
        /// Los sueldos que se pagaron esa noche por el día siguiente, y los que se debían (la Reserva).
        public int WagesPaid { get; set; }
        public int WagesDue { get; set; }
        /// La basura que hay en los caminos después de esa noche, con la de antes y sin la que recogió el conserje.
        public int LitterOnGround { get; set; }
        /// Basura que cayó ese día por falta de basureros.
        public int LitterDropped { get; set; }
        public int Animals { get; set; }
        public int SickAnimals { get; set; }
        public int Conceptions { get; set; }
        public List<AnimalState> Births { get; } = new List<AnimalState>();
        public bool LeveledUp { get; set; }
        public int Level { get; set; }
        /// Lo que falta para el siguiente nivel, después de dormir.
        public LevelGoal MissingGoals { get; set; }
        public int CoinsAtEnd { get; set; }
    }
}
