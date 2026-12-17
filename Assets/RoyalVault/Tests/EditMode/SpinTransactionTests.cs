using NUnit.Framework;
using SlotKit;

namespace RoyalVault.Tests
{
    // A spin request either happens completely or changes nothing: the wager is checked and taken before any feature
    // commits state, and a rejected request leaves the wallet, pools, free spins and auto play as they were
    public sealed class SpinTransactionTests
    {
        private const long LineBet = 100;

        // 3 reels of {A, B}, 1 row, 1 line, nothing pays. One jackpot tier (never hit: J is not on the strips) takes 1% of
        // the bet, so each accepted paid spin of 100 adds exactly 1 credit to its pool.
        private static MachineDefinition Machine(long balance)
        {
            return new MachineDefinition
            {
                Name = "Transaction fixture",
                Reels = 3,
                Rows = 1,
                Symbols = new[]
                {
                    new SymbolDefinition("A", SymbolKind.Regular),
                    new SymbolDefinition("B", SymbolKind.Regular),
                    new SymbolDefinition("J", SymbolKind.Jackpot),
                },
                Strips = new[] { new[] { 0, 1 }, new[] { 0, 1 }, new[] { 0, 1 } },
                Paylines = new[] { new[] { 0, 0, 0 } },
                JackpotTiers = new[] { new JackpotTierDefinition("T", 3, 100, 1.0) },
                LineBets = new[] { (int)LineBet },
                StartBalance = balance,
            };
        }

        private sealed class Game
        {
            public GameSession Session;
            public SpinFlow Flow;
            public AutoPlayFeature AutoPlay;
            public int Rejections;
            public string LastRejection;
            public int Contributions;
        }

        private static Game Create(long balance, ISlotFeature extra = null)
        {
            MachineDefinition machine = Machine(balance);
            var session = new GameSession(machine, new MemorySaveStore());
            var random = new SeededRandom(3);
            FeaturePipeline features = StandardFeatures.Create(random);
            if (extra != null)
            {
                features.Add(extra);
            }

            var game = new Game
            {
                Session = session,
                Flow = new SpinFlow(session, new SpinEngine(machine, random), features),
                AutoPlay = features.Get<AutoPlayFeature>(),
            };
            game.Flow.SpinRejected += context => RecordRejection(game, context);
            session.Jackpots.Changed += tier => game.Contributions++;
            return game;
        }

        private static void RecordRejection(Game game, SpinContext context)
        {
            game.Rejections++;
            game.LastRejection = context.Rejection;
        }

        private static bool Play(Game game)
        {
            bool accepted = game.Flow.RequestSpin();
            game.Flow.ReelsStopped();
            game.Flow.PresentationDone();
            return accepted;
        }

        // Sets a spin's cost, as a misbehaving or bet-changing feature might
        private sealed class CostOverride : SlotFeature
        {
            private readonly long cost;

            public CostOverride(long cost)
            {
                this.cost = cost;
            }

            public override int Order
            {
                get
                {
                    return 50;
                }
            }

            public override void OnSpinRequested(SpinContext context)
            {
                if (!context.IsFreeSpin)
                {
                    context.Cost = cost;
                }
            }
        }

        // Rejects every spin after the standard features have looked at it
        private sealed class Refuse : SlotFeature
        {
            public bool Active = true;

            public override int Order
            {
                get
                {
                    return 200;
                }
            }

            public override void OnSpinRequested(SpinContext context)
            {
                if (Active)
                {
                    context.Rejection = "Refused by a test feature.";
                }
            }
        }

        [Test]
        public void InsufficientBalance_ChangesNothing()
        {
            Game game = Create(LineBet - 1);
            game.AutoPlay.Start(5);
            long pool = game.Session.Jackpots.Value(0);
            Assert.That(Play(game), Is.False);
            Assert.That(game.LastRejection, Is.EqualTo("Not enough credits for this bet."));
            Assert.That(game.Session.Wallet.Balance, Is.EqualTo(LineBet - 1));
            Assert.That(game.Session.Jackpots.Value(0), Is.EqualTo(pool));
            Assert.That(game.Contributions, Is.EqualTo(0));
            Assert.That(game.AutoPlay.Remaining, Is.EqualTo(5));
            Assert.That(game.Flow.State, Is.EqualTo(SpinState.Idle));
        }

