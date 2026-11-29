Implemented both fixes on `round37` and left them uncommitted. Rime Wake now uses five dark-backed ground marks, each 2 m wide, for the full three-second wake. I also capped repeated crowd-hit flashes and removed Shatterblow’s duplicate frost burst.

The proof runner captures `<id>.png` and `<id>_b.png` at +0.15 s and +0.35 s from the same contact. It checks banner visibility for both frames and prefers contacts with at least three foes.

The original 46-second shot already shows the blue obstruction **before the first Rime Sweep landed**. The new proof logs foreground mesh candidates so Opus can investigate if it recurs.

Player and editor C# compiled with zero errors. Unity rendering and visual verification remain with Opus.

[Fix notes](E:/Projects/Gravemarch/docs/step8a_fix1_notes.md) · [Opus proof commands](E:/Projects/Gravemarch/docs/step8_8a_fix1_commands.md)