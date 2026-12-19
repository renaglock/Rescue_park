namespace RescueRanch.Animals
{
    /// Por qué una hembra no puede quedar preñada hoy (lo que muestra la ficha, RF-03).
    public enum BreedingBlock
    {
        None,
        NotAFemaleAdult,
        Pregnant,
        Resting,
        NotSeason,
        NotHappy,
        NoPartner,
        NoSpace
    }
}
