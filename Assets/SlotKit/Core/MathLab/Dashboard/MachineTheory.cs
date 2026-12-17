using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlotMathLab
{
    // A machine the dashboard can analyse: its name and the adapters that describe it
    public sealed class MachineEntry
    {
        public readonly string Name;
        public readonly IMachineMathSource Machine;
        public readonly IFeatureRulesSource Features;

        public MachineEntry(string name, IMachineMathSource machine, IFeatureRulesSource features)
        {
            Name = name;
            Machine = machine;
            Features = features;
        }
    }

    public sealed class TheorySettings
    {
        // Full enumeration of base-game spins (exact hit rate and volatility) when it costs at most this many line evaluations
        public readonly long EnumerationLimit;
        public readonly FeatureAnalysisSettings Features;

        public TheorySettings(long enumerationLimit, FeatureAnalysisSettings features)
        {
            EnumerationLimit = enumerationLimit;
            Features = features ?? throw new MathInputException("Feature analysis settings are needed.");
        }

        public static TheorySettings Default()
        {
            return new TheorySettings(20000000, new FeatureAnalysisSettings(100000000, 1000000, 20261217));
        }
    }

    // Everything the analysis can say about a machine without simulating it. Built off the main thread; immutable after.
    public sealed class MachineTheory
    {
        public readonly string Name;
        public readonly MachineModel Model;
        public readonly FeatureRules Rules;
        public readonly IReadOnlyList<ReelAnalysis> Reels;
        public readonly FeatureGameAnalysis Features;
        // Null when the base game is too large to enumerate
        public readonly BaseGameStatistics ExactStatistics;
        public readonly VolatilityProfile ExactVolatility;
        public readonly BigInteger StopCombinations;
        public readonly TimeSpan Duration;
        // Problems that stopped the analysis; empty when it succeeded
        public readonly IReadOnlyList<string> Problems;

        private MachineTheory(string name, MachineModel model, FeatureRules rules, IReadOnlyList<ReelAnalysis> reels, FeatureGameAnalysis features, BaseGameStatistics exactStatistics, VolatilityProfile exactVolatility, BigInteger stopCombinations, TimeSpan duration, IReadOnlyList<string> problems)
        {
            Name = name;
            Model = model;
            Rules = rules;
            Reels = ReadOnly.Copy(reels);
            Features = features;
            ExactStatistics = exactStatistics;
            ExactVolatility = exactVolatility;
            StopCombinations = stopCombinations;
            Duration = duration;
            Problems = ReadOnly.Copy(problems);
        }

        public bool Failed
        {
            get
            {
                return Problems.Count > 0;
            }
        }

        // Never throws for a bad machine: its problems are returned for display instead
        public static MachineTheory Build(MachineEntry entry, TheorySettings settings)
        {
            DateTime started = DateTime.UtcNow;
            try
            {
                MachineModel model = entry.Machine.Describe();
                FeatureRules rules = entry.Features.DescribeFeatures();
                IReadOnlyList<ReelAnalysis> reels = ReelAnalyzer.AnalyzeAll(model);
                FeatureGameAnalysis features = FeatureGameAnalyzer.Analyze(model, rules, settings.Features);
                BaseGameStatistics exact = null;
                VolatilityProfile volatility = null;
                if (FullOutcomeEnumerator.EvaluationCost(model) <= settings.EnumerationLimit)
                {
                    exact = FullOutcomeEnumerator.Run(model, settings.EnumerationLimit);
                    volatility = VolatilityAnalyzer.FromStatistics(model, exact);
                }

                BigInteger combinations = StopEnumerator.CombinationCount(model, FullOutcomeEnumerator.AllReels(model));
                return new MachineTheory(entry.Name, model, rules, reels, features, exact, volatility, combinations, DateTime.UtcNow - started, new string[0]);
            }
            catch (MathInputException error)
            {
                return Failure(entry.Name, error.Problems, started);
            }
            catch (Exception error) when (error is ArgumentException || error is InvalidOperationException || error is IndexOutOfRangeException || error is NullReferenceException || error is OverflowException)
            {
                return Failure(entry.Name, new[] { $"{error.GetType().Name}: {error.Message}" }, started);
            }
        }

        private static MachineTheory Failure(string name, IReadOnlyList<string> problems, DateTime started)
        {
            var list = new List<string>(problems);
            if (list.Count == 0)
            {
                list.Add("The machine could not be analysed.");
            }

            return new MachineTheory(name, null, null, new ReelAnalysis[0], null, null, null, BigInteger.Zero, DateTime.UtcNow - started, list);
        }
    }
}
