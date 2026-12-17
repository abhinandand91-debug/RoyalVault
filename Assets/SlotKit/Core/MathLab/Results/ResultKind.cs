namespace SlotMathLab
{
    // How far a result can be trusted; later values are less certain, and a combination takes the least certain kind
    public enum ResultKind
    {
        // Exact arithmetic over the whole probability space, with no rounding
        Exact,
        // Derived by formula: may rest on stated modelling assumptions or be rounded (a square root, a long-run average)
        Analytical,
        // Approximated from part of the space (sampling, truncation); carries an error estimate where one is known
        Estimated,
        // Measured from simulated play; carries sampling error
        Simulated,
    }
}
