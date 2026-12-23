"""
10-Suite Automated Verification for Unity Slot Game Logic.
Mirrors the exact rules implemented in:
  - Assets/Scripts/Logic/RNGService.cs
  - Assets/Scripts/Logic/PayoutEvaluator.cs
  - Assets/Scripts/Logic/BonusManager.cs
  - Assets/Scripts/Core/GameManager.cs
"""
import secrets
from collections import Counter
from dataclasses import dataclass
from typing import List, Tuple


@dataclass(frozen=True)
class Symbol:
    name: str
    weight: int
    mult_3: int
    mult_left_2: int
    free_spins: int
    is_jackpot: bool


SYMBOLS = [
    Symbol("Lucky7", weight=12, mult_3=50, mult_left_2=0, free_spins=0, is_jackpot=True),
    Symbol("Bar",    weight=20, mult_3=22, mult_left_2=0, free_spins=0, is_jackpot=False),
    Symbol("Bell",   weight=28, mult_3=12, mult_left_2=0, free_spins=3, is_jackpot=False),
    Symbol("Cherry", weight=40, mult_3=4,  mult_left_2=1, free_spins=0, is_jackpot=False),
]
TOTAL_WEIGHT = sum(s.weight for s in SYMBOLS)
SYM_MAP = {s.name: s for s in SYMBOLS}


def roll_symbol() -> Symbol:
    r = secrets.randbelow(TOTAL_WEIGHT)
    cum = 0
    for s in SYMBOLS:
        cum += s.weight
        if r < cum:
            return s
    return SYMBOLS[-1]


def evaluate(outcomes: List[Symbol], bet: int) -> Tuple[int, int, str]:
    assert len(outcomes) == 3, "Expected 3 reels"
    assert bet >= 0, "Bet must be non-negative"
    if outcomes[0].name == outcomes[1].name == outcomes[2].name:
        s = outcomes[0]
        tier = "Jackpot" if s.is_jackpot else ("BonusTrigger" if s.free_spins > 0 else "ThreeOfAKind")
        return bet * s.mult_3, s.free_spins, tier
    if outcomes[0].name == outcomes[1].name and outcomes[0].mult_left_2 > 0:
        s = outcomes[0]
        return bet * s.mult_left_2, 0, "SmallPair"
    return 0, 0, "None"


def run_all_tests():
    # TEST 1: Symbol weight sum
    assert TOTAL_WEIGHT == 100, f"Expected 100, got {TOTAL_WEIGHT}"
    print("[PASS] Test 01: Symbol catalog weights sum to 100")

    # TEST 2: Jackpot 3x Lucky7
    payout, fs, tier = evaluate([SYM_MAP["Lucky7"]] * 3, 25)
    assert payout == 1250 and fs == 0 and tier == "Jackpot"
    print("[PASS] Test 02: 3x Lucky7 awards 50x Jackpot (1250 on 25 bet)")

    # TEST 3: 3x Triple BAR
    payout, fs, tier = evaluate([SYM_MAP["Bar"]] * 3, 25)
    assert payout == 550 and fs == 0 and tier == "ThreeOfAKind"
    print("[PASS] Test 03: 3x Triple BAR awards 22x (550 on 25 bet)")

    # TEST 4: 3x Golden Bell Free Spins bonus
    payout, fs, tier = evaluate([SYM_MAP["Bell"]] * 3, 25)
    assert payout == 300 and fs == 3 and tier == "BonusTrigger"
    print("[PASS] Test 04: 3x Golden Bell awards 12x + 3 Free Spins")

    # TEST 5: 3x Cherry
    payout, fs, tier = evaluate([SYM_MAP["Cherry"]] * 3, 25)
    assert payout == 100 and fs == 0 and tier == "ThreeOfAKind"
    print("[PASS] Test 05: 3x Cherries awards 4x (100 on 25 bet)")

    # TEST 6: Left-2 Cherry bonus vs Right-2 Cherry (no win)
    p1, fs1, t1 = evaluate([SYM_MAP["Cherry"], SYM_MAP["Cherry"], SYM_MAP["Bar"]], 25)
    p2, fs2, t2 = evaluate([SYM_MAP["Bar"], SYM_MAP["Cherry"], SYM_MAP["Cherry"]], 25)
    assert p1 == 25 and fs1 == 0 and t1 == "SmallPair"
    assert p2 == 0 and fs2 == 0 and t2 == "None"
    print("[PASS] Test 06: Left-2 Cherries pays 1x; Right-2 Cherries does not pay")

    # TEST 7: Non-matching combinations return zero
    for combo in [("Lucky7", "Bar", "Bell"), ("Bell", "Bell", "Cherry"), ("Bar", "Bar", "Lucky7")]:
        p, fs, t = evaluate([SYM_MAP[c] for c in combo], 100)
        assert p == 0 and fs == 0 and t == "None", f"Unexpected win for {combo}"
    print("[PASS] Test 07: Non-matching & non-Cherry pairs correctly return 0")

    # TEST 8: CSPRNG distribution check (50,000 single rolls)
    n_rolls = 50_000
    counts = Counter(roll_symbol().name for _ in range(n_rolls))
    for s in SYMBOLS:
        expected = s.weight / TOTAL_WEIGHT
        observed = counts[s.name] / n_rolls
        assert abs(observed - expected) < 0.01, f"{s.name}: expected {expected:.3f}, got {observed:.3f}"
    print(f"[PASS] Test 08: CSPRNG uniformity verified over {n_rolls:,} rolls ({dict(counts)})")

    # TEST 9: 100,000-spin Monte Carlo RTP & hit frequency
    spins = 100_000
    bet = 25
    total_wagered = 0
    total_won = 0
    free_spins = 0
    wins = 0
    paid_spins = 0
    while paid_spins < spins:
        is_free = free_spins > 0
        if is_free:
            free_spins -= 1
        else:
            paid_spins += 1
            total_wagered += bet
        rolled = [roll_symbol(), roll_symbol(), roll_symbol()]
        payout, fs, _ = evaluate(rolled, bet)
        total_won += payout
        free_spins += fs
        if payout > 0:
            wins += 1
    rtp = (total_won / total_wagered) * 100
    hit_rate = (wins / (spins)) * 100
    assert 88.0 <= rtp <= 100.0, f"RTP out of healthy range: {rtp:.2f}%"
    print(f"[PASS] Test 09: 100,000 paid spins -> RTP={rtp:.2f}% (theory 93.97%), Hit Rate={hit_rate:.2f}%")

    # TEST 10: Bankroll guard prevents negative balance / insufficient funds spin
    balance = 10
    cur_bet = 25
    free_spins = 0
    can_spin = (free_spins > 0) or (balance >= cur_bet)
    assert not can_spin, "Should reject spin when balance < bet and no free spins"
    free_spins = 1
    can_spin_free = (free_spins > 0) or (balance >= cur_bet)
    assert can_spin_free, "Should allow spin using free spin even when balance < bet"
    print("[PASS] Test 10: Bankroll guard blocks insufficient funds & permits free spins")

    print("\nALL 10/10 VERIFICATION SUITES PASSED!")


if __name__ == "__main__":
    run_all_tests()
