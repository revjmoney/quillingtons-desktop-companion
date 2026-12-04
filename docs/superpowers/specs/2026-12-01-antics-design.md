# Antics (approved by Rev, 2026-12-01: "Yes, build it")

**Why:** Rev wants Sir Nibsworth to keep himself busy: pace, nap because he is bored, dance a jig to silly accordion music, do push-ups and sit-ups.

**Approaches considered**
- Picked: new drawn frames plus a small antics timer in the engine. Fits how all his art is already made (`tools/draw_quillington.py`).
- Rejected: animated GIFs in packs (new decoder, bigger attack surface); playing a music file (needs a download or a license).

**Design**
- Antics: `pace` (walks a short beat back and forth), `nap` (lies flat 20 to 40 s), `irish` (heel kicks, about 6 s), `russian` (squat kicks, about 6 s), `pushups`, `situps` (about 10 s each).
- One antic every 3 to 8 minutes while he is idle, not talking, capped, dry or asleep. Talking waits until the antic ends. Dragging, quiet, sleep, full-screen apps and switching characters stop it.
- Tray menu gets an "Antics" list to start each one. `Quillington.exe /antics` runs all six in a row (for showing off).
- Accordion tunes are original, synthesized in code (`Sounds.Accordion`), played like a voice clip. Mute silences them.
- New optional poses: `nap`, `jig1`, `jig2`, `squat1`, `squat2`, `push1`, `push2`, `sit1`, `sit2`. Missing poses fall back to `idle`, so other packs keep working. Lying pictures may be up to 384 wide; every picture is drawn anchored to his feet and kept on screen.
- New optional line sections: `pace`, `nap`, `irish`, `russian`, `exercise`. Voiced with the Kokoro George pack.

**Left to the builder:** the exact frames, tunes and lines.
