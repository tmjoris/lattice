namespace Lattice.Api.Services;

public static class Rates
{
    /// <summary>Percentage to one decimal place, or null when there is nothing to divide by.</summary>
    public static double? Percent(int part, int whole) =>
        whole <= 0 ? null : Math.Round(100.0 * part / whole, 1, MidpointRounding.AwayFromZero);

    public static double Round(double value, int digits = 2) =>
        Math.Round(value, digits, MidpointRounding.AwayFromZero);
}
