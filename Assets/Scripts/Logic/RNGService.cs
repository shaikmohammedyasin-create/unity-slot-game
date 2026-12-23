using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using SlotGame.Data;

namespace SlotGame.Logic
{
    /// <summary>
    /// Abstraction over the Random Number Generator so unit tests can inject
    /// deterministic mocks or seeded instances without touching gameplay code.
    /// </summary>
    public interface IRNGService
    {
        SymbolData RollSymbol(IReadOnlyList<SymbolData> symbols);
        SymbolData[] RollReels(IReadOnlyList<SymbolData> symbols, int reelCount);
    }

    /// <summary>
    /// Weighted Random Number Generator backed by System.Security.Cryptography.RandomNumberGenerator
    /// (by default) to prevent predictable PRNG patterns and ensure fair, unbiased outcomes.
    /// Supports an optional integer seed constructor for reproducible debugging and automated tests.
    /// </summary>
    public sealed class RNGService : IRNGService
    {
        private readonly System.Random _seededRandom;
        private readonly bool _useCrypto;

        /// <summary>
        /// Production constructor: uses OS-level CSPRNG entropy for unpredictable spins.
        /// </summary>
        public RNGService()
        {
            _useCrypto = true;
            _seededRandom = null;
        }

        /// <summary>
        /// Test/Debug constructor: uses a deterministic seed for reproducible spin sequences.
        /// </summary>
        public RNGService(int seed)
        {
            _useCrypto = false;
            _seededRandom = new System.Random(seed);
        }

        /// <summary>
        /// Selects a single symbol using cumulative weight distribution.
        /// Each symbol's probability equals (symbol.Weight / sumOfAllWeights).
        /// </summary>
        public SymbolData RollSymbol(IReadOnlyList<SymbolData> symbols)
        {
            if (symbols == null || symbols.Count == 0)
            {
                throw new ArgumentException("Symbol list must contain at least one symbol.", nameof(symbols));
            }

            int totalWeight = 0;
            for (int i = 0; i < symbols.Count; i++)
            {
                totalWeight += symbols[i].Weight;
            }

            int roll = NextInt(totalWeight);
            int cumulative = 0;

            for (int i = 0; i < symbols.Count; i++)
            {
                cumulative += symbols[i].Weight;
                if (roll < cumulative)
                {
                    return symbols[i];
                }
            }

            // Defensive fallback (unreachable when totalWeight > 0)
            return symbols[symbols.Count - 1];
        }

        /// <summary>
        /// Independently rolls an outcome for each reel BEFORE animation starts.
        /// Outcome-first architecture guarantees visual reel stops always match calculated payouts.
        /// </summary>
        public SymbolData[] RollReels(IReadOnlyList<SymbolData> symbols, int reelCount)
        {
            if (reelCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(reelCount), "Reel count must be greater than zero.");
            }

            var outcomes = new SymbolData[reelCount];
            for (int i = 0; i < reelCount; i++)
            {
                outcomes[i] = RollSymbol(symbols);
            }

            return outcomes;
        }

        /// <summary>
        /// Returns an unbiased integer in the half-open range [0, maxExclusive).
        /// Uses rejection sampling for cryptographic RNG to eliminate modulo bias.
        /// </summary>
        private int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            }

            if (!_useCrypto)
            {
                return _seededRandom.Next(0, maxExclusive);
            }

            // Rejection sampling guarantees uniform distribution with zero modulo bias.
            uint range = (uint)maxExclusive;
            uint threshold = (uint)((-range) % range);
            byte[] buffer = new byte[4];

            using (var rng = RandomNumberGenerator.Create())
            {
                while (true)
                {
                    rng.GetBytes(buffer);
                    uint value = BitConverter.ToUInt32(buffer, 0);
                    if (value >= threshold)
                    {
                        return (int)(value % range);
                    }
                }
            }
        }
    }
}
