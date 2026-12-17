using System.Collections.Generic;

namespace SlotMathLab
{
    // A band of spin pays in total bets: Lower <= pay < Upper, or Lower < pay when LowerIncluded is false; no Upper
    // means no limit. The no-win tier is the single point pay = 0.
    public sealed class PayoutTier
    {
        public readonly string Name;
        public readonly Rational Lower;
        public readonly bool LowerIncluded;
        public readonly Rational? Upper;

        public PayoutTier(string name, Rational lower, bool lowerIncluded, Rational? upper)
        {
            Name = name;
            Lower = lower;
            LowerIncluded = lowerIncluded;
            Upper = upper;
        }

        public bool IsSinglePoint
        {
            get
            {
                return Upper.HasValue && Upper.Value == Lower;
            }
        }

        public bool Contains(Rational pay)
        {
            if (IsSinglePoint)
            {
                return pay == Lower;
            }

            bool aboveLower = pay > Lower || (LowerIncluded && pay == Lower);
            bool belowUpper = !Upper.HasValue || pay < Upper.Value;
            return aboveLower && belowUpper;
        }

        // The pays the tier covers, such as "10x <= pay < 25x"
        public string RangeText()
        {
            if (IsSinglePoint)
            {
                return $"exactly {Lower}x";
            }

            string lower = LowerIncluded ? $"{Lower}x <=" : $"{Lower}x <";
            if (!Upper.HasValue)
            {
                return $"{lower} pay";
            }

            return $"{lower} pay < {Upper.Value}x";
        }

        public override string ToString()
        {
            return $"{Name} ({RangeText()})";
        }
    }

    // Tiers covering every pay from 0 up, built from ascending thresholds in total bets
    public sealed class PayoutTierSet
    {
        public readonly IReadOnlyList<PayoutTier> Tiers;

        private PayoutTierSet(List<PayoutTier> tiers)
        {
            Tiers = ReadOnly.Copy(tiers);
        }

        // The tiers this tool reports by default. Thresholds are in total bets; the 10x, 25x and 50x edges match the
        // Big, Mega and Epic win celebrations of Royal Vault's machines. They are a reporting convention, not a standard.
        public static PayoutTierSet Default()
        {
            return FromThresholds(
                new[] { "No win", "Below the bet", "1x to 5x", "5x to 10x", "Big (10x to 25x)", "Mega (25x to 50x)", "Epic (50x to 100x)", "100x and over" },
                new Rational[] { 1, 5, 10, 25, 50, 100 });
        }

        // names[0] is pay = 0, names[1] is 0 < pay < thresholds[0], names[i] is thresholds[i-2] <= pay < thresholds[i-1],
        // and the last name has no upper limit
        public static PayoutTierSet FromThresholds(IReadOnlyList<string> names, IReadOnlyList<Rational> thresholds)
        {
            MathInputException.ThrowIfAny(Check(names, thresholds));
            var tiers = new List<PayoutTier>
            {
                new PayoutTier(names[0], Rational.Zero, true, Rational.Zero),
                new PayoutTier(names[1], Rational.Zero, false, thresholds[0]),
            };
            for (int tier = 2; tier < names.Count; tier++)
            {
                Rational? upper = null;
                if (tier - 1 < thresholds.Count)
                {
                    upper = thresholds[tier - 1];
                }

                tiers.Add(new PayoutTier(names[tier], thresholds[tier - 2], true, upper));
            }

            return new PayoutTierSet(tiers);
        }

        // The tier holding a pay; pays below zero belong to none
        public PayoutTier TierOf(Rational pay)
        {
            foreach (PayoutTier tier in Tiers)
            {
                if (tier.Contains(pay))
                {
                    return tier;
                }
            }

            return null;
        }

        private static List<string> Check(IReadOnlyList<string> names, IReadOnlyList<Rational> thresholds)
        {
            var problems = new List<string>();
            if (names == null || thresholds == null || thresholds.Count == 0)
            {
                problems.Add("Payout tiers need names and at least one threshold.");
                return problems;
            }

            if (names.Count != thresholds.Count + 2)
            {
                problems.Add($"{thresholds.Count} thresholds make {thresholds.Count + 2} tiers (with no win), but {names.Count} names were given.");
            }

            for (int index = 0; index < thresholds.Count; index++)
            {
                bool positive = thresholds[index].Sign > 0;
                bool ascending = index == 0 || thresholds[index] > thresholds[index - 1];
                if (!positive || !ascending)
                {
                    problems.Add($"Threshold {thresholds[index]} must be above zero and above the one before it.");
                }
            }

            return problems;
        }
    }
}
