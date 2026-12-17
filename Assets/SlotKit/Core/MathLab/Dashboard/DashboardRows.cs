using System.Collections.Generic;

namespace SlotMathLab
{
    // Display rows for the dashboard: plain values already computed by the analysis, so a view only lays them out

    // A labelled figure with how certain it is
    public sealed class ValueRow
    {
        public readonly string Label;
        public readonly string Value;
        public readonly ResultKind? Kind;
        public readonly string Note;

        public ValueRow(string label, string value, ResultKind? kind = null, string note = null)
        {
            Label = label;
            Value = value;
            Kind = kind;
            Note = note;
        }
    }

    public sealed class SymbolFrequency
    {
        public readonly string Symbol;
        public readonly int Occurrences;
        // P(a given row shows it) and P(the window shows it at least once)
        public readonly double Probability;
        public readonly double Visible;

        public SymbolFrequency(string symbol, int occurrences, double probability, double visible)
        {
            Symbol = symbol;
            Occurrences = occurrences;
            Probability = probability;
            Visible = visible;
        }
    }

    public sealed class ReelColumn
    {
        public readonly int Reel;
        public readonly IReadOnlyList<string> Sequence;
        public readonly IReadOnlyList<SymbolFrequency> Frequencies;

        public ReelColumn(int reel, IReadOnlyList<string> sequence, IReadOnlyList<SymbolFrequency> frequencies)
        {
            Reel = reel;
            Sequence = ReadOnly.Copy(sequence);
            Frequencies = ReadOnly.Copy(frequencies);
        }
    }

    public sealed class PaytableRow
    {
        public readonly string Symbol;
        public readonly string Role;
        // Pay in line bets by run length, index = length; 0 where the table has none
        public readonly IReadOnlyList<int> Pays;
        // Share of the total bet this symbol returns on the lines, by run length (index = length) and in all
        public readonly IReadOnlyList<double> ContributionByLength;
        public readonly double Contribution;

        public PaytableRow(string symbol, string role, IReadOnlyList<int> pays, IReadOnlyList<double> contributionByLength, double contribution)
        {
            Symbol = symbol;
            Role = role;
            Pays = ReadOnly.Copy(pays);
            ContributionByLength = ReadOnly.Copy(contributionByLength);
            Contribution = contribution;
        }

        public int PayFor(int length)
        {
            return length < Pays.Count ? Pays[length] : 0;
        }
    }

    // One RTP line: a range when lower and upper differ (jackpots) or a sampled interval when the kind is Simulated
    public sealed class RtpRow
    {
        public readonly string Name;
        public readonly string Group;
        public readonly string Method;
        public readonly ResultKind Kind;
        public readonly double Lower;
        public readonly double Upper;
        public readonly bool IsTotal;

        public RtpRow(string name, string group, string method, ResultKind kind, double lower, double upper, bool isTotal = false)
        {
            Name = name;
            Group = group;
            Method = method;
            Kind = kind;
            Lower = lower;
            Upper = upper;
            IsTotal = isTotal;
        }

        public double Middle
        {
            get
            {
                return (Lower + Upper) / 2;
            }
        }
    }

    public readonly struct ChartPoint
    {
        public readonly double X;
        public readonly double Y;

        public ChartPoint(double x, double y)
        {
            X = x;
            Y = y;
        }
    }

    public sealed class ChartSeries
    {
        public readonly string Name;
        public readonly IReadOnlyList<ChartPoint> Points;

        public ChartSeries(string name, IReadOnlyList<ChartPoint> points)
        {
            Name = name;
            Points = ReadOnly.Copy(points);
        }
    }

    public sealed class ChartBar
    {
        public readonly string Label;
        public readonly double Value;

        public ChartBar(string label, double value)
        {
            Label = label;
            Value = value;
        }
    }

    // A titled group of rows, for sections that list several tables
    public sealed class RowGroup
    {
        public readonly string Title;
        public readonly IReadOnlyList<ValueRow> Rows;

        public RowGroup(string title, IReadOnlyList<ValueRow> rows)
        {
            Title = title;
            Rows = ReadOnly.Copy(rows);
        }
    }

    // A run against the exact or analytical figure it estimates
    public sealed class RunRow
    {
        public readonly SimulationRun Run;
        // The figure the run estimates (base-game RTP or RTP without jackpots); NaN when unknown
        public readonly double Expected;
        public readonly string ExpectedName;

        public RunRow(SimulationRun run, double expected, string expectedName)
        {
            Run = run;
            Expected = expected;
            ExpectedName = expectedName;
        }

        // Null when the run has no interval or nothing to compare with
        public bool? ExpectedInsideInterval
        {
            get
            {
                bool finished = Run.Status == SimulationStatus.Completed || Run.Status == SimulationStatus.Restored;
                if (!finished || double.IsNaN(Expected))
                {
                    return null;
                }

                return Expected >= Run.Lower && Expected <= Run.Upper;
            }
        }
    }
}
