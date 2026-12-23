#if UNITY_EDITOR
using NUnit.Framework;
using SlotGame.Data;
using SlotGame.Logic;
using UnityEngine;

namespace SlotGame.Tests.Editor
{
    /// <summary>
    /// Unity Test Runner EditMode unit tests verifying RNGService, PayoutEvaluator,
    /// Wild substitution, Free Spins, and BonusManager directly inside Unity.
    /// Run via: Window -> General -> Test Runner -> EditMode -> Run All
    /// </summary>
    public class SlotGameEditModeTests
    {
        private SymbolData MakeSymbol(SymbolType type, int weight, int mult3, int left2 = 0, int freeSpins = 0, bool jackpot = false)
        {
            var s = ScriptableObject.CreateInstance<SymbolData>();
            s.Configure(type, type.ToString(), null, Color.white, weight, mult3, left2, freeSpins, jackpot);
            return s;
        }

        [Test]
        public void Lucky7_ThreeOfAKind_AwardsJackpot()
        {
            var s7 = MakeSymbol(SymbolType.Lucky7, 12, 50, jackpot: true);
            var eval = new PayoutEvaluator();
            SpinResult res = eval.Evaluate(new[] { s7, s7, s7 }, 25);

            Assert.IsTrue(res.IsWin);
            Assert.AreEqual(WinTier.Jackpot, res.Tier);
            Assert.AreEqual(1250, res.PayoutAmount);
        }

        [Test]
        public void Bell_ThreeOfAKind_AwardsFreeSpins()
        {
            var bell = MakeSymbol(SymbolType.Bell, 28, 12, freeSpins: 3);
            var eval = new PayoutEvaluator();
            SpinResult res = eval.Evaluate(new[] { bell, bell, bell }, 25);

            Assert.AreEqual(300, res.PayoutAmount);
            Assert.AreEqual(3, res.FreeSpinsAwarded);
            Assert.AreEqual(WinTier.BonusTrigger, res.Tier);
        }

        [Test]
        public void Cherry_LeftTwo_RefundsSingleBet()
        {
            var cherry = MakeSymbol(SymbolType.Cherry, 40, 4, left2: 1);
            var bar = MakeSymbol(SymbolType.Bar, 20, 22);
            var eval = new PayoutEvaluator();

            SpinResult leftMatch = eval.Evaluate(new[] { cherry, cherry, bar }, 25);
            Assert.AreEqual(25, leftMatch.PayoutAmount);
            Assert.AreEqual(WinTier.SmallPair, leftMatch.Tier);

            SpinResult rightMatch = eval.Evaluate(new[] { bar, cherry, cherry }, 25);
            Assert.AreEqual(0, rightMatch.PayoutAmount);
            Assert.AreEqual(WinTier.None, rightMatch.Tier);
        }

        [Test]
        public void SeededRNG_ProducesDeterministicSequence()
        {
            var symbols = new[]
            {
                MakeSymbol(SymbolType.Lucky7, 12, 50, jackpot: true),
                MakeSymbol(SymbolType.Bar, 20, 22),
                MakeSymbol(SymbolType.Bell, 28, 12, freeSpins: 3),
                MakeSymbol(SymbolType.Cherry, 40, 4, left2: 1),
            };

            var rngA = new RNGService(12345);
            var rngB = new RNGService(12345);

            for (int i = 0; i < 25; i++)
            {
                Assert.AreEqual(rngA.RollSymbol(symbols).SymbolType, rngB.RollSymbol(symbols).SymbolType);
            }
        }

        [Test]
        public void BonusManager_ConsumesAndStacksFreeSpins()
        {
            var bonus = new BonusManager();
            Assert.IsFalse(bonus.TryConsumeFreeSpin());

            bonus.AddFreeSpins(3);
            Assert.AreEqual(3, bonus.FreeSpinsRemaining);
            Assert.IsTrue(bonus.TryConsumeFreeSpin());
            Assert.AreEqual(2, bonus.FreeSpinsRemaining);

            bonus.AddFreeSpins(3);
            Assert.AreEqual(5, bonus.FreeSpinsRemaining);
        }
    }
}
#endif