        [Test]
        public void ZeroOrNegativeWager_IsRejectedAndChangesNothing()
        {
            foreach (long cost in new long[] { 0, -LineBet })
            {
                Game game = Create(10000, new CostOverride(cost));
                game.AutoPlay.Start(3);
                Assert.That(Play(game), Is.False, $"cost {cost}");
                Assert.That(game.LastRejection, Is.EqualTo("This bet is not valid."));
                Assert.That(game.Session.Wallet.Balance, Is.EqualTo(10000));
                Assert.That(game.Contributions, Is.EqualTo(0));
                Assert.That(game.AutoPlay.Remaining, Is.EqualTo(3));
            }
        }

        [Test]
        public void SpinRejectedByAFeature_LeavesFreeSpinsPoolsAndAutoPlayAlone()
        {
            var refuse = new Refuse();
            Game game = Create(10000, refuse);
            game.AutoPlay.Start(4);
            Assert.That(Play(game), Is.False);
            Assert.That(game.Session.Wallet.Balance, Is.EqualTo(10000));
            Assert.That(game.Contributions, Is.EqualTo(0));
            Assert.That(game.AutoPlay.Remaining, Is.EqualTo(4));

            game.Session.FreeSpins.Add(2);
            Assert.That(Play(game), Is.False);
            Assert.That(game.Session.FreeSpins.Remaining, Is.EqualTo(2), "a rejected free spin is not used up");
            Assert.That(game.Rejections, Is.EqualTo(2));
        }

        [Test]
        public void FreeSpin_IsNotChargedFeedsNoPoolAndKeepsAutoPlay()
        {
            Game game = Create(10000);
            game.AutoPlay.Start(3);
            game.Session.FreeSpins.Add(2);
            Assert.That(Play(game), Is.True);
            Assert.That(game.Session.Wallet.Balance, Is.EqualTo(10000));
            Assert.That(game.Session.FreeSpins.Remaining, Is.EqualTo(1));
            Assert.That(game.Contributions, Is.EqualTo(0));
            Assert.That(game.AutoPlay.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void FreeSpin_IsPlayedEvenWithAnEmptyWallet()
        {
            Game game = Create(0);
            game.Session.FreeSpins.Add(1);
            Assert.That(Play(game), Is.True);
            Assert.That(game.Session.FreeSpins.Remaining, Is.EqualTo(0));
            Assert.That(game.Session.Wallet.Balance, Is.EqualTo(0));
        }

        [Test]
        public void PaidSpin_ContributesAndCountsDownExactlyOnce()
        {
            Game game = Create(10000);
            game.AutoPlay.Start(5);
            long pool = game.Session.Jackpots.Value(0);
            Assert.That(Play(game), Is.True);
            Assert.That(game.Session.Wallet.Balance, Is.EqualTo(10000 - LineBet));
            Assert.That(game.Session.Jackpots.Value(0), Is.EqualTo(pool + 1), "1% of 100 credits");
            Assert.That(game.Contributions, Is.EqualTo(1));
            Assert.That(game.AutoPlay.Remaining, Is.EqualTo(4));
        }

        [Test]
        public void RetryAfterRejection_ChargesAndCommitsOnlyOnce()
        {
            var refuse = new Refuse();
            Game game = Create(2 * LineBet, refuse);
            game.AutoPlay.Start(3);
            Assert.That(Play(game), Is.False);
            refuse.Active = false;
            Assert.That(Play(game), Is.True);
            Assert.That(game.Session.Wallet.Balance, Is.EqualTo(LineBet));
            Assert.That(game.Contributions, Is.EqualTo(1));
            Assert.That(game.AutoPlay.Remaining, Is.EqualTo(2));

            refuse.Active = true;
            Assert.That(Play(game), Is.False, "refused again");
            Assert.That(game.Session.Wallet.Balance, Is.EqualTo(LineBet));
            Assert.That(game.Contributions, Is.EqualTo(1));
            Assert.That(game.AutoPlay.Remaining, Is.EqualTo(2));
        }
    }
}
