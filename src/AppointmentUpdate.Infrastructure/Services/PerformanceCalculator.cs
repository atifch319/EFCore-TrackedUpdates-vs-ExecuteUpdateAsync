namespace AppointmentUpdate.Infrastructure.Services;

public static class PerformanceCalculator
{
    public static double? SpeedRatio(double trackedElapsed, double setBasedElapsed)
    {
        if (setBasedElapsed <= 0)
        {
            return null;
        }

        return trackedElapsed / setBasedElapsed;
    }

    public static double? PercentReduction(double baseline, double candidate)
    {
        if (baseline <= 0)
        {
            return null;
        }

        return (baseline - candidate) / baseline * 100d;
    }

    public static double Median(IReadOnlyList<double> values)
    {
        if (values.Count == 0)
        {
            throw new ArgumentException("Median requires at least one value.", nameof(values));
        }

        var ordered = values.OrderBy(x => x).ToArray();
        var mid = ordered.Length / 2;
        return ordered.Length % 2 == 0
            ? (ordered[mid - 1] + ordered[mid]) / 2d
            : ordered[mid];
    }

    public static double StdDev(IReadOnlyList<double> values)
    {
        if (values.Count < 2)
        {
            return 0;
        }

        var mean = values.Average();
        var sum = values.Sum(x => (x - mean) * (x - mean));
        return Math.Sqrt(sum / (values.Count - 1));
    }
}
