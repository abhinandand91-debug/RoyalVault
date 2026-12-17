using System;
using System.Collections.Generic;
using System.Text;

namespace SlotMathLab
{
    // How a value was obtained: formula, inputs, probability space, assumptions, precision and how far it can be trusted
    public sealed class Provenance
    {
        public readonly string Formula;
        public readonly string Inputs;
        public readonly string ProbabilitySpace;
        public readonly IReadOnlyList<string> Assumptions;
        public readonly string Precision;
        public readonly ResultKind Kind;

        public Provenance(string formula, string inputs, string probabilitySpace, string precision, ResultKind kind, IEnumerable<string> assumptions = null)
        {
            Formula = Required(formula, nameof(formula));
            Inputs = Required(inputs, nameof(inputs));
            ProbabilitySpace = Required(probabilitySpace, nameof(probabilitySpace));
            Precision = Required(precision, nameof(precision));
            Kind = kind;
            Assumptions = Distinct(assumptions);
        }

        // A result computed from other results: it keeps all their assumptions and is no more certain than the least certain
        public static Provenance Combine(string formula, string inputs, string precision, ResultKind minimumKind, IEnumerable<Provenance> sources, IEnumerable<string> extraAssumptions = null, string probabilitySpace = null)
        {
            ResultKind kind = minimumKind;
            var assumptions = new List<string>();
            var spaces = new List<string>();
            if (sources == null)
            {
                throw new ArgumentNullException(nameof(sources), "A combined result needs its sources.");
            }

            foreach (Provenance source in sources)
            {
                if (source.Kind > kind)
                {
                    kind = source.Kind;
                }

                assumptions.AddRange(source.Assumptions);
                if (!spaces.Contains(source.ProbabilitySpace))
                {
                    spaces.Add(source.ProbabilitySpace);
                }
            }

            if (extraAssumptions != null)
            {
                assumptions.AddRange(extraAssumptions);
            }

            string space = probabilitySpace ?? string.Join("; ", spaces);
            return new Provenance(formula, inputs, space, precision, kind, assumptions);
        }

        public override string ToString()
        {
            var text = new StringBuilder();
            text.AppendLine($"Kind: {Kind}");
            text.AppendLine($"Formula: {Formula}");
            text.AppendLine($"Inputs: {Inputs}");
            text.AppendLine($"Probability space: {ProbabilitySpace}");
            text.AppendLine($"Precision: {Precision}");
            foreach (string assumption in Assumptions)
            {
                text.AppendLine($"Assumes: {assumption}");
            }

            return text.ToString();
        }

        private static string Required(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException($"A result's {name} must be described.", name);
            }

            return value;
        }

        private static IReadOnlyList<string> Distinct(IEnumerable<string> assumptions)
        {
            var unique = new List<string>();
            if (assumptions == null)
            {
                return ReadOnly.Copy(unique);
            }

            foreach (string assumption in assumptions)
            {
                if (!string.IsNullOrWhiteSpace(assumption) && !unique.Contains(assumption))
                {
                    unique.Add(assumption);
                }
            }

            return ReadOnly.Copy(unique);
        }
    }
}
