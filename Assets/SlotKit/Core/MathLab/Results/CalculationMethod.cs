namespace SlotMathLab
{
    // How a figure was obtained, shown beside it in every report
    public enum CalculationMethod
    {
        // Exact fractions from a formula over exact counts, such as linearity or convolution
        ExactAnalytical,
        // Exact fractions from visiting every outcome (or every aggregated symbol state) once
        ExactEnumerated,
        // A formula resting on an approximation or a rounded step
        ApproximateAnalytical,
        // Measured from seeded random play; carries sampling error
        MonteCarloEstimate,
    }

    public static class CalculationMethodText
    {
        public static string Label(CalculationMethod method)
        {
            switch (method)
            {
                case CalculationMethod.ExactAnalytical:
                    return "Exact analytical";
                case CalculationMethod.ExactEnumerated:
                    return "Exact enumerated";
                case CalculationMethod.ApproximateAnalytical:
                    return "Approximate analytical";
                default:
                    return "Monte Carlo estimate";
            }
        }
    }
}
