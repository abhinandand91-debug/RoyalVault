using System;

namespace SlotMathLab
{
    // A value together with how it was obtained
    public sealed class MathResult<T>
    {
        public readonly T Value;
        public readonly Provenance Provenance;

        public MathResult(T value, Provenance provenance)
        {
            Value = value;
            Provenance = provenance ?? throw new ArgumentNullException(nameof(provenance), "Every result needs its provenance.");
        }

        public ResultKind Kind
        {
            get
            {
                return Provenance.Kind;
            }
        }

        public override string ToString()
        {
            return $"{Value} ({Provenance.Kind})";
        }
    }
}
