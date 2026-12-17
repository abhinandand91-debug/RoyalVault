using System;
using System.IO;
using System.Numerics;
using NUnit.Framework;
using SlotMathLab;
using UnityEngine;

namespace RoyalVault.Tests
{
    // Slot Math Lab: exact fractions, counting, checked credits and the engine's independence from Unity and the game
    public sealed class NumericsTests
    {
        [Test]
        public void FractionsAreReducedWithAPositiveDenominator()
        {
            var fraction = new Rational(6, -8);

            Assert.That(fraction.Numerator, Is.EqualTo(new BigInteger(-3)));
            Assert.That(fraction.Denominator, Is.EqualTo(new BigInteger(4)));
            Assert.That(default(Rational), Is.EqualTo(Rational.Zero));
            Assert.That(default(Rational).Denominator, Is.EqualTo(BigInteger.One));
        }

        [Test]
        public void FractionArithmeticIsExact()
        {
            Assert.That(new Rational(1, 10) + new Rational(2, 10), Is.EqualTo(new Rational(3, 10)));
            Assert.That(new Rational(1, 3) + new Rational(1, 6), Is.EqualTo(new Rational(1, 2)));
            Assert.That(new Rational(2, 3) * new Rational(3, 4), Is.EqualTo(new Rational(1, 2)));
            Assert.That(new Rational(1, 2) / new Rational(1, 4), Is.EqualTo((Rational)2));
            Assert.That(new Rational(1, 3) - new Rational(1, 2), Is.EqualTo(new Rational(-1, 6)));
            Assert.That(new Rational(2, 3).Pow(3), Is.EqualTo(new Rational(8, 27)));
            Assert.That(new Rational(1, 3) < new Rational(1, 2), Is.True);
        }

        private static Rational Divide(Rational dividend, Rational divisor)
        {
            return dividend / divisor;
        }

        [Test]
        public void ZeroDenominatorsAndZeroDivisorsAreRejected()
        {
            Assert.Throws<DivideByZeroException>(() => new Rational(1, 0));
            Assert.Throws<DivideByZeroException>(() => Divide(Rational.One, Rational.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => Rational.One.Pow(-1));
        }

        [Test]
        public void HugeAndTinyFractionsConvertToTheNearestDouble()
        {
            var huge = new Rational(BigInteger.Pow(10, 400) + 1, BigInteger.Pow(10, 399));
            var tiny = new Rational(1, BigInteger.Pow(10, 300));
            var third = new Rational(-1, 3);

            Assert.That(huge.ToDouble(), Is.EqualTo(10.0).Within(1e-14));
            Assert.That(tiny.ToDouble() / 1e-300, Is.EqualTo(1.0).Within(1e-14));
            Assert.That(third.ToDouble(), Is.EqualTo(-1.0 / 3.0).Within(1e-16));
            Assert.That(Rational.Zero.ToDouble(), Is.EqualTo(0.0));
        }

        [Test]
        public void CountingMatchesKnownValues()
        {
            Assert.That(Combinatorics.Factorial(0), Is.EqualTo(BigInteger.One));
            Assert.That(Combinatorics.Factorial(5), Is.EqualTo(new BigInteger(120)));
            Assert.That(Combinatorics.Choose(5, 2), Is.EqualTo(new BigInteger(10)));
            Assert.That(Combinatorics.Choose(52, 5), Is.EqualTo(new BigInteger(2598960)));
            Assert.That(Combinatorics.Permutations(5, 2), Is.EqualTo(new BigInteger(20)));
            // the Treasury's 12 urns: 2 eyes, 1 shield, 1 multiplier and 8 credits
            Assert.That(Combinatorics.Multinomial(2, 1, 1, 8), Is.EqualTo(new BigInteger(5940)));
        }

        [Test]
        public void ImpossibleChoicesCountZeroAndNegativeCountsAreRejected()
        {
            Assert.That(Combinatorics.Choose(5, 6), Is.EqualTo(BigInteger.Zero));
            Assert.That(Combinatorics.Choose(5, -1), Is.EqualTo(BigInteger.Zero));
            Assert.That(Combinatorics.Permutations(3, 4), Is.EqualTo(BigInteger.Zero));
            Assert.Throws<MathInputException>(() => Combinatorics.Factorial(-1));
            Assert.Throws<MathInputException>(() => Combinatorics.Choose(-2, 1));
            Assert.Throws<MathInputException>(() => Combinatorics.Multinomial(3, -1));
        }

        [Test]
        public void CountsBeyondSixtyFourBitsStayExact()
        {
            Assert.That(Combinatorics.Choose(100, 50), Is.EqualTo(BigInteger.Parse("100891344545564193334812497256")));
            Assert.That(Combinatorics.Factorial(25), Is.EqualTo(BigInteger.Parse("15511210043330985984000000")));
        }

        [Test]
        public void CreditsThatNoLongerFitThrowInsteadOfWrapping()
        {
            Assert.That(CreditMath.Add(long.MaxValue - 1, 1), Is.EqualTo(long.MaxValue));
            Assert.That(CreditMath.Multiply(3037000499L, 3037000499L), Is.EqualTo(9223372030926249001L));
            Assert.Throws<OverflowException>(() => CreditMath.Add(long.MaxValue, 1));
            Assert.Throws<OverflowException>(() => CreditMath.Multiply(long.MaxValue / 2 + 1, 2));
        }

        [Test]
        public void ResultsMustDescribeHowTheyWereObtained()
        {
            Assert.Throws<ArgumentException>(() => new Provenance("", "inputs", "space", "precision", ResultKind.Exact));
            Assert.Throws<ArgumentNullException>(() => new MathResult<int>(1, null));

            var first = new Provenance("f", "i", "space A", "p", ResultKind.Exact, new[] { "shared", "first" });
            var second = new Provenance("f", "i", "space A", "p", ResultKind.Estimated, new[] { "shared" });
            Provenance combined = Provenance.Combine("g", "i", "p", ResultKind.Exact, new[] { first, second });

            Assert.That(combined.Kind, Is.EqualTo(ResultKind.Estimated));
            Assert.That(combined.Assumptions, Is.EqualTo(new[] { "shared", "first" }));
            Assert.That(combined.ProbabilitySpace, Is.EqualTo("space A"));
        }

        // The analysis engine stays plain C#: no Unity, no Royal Vault and, outside its adapters, no SlotKit engine types
        [Test]
        public void TheEngineDependsOnNothingButItself()
        {
            string root = Path.Combine(Application.dataPath, "SlotKit/Core/MathLab");
            string[] forbidden = { "UnityEngine", "UnityEditor", "RoyalVault", "using SlotKit" };
            foreach (string path in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                if (path.Replace('\\', '/').Contains("/Adapters/"))
                {
                    continue;
                }

                string code = File.ReadAllText(path);
                foreach (string word in forbidden)
                {
                    Assert.That(code.Contains(word), Is.False, $"{Path.GetFileName(path)} mentions {word}");
                }
            }
        }
    }
}
