# Animation Specifications

Implemented procedurally via coroutines in `ReelController.cs` and `LeverAnimator.cs` for zero GC overhead and exact outcome alignment:

1. **Anticipation Kick (0.08s):** Reel shifts upward by `14 px` with a half-sine ease before accelerating downward.
2. **Scroll & Easing (Base `0.85s` + `0.42s` per reel):**
   - `0%–15%`: Ramp speed from `25%` to `100%` (`1450 px/s`).
   - `15%–65%`: Full-speed continuous wrap scrolling with recycled UI slots.
   - `65%–100%`: Smooth deceleration down to `28%` before snapping target symbol into center slot.
3. **Overshoot Bounce (`0.16s`):** Damped sine wave (`-14 px * (1 - t) * sin(2πt)`) locks the reel with mechanical weight.
4. **Lever Pull (`0.28s`):** Swaps `slot-machine2.png` → `slot-machine3.png` on spin trigger, then springs back.
5. **Win Pulse:** Center winning symbol breathes smoothly between `1.00x` and `1.10x` scale with glowing frame.
