namespace RescueRanch.Core
{
    // El orden importa: el reloj calcula la estación como (día - 1) / 7 % 4.
    public enum Season
    {
        Spring,
        Summer,
        Autumn,
        Winter
    }
}
