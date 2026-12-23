# Prefab Blueprints & Exact Cabinet Coordinates

All coordinates are measured directly from the provided `816 x 624` cabinet sprites in `Assets/UI/Cabinet/`:

- **Cabinet Frame (`slot-machine4.png`):** `816 x 624`, Render Order: Foreground (above reels)
- **Reel Backing (`slot-machine5.png`):** `816 x 624`, Render Order: Background (behind reels)
- **Reel 1 Window (`RectMask2D`):** `x=229..336` (w=`108`, cx=`282.5`), `y=246..455` (h=`210`, cy=`350.5`)
- **Reel 2 Window (`RectMask2D`):** `x=359..466` (w=`108`, cx=`412.5`), `y=246..455` (h=`210`, cy=`350.5`)
- **Reel 3 Window (`RectMask2D`):** `x=489..596` (w=`108`, cx=`542.5`), `y=246..455` (h=`210`, cy=`350.5`)
- **Lever UP (`slot-machine2.png`):** `x=673..764, y=296..565`
- **Lever DOWN (`slot-machine3.png`):** `x=673..764, y=564..623`
- **Symbols (`slot-symbol1..4.png`):** `96 x 96` px, stacked at `110 px` vertical spacing inside each `ReelStrip`
- **Button Sprite Sheets (`slot_machine_buttons-02/03/04.png`):** `256 x 1024`, 4 vertical states (`256 x 256` each: Normal, Hover, Pressed, Disabled)
- **Yes/No Buttons (`Yes_No_Btn.png`):** `990 x 690`, 3 rows (Normal, Hover, Pressed) x 2 cols (YES, NO)
