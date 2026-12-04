# Making a character

A character is a folder of pictures and text. No code. Copy [characters/doorstop](characters/doorstop) and change it.

## character.txt

```
format=1
id=doorstop
name=The Doorstop
author=You
license=GPL-3.0
about=One or two sentences.
drips=no
ink=#18204A
speak_min=600
speak_max=1800
dry_after=0
```

| Key | Meaning |
|---|---|
| `id` | a to z, 0 to 9, `-` and `_`, up to 32 characters. `quillington` is taken. |
| `drips` | `yes` leaves ink blots when dragged or lying |
| `ink` | blot color |
| `speak_min`, `speak_max` | seconds between remarks, 30 to 3600 |
| `dry_after` | remarks before needing the inkwell, 0 for never |

## Pictures

PNG with transparency, 16 to 384 pixels a side, 1 MB each, feet on the bottom edge. Only `idle.png` is required; a missing pose shows `idle`. Standing poses should match `idle` in size. Antic poses may be any size (lying down, for instance): they are centred on his feet.

`idle` `blink` `talk` `walk1` `walk2` `sleep` `dry`

Antics: `nap` (lying down), `jig1` `jig2` (Irish jig), `squat1` `squat2` (Russian dance), `push1` `push2` (push-ups), `sit1` `sit2` (sit-ups). Pacing uses the walk poses.

## lines.txt

Sections in brackets, then `id|text`. Ids are unique across the file. Up to 400 lines of 240 characters.

```
[greet]
greet_01|Hello.
```

| Section | When |
|---|---|
| `greet` | arrives |
| `true`, `false`, `opinion` | remarks. `false` starts rare and reaches half. |
| `late` | 9 PM to 5 AM |
| `click`, `drag` | touched, carried |
| `sleep`, `wake` | five idle minutes, and after |
| `dry`, `refill` | the inkwell |
| `candle`, `blot`, `capped` | menu items |
| `letter` | after four quiet minutes |
| `form`, `clerk` | the requisition form, and its answers in order |
| `pace`, `nap`, `exercise` | antics, as they start |
| `irish`, `russian` | after each dance |

## Voice packs

A folder with `voice.txt` containing `for=<character id>`, and clips named after line ids: `greet_01.wav` or `greet_01.mp3`. Wav must be plain PCM. 2 MB a clip, 40 MB a pack.

## Pack and install

```powershell
powershell -ExecutionPolicy Bypass -File .\Pack.ps1 -Folder .\characters\doorstop
```

Then use Characters, Install from file. A bad pack is declined with the reason.

## Sharing

Open a pull request adding your folder to `characters`. Your own art, words and voice only: no existing characters, no real people's voices without their consent, nothing hateful. Name a license.
