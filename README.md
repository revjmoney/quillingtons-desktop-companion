<h1 align="center">Quillington's Desktop Companion</h1>

<p align="center"><b>Traditional writing expertise, delivered to your taskbar.</b><br>
Program No. 2 from the <a href="https://github.com/revjmoney/office-of-useless-software">Office of Useless Software</a>.</p>

<p align="center">
  <a href="https://buymeacoffee.com/revjmoney"><img src="docs/img/buy-me-a-coffee.svg" width="300" alt="Buy me a coffee"></a>
</p>

<p align="center">By Rev. J. Money · <a href="https://jmscnc.com">jmscnc.com</a></p>

<p align="center"><img src="docs/img/desktop.png" alt="Sir Nibsworth on a taskbar, speaking, with ink blots and an inkwell"></p>

## Meet your consultant

**Sir Nibsworth Quillington, Esq.** is a fountain pen. He resides on your taskbar, where he offers unrequested guidance on ink, vellum, ostrich skin and the moral failings of electricity. He does not help.

| Capability | Detail |
|---|---|
| Knowledge transfer | Opens with verified fountain pen history. Accuracy declines with familiarity. |
| Transparency | When he invents something, he drips. |
| Candlelight | Dims your screen to one candle for three minutes. Click him to restore electricity. |
| Save to Scroll | Submits a requisition to an ostrich named Gerald. |
| Blotter | Distributes existing ink more widely. |
| Quiet mode | Four minutes of silence, followed by a letter about it. |
| Ink management | Runs dry after twenty remarks. The inkwell is across the screen. |
| Wellness program | Every few minutes he paces, naps out of boredom, dances a jig or a Russian squat-kick to a wheezy accordion, or does push-ups and sit-ups. Also under Antics in the tray menu. `Quillington.exe /antics` runs them all. |

## Install

64-bit Windows with .NET Framework 4.5 or later, included with Windows 10 and 11. Nothing to download. Build it with the compiler Windows already has:

```powershell
powershell -ExecutionPolicy Bypass -File .\Build.ps1
```

Then run `Quillington.exe`. He appears on the taskbar, with a menu on his tray icon.

## More characters

Right-click the tray icon, then **Characters**:

- Pick any installed character.
- **Install from file** adds a `.companion` character or a `.voice` pack.
- **Find more characters** opens the [characters folder](characters) of this repository.

To make your own, see **[CHARACTERS.md](CHARACTERS.md)**. The [Doorstop](characters/doorstop) is a complete example. He is a wedge.

## What it really does to your PC

*This section is not a joke.*

- **Exit:** **Ctrl+Alt+Q** removes everything at once. So does Dismiss in his menu. Ctrl+Alt+Q is shared with the other programs from the Office of Useless Software: one press closes all of them. If a different program has taken the shortcut, he refuses to start.
- **He cannot see your work.** No keyboard hook, screen capture, clipboard or network access. He knows the time, where the mouse is, how long you have been idle, and whether a full-screen app is in front, in which case he hides and goes silent. "I see you are typing" is an assumption.
- **Quiet hours:** he honors the [Department of Quiet Hours](https://github.com/revjmoney/office-of-useless-software/blob/main/docs/quiet-protocol.md) (Office No. 7). While it says he is quiet, and for two minutes after, he dozes off without a word: no lectures, antics, sounds or letters of his own. Anything you ask of him (picking him up, the menu, a show of antics) still happens, and then he goes back to sleep. He wakes silently. Without Quiet Hours nothing changes.
- **The form's boxes are not read** by anything.
- **Characters are data, never code.** A pack holds pictures and text, a voice pack holds sounds. Packs are read in memory, never unpacked, and checked against strict limits. The program sets the limits on timing and size, and no pack can change the exits. Pictures and sounds are still decoded by Windows, so install packs from people you have some reason to trust.
- **One web address.** "Find more characters" opens this repository in your browser. Nothing in a pack can open anything.
- **Saved data:** `%LOCALAPPDATA%\Quillington` holds your settings and installed packs. An mp3 clip is written to your temp folder while it plays, then deleted.
- **Not included:** autostart, installer, admin rights, telemetry.
- **Removal:** run with `/inkwell` to forget settings, or delete that folder and the program.

## Voices

Each line can have a wav or mp3 clip. Without one he uses Windows speech, if you turn it on, or the scratch of a nib.

## Status

**Pre-release.** The automated tests pass with a simulated desktop and windows off-screen, including attacks on the pack loader. He has not been validated on a real desktop yet.

```powershell
powershell -ExecutionPolicy Bypass -File .\Test.ps1
```

## Support

Ink is not free. Coffee is nearly the same color.

<p align="center">
  <a href="https://buymeacoffee.com/revjmoney"><img src="docs/img/buy-me-a-coffee.svg" width="300" alt="Buy me a coffee"></a>
</p>

For products that do something, visit **[jmscnc.com](https://jmscnc.com)**.

## License

[GPL-3.0](LICENSE). Copyright © 2026 Rev. J. Money, [jmscnc.com](https://jmscnc.com). Community characters carry the license named in their own `character.txt`.
