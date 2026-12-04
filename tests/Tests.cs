using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

class FakeShell : IShell {
    public Point Cur = new Point(400, 300); public int Idle; public bool Full, Panic = true, Disposed, Confirmed = true, SpeakOk, ClipOk = true;
    public bool OfficeHeld, Quiet; public int Broadcasts, Held, QuietChecks;
    public bool OfficeQuiet() { QuietChecks++; return Quiet; }
    public bool OfficeHolds() { return OfficeHeld; }
    public void HoldOffice() { Held++; }
    public void BroadcastLeave() { Broadcasts++; }
    public int LeaveMessage { get { return 0xC0DE; } }
    public int Registered, Scratches, Clips, Speeches, Pages; public string Told, Pick; public ContextMenuStrip Menu;
    public Rectangle Area = new Rectangle(0, 0, 1536, 824);
    public Point Cursor { get { return Cur; } }
    public int IdleSeconds { get { return Idle; } }
    public Point FullAsked; public bool FullScreen(Point p) { FullAsked = p; return Full; }
    public Rectangle WorkArea(Point p) { return p.X < 0 ? new Rectangle(-1360, 0, 1360, 728) : Area; }
    public bool RegisterPanic(IntPtr h) { if (Panic) Registered++; return Panic; }
    public void UnregisterPanic(IntPtr h) { Registered--; }
    public void ShowTray(ContextMenuStrip m, Icon i, string t) { Menu = m; }
    public void Scratch(int w) { Scratches++; }
    public bool Clip(byte[] d) { Clips++; return ClipOk; }
    public bool Speak(string t) { Speeches++; return SpeakOk; }
    public void Hush() { }
    public void OpenCommunityPage() { Pages++; }
    public string PickPack() { return Pick; }
    public bool Confirm(string t) { return Confirmed; }
    public void Tell(string t) { Told = t; }
    public void Dispose() { Disposed = true; }
}

static class Tests {
    static int passes, fails; static string dir, doorstop; static DateTime clock;
    static void Ok(bool b, string what) { if (b) passes++; else { fails++; Console.WriteLine("FAIL " + what); } }
    static byte[] Zip(params object[] kv) {
        MemoryStream m = new MemoryStream();
        using (ZipArchive z = new ZipArchive(m, ZipArchiveMode.Create, true))
            for (int i = 0; i < kv.Length; i += 2) {
                byte[] b = kv[i + 1] as byte[] ?? Encoding.UTF8.GetBytes((string)kv[i + 1]);
                using (Stream s = z.CreateEntry((string)kv[i]).Open()) s.Write(b, 0, b.Length);
            }
        return m.ToArray();
    }
    static byte[] Png(int w, int h) { using (Bitmap b = new Bitmap(w, h)) { MemoryStream m = new MemoryStream(); b.Save(m, ImageFormat.Png); return m.ToArray(); } }
    const string Man = "format=1\nid=guest\nname=Guest\n", Lin = "[opinion]\na|hello there\n";
    static string Why(Action a) { try { a(); return null; } catch (PackException e) { return e.Message; } }
    static void Bad(string what, byte[] z) { string w = null; bool other = false; try { w = Why(delegate { Pack.Read(z); }); } catch (Exception) { other = true; } Ok(w != null && !other, "rejects " + what); }
    static byte[] Good(string extra) { return Zip("character.txt", Man + extra, "lines.txt", Lin, "idle.png", Png(64, 64)); }
    static byte[] Huge(byte[] png, int w) { byte[] b = (byte[])png.Clone(); b[16] = (byte)(w >> 24); b[17] = (byte)(w >> 16); b[18] = (byte)(w >> 8); b[19] = (byte)w; return b; }
    static int lib;
    static string NewDir() { return Path.Combine(dir, "d" + (++lib)); }
    static string Save(string n, byte[] b) { string p = Path.Combine(dir, n); File.WriteAllBytes(p, b); return p; }
    class Rig {
        public FakeShell S = new FakeShell(); public string D; public Library L; public App A;
        public Rig(string d) { D = d ?? NewDir(); L = new Library(D, Program.BuiltInPack()); }
        public Rig Go() { A = new App(S, L, D, new Random(5), delegate { return clock; }, true); Ok(A.Start(false), "starts"); return this; }
        public void Run(double sec) { for (double i = 0; i < sec; i += 1) { clock = clock.AddSeconds(1); A.Tick(); } }
        public ToolStripMenuItem Find(string text) { foreach (ToolStripItem i in S.Menu.Items) { if (i.Text.StartsWith(text)) return (ToolStripMenuItem)i; ToolStripMenuItem m = i as ToolStripMenuItem; if (m != null) foreach (ToolStripItem c in m.DropDownItems) if (c.Text.StartsWith(text)) return (ToolStripMenuItem)c; } return null; }
        public void Click(string t) { ToolStripMenuItem i = Find(t); Ok(i != null, "menu has " + t); if (i != null) i.PerformClick(); }
        public void Gone(string what) {
            Ok(A.Ended && S.Registered == 0 && S.Disposed, what + ": ended, key and tray released");
            Ok(A.Pet.IsDisposed && A.Bubble.IsDisposed && A.Night.IsDisposed && A.Well.IsDisposed && A.Blots.Count == 0 && A.Papers.Count == 0, what + ": no window left");
            Application.DoEvents(); Ok(Application.OpenForms.Count == 0, what + ": no open forms");
        }
        public void Leave() { FieldInfo f = typeof(App).GetField("host", BindingFlags.NonPublic | BindingFlags.Instance); Form h = (Form)f.GetValue(A); SendMessage(h.Handle, 0xC0DE, IntPtr.Zero, IntPtr.Zero); }
        public void Panic() { FieldInfo f = typeof(App).GetField("host", BindingFlags.NonPublic | BindingFlags.Instance); Form h = (Form)f.GetValue(A); SendMessage(h.Handle, 0x312, (IntPtr)95, IntPtr.Zero); }
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);

    static void Hostile() {
        Pack p = Pack.Read(Good("")); Ok(p.Id == "guest" && p.Name == "Guest" && p.Of("opinion").Count == 1, "good pack loads");
        foreach (string n in new[] { "../evil.txt", "..\\evil.txt", "/evil.txt", "C:/evil.txt", "sub/evil.txt", "evil.exe", "evil.dll", "evil.ps1", "evil.txt:stream", "EVIL.TXT", ".txt", "evil" })
            Bad("entry " + n.Trim(), Zip("character.txt", Man, "lines.txt", Lin, "idle.png", Png(64, 64), n, "x"));
        Bad("duplicate entry", Zip("character.txt", Man, "lines.txt", Lin, "idle.png", Png(64, 64), "idle.png", Png(64, 64)));
        Bad("zip bomb, one entry", Zip("character.txt", Man, "lines.txt", Lin, "idle.png", Png(64, 64), "b.txt", new byte[60 << 20]));
        List<object> many = new List<object>(); for (int i = 0; i < 65; i++) { many.Add("f" + i + ".txt"); many.Add("x"); } Bad("too many entries", Zip(many.ToArray()));
        many.Clear(); for (int i = 0; i < 20; i++) { many.Add("f" + i + ".txt"); many.Add(new byte[1 << 20]); } Bad("zip bomb, spread out", Zip(many.ToArray()));
        Bad("not a zip", new byte[] { 1, 2, 3 }); Bad("empty file", new byte[0]); byte[] g = Good(""); Bad("truncated zip", Cut(g, g.Length / 2)); Bad("oversized file", new byte[Pack.MaxFile + 1]);
        foreach (string id in new[] { "", "../x", "a b", "A", "con", "nul", "com1", "x.y", new string('a', 33) }) Bad("id '" + id + "'", Zip("character.txt", "format=1\nid=" + id + "\nname=X", "lines.txt", Lin, "idle.png", Png(64, 64)));
        Bad("wrong format", Zip("character.txt", "format=2\nid=a\nname=X", "lines.txt", Lin, "idle.png", Png(64, 64)));
        Bad("missing art", Zip("character.txt", Man, "lines.txt", Lin)); Bad("no lines", Zip("character.txt", Man, "lines.txt", "[opinion]\n", "idle.png", Png(64, 64)));
        Bad("unknown section", Zip("character.txt", Man, "lines.txt", "[run]\na|calc.exe", "idle.png", Png(64, 64)));
        Bad("line before section", Zip("character.txt", Man, "lines.txt", "a|x", "idle.png", Png(64, 64)));
        Bad("repeated line id", Zip("character.txt", Man, "lines.txt", Lin + "a|again", "idle.png", Png(64, 64)));
        Bad("path as line id", Zip("character.txt", Man, "lines.txt", "[opinion]\n../a|x", "idle.png", Png(64, 64)));
        StringBuilder sb = new StringBuilder("[opinion]\n"); for (int i = 0; i < 401; i++) sb.Append("l" + i + "|x\n"); Bad("too many lines", Zip("character.txt", Man, "lines.txt", sb.ToString(), "idle.png", Png(64, 64)));
        Bad("picture too big", Zip("character.txt", Man, "lines.txt", Lin, "idle.png", Png(385, 64))); Bad("picture too small", Zip("character.txt", Man, "lines.txt", Lin, "idle.png", Png(8, 8)));
        Bad("picture claiming 2 billion pixels wide", Zip("character.txt", Man, "lines.txt", Lin, "idle.png", Huge(Png(64, 64), 2000000000)));
        try { Pack y = Pack.Read(Zip("character.txt", Man, "lines.txt", Lin, "idle.png", Huge(Png(64, 64), 128))); Ok(y.Pose("idle").Width <= Pack.MaxSprite && y.Pose("idle").Height <= Pack.MaxSprite, "lying picture stays within limits"); } catch (PackException) { Ok(true, "lying picture rejected"); }
        Bad("fake png", Zip("character.txt", Man, "lines.txt", Lin, "idle.png", new byte[200])); Bad("png with garbage inside", Zip("character.txt", Man, "lines.txt", Lin, "idle.png", Cut(Png(64, 64), 40)));
        Pack x = Pack.Read(Good("speak_min=0\nspeak_max=1\ndry_after=99999\nink=red\n")); Ok(x.SpeakMin == 30 && x.SpeakMax >= 30 && x.DryAfter == 1000, "engine clamps timing");
        x = Pack.Read(Good("speak_min=-5\nspeak_max=abc\n")); Ok(x.SpeakMin == 120 && x.SpeakMax == 360, "bad numbers become defaults");
        x = Pack.Read(Zip("character.txt", Man, "lines.txt", "[opinion]\na|one\u202Etwo\u0007three\n", "idle.png", Png(64, 64))); Ok(x.Of("opinion")[0].Text == "onetwothree", "control and override characters removed");
        x = Pack.Read(Zip("character.txt", Man, "lines.txt", "[opinion]\na|" + new string('w', 900), "idle.png", Png(64, 64))); Ok(x.Of("opinion")[0].Text.Length == Pack.MaxText, "line length capped");
        Random r = new Random(1); int survived = 0;
        for (int i = 0; i < 400; i++) { byte[] f = (byte[])g.Clone(); for (int k = 0; k < 6; k++) f[r.Next(f.Length)] = (byte)r.Next(256); try { Pack.Read(f); survived++; } catch (PackException) { survived++; } catch (Exception e) { Console.WriteLine(e.GetType().Name); } }
        Ok(survived == 400, "400 randomly damaged packs never escape the loader");
    }
    static byte[] Cut(byte[] b, int n) { byte[] o = new byte[n]; Array.Copy(b, o, n); return o; }
    static byte[] Mp3() { byte[] b = new byte[400]; b[0] = 0xFF; b[1] = 0xFB; return b; }
    static void Voices() {
        Voice v = Voice.Read(Zip("voice.txt", "for=quillington\n", "greet_01.wav", Sounds.Scratch(1), "greet_02.mp3", Mp3())); Ok(v.For == "quillington" && v.Clips.Count == 2, "voice loads wav and mp3");
        Ok(Why(delegate { Voice.Read(Zip("voice.txt", "for=a", "x.mp3", Encoding.ASCII.GetBytes("MZ" + new string('x', 400)))); }) != null, "program disguised as mp3 rejected");
        Ok(Why(delegate { Voice.Read(Zip("voice.txt", "for=a", "x.wav", Mp3())); }) != null, "mp3 named wav rejected");
        byte[] odd = Sounds.Scratch(1); odd[20] = 0x55; Ok(Why(delegate { Voice.Read(Zip("voice.txt", "for=a", "x.wav", odd)); }) != null, "wav in an unusual format rejected");
        Ok(Why(delegate { Voice.Read(Zip("voice.txt", "for=../a")); }) != null, "voice path rejected"); Ok(Why(delegate { Voice.Read(Zip("x.mp3", Mp3())); }) != null, "voice without voice.txt rejected");
        Ok(Why(delegate { Voice.Read(Zip("voice.txt", "for=a", "x.wav", new byte[3 << 20])); }) != null, "huge clip rejected");
        Rig g = new Rig(null); g.Go(); string f = Save("q.voice", Zip("voice.txt", "for=quillington\n", "op_01.mp3", Mp3()));
        g.A.InstallFile(f); Ok(g.A.Voice != null, "voice active at once");
        Line has = new Line(); has.Id = "op_01"; has.Text = "x"; Line not = new Line(); not.Id = "op_02"; not.Text = "y";
        int c = g.S.Clips, s = g.S.Scratches; g.A.Say(has); Ok(g.S.Clips == c + 1 && g.S.Scratches == s, "clip plays"); g.A.Say(not); Ok(g.S.Scratches == s + 1, "no clip means scratches");
        g.S.ClipOk = false; g.A.Say(has); Ok(g.S.Scratches == s + 2, "broken clip falls through"); g.A.Set.Speech = true; g.S.SpeakOk = true; g.A.Say(has); Ok(g.S.Speeches == 1 && g.S.Scratches == s + 2, "then Windows speech");
        g.S.SpeakOk = false; g.A.Say(has); Ok(g.S.Scratches == s + 3, "then scratches"); g.A.Set.Mute = true; c = g.S.Clips; g.A.Say(has); Ok(g.S.Clips == c && g.A.Saying == "x", "mute keeps the text"); g.A.End(); g.Gone("voices");
    }
    static void Switching() {
        Rig g = new Rig(null); g.Go(); Ok(g.A.Pack.Id == "quillington", "built in first"); Ok(g.S.Menu.Items.Count > 8, "tray menu built");
        g.S.Pick = doorstop; g.Click("Install from file"); Ok(g.A.Pack.Id == "doorstop", "install switches to it"); Ok(g.Find("Sir Nibsworth") != null && g.Find("The Doorstop").Checked, "both listed, current ticked");
        Ok(g.Find("Dismiss The Doorstop") != null, "dismiss follows the character"); g.Click("Sir Nibsworth"); Ok(g.A.Pack.Id == "quillington", "switch back"); g.Click("The Doorstop"); g.A.End();
        Rig h = new Rig(g.D); h.Go(); Ok(h.A.Pack.Id == "doorstop", "choice remembered"); h.S.Confirmed = false; h.Click("Remove"); Ok(h.A.Pack.Id == "doorstop", "remove asks first");
        h.S.Confirmed = true; h.Click("Remove"); Ok(h.A.Pack.Id == "quillington" && h.L.List().Count == 1, "removed"); h.Click("Find more"); Ok(h.S.Pages == 1, "repo opens");
        h.S.Pick = Save("evil.companion", Zip("character.txt", Man.Replace("guest", "quillington"), "lines.txt", Lin, "idle.png", Png(64, 64))); h.Click("Install from file"); Ok(h.S.Told.StartsWith("Declined") && h.A.Pack.Name.StartsWith("Sir"), "built in cannot be replaced");
        h.S.Pick = Save("junk.companion", new byte[50]); h.Click("Install from file"); Ok(h.S.Told.StartsWith("Declined"), "junk declined"); h.S.Pick = Path.Combine(dir, "missing.companion"); h.Click("Install from file"); Ok(h.S.Told.StartsWith("Declined"), "missing declined"); h.A.End();
        string cd = Path.Combine(h.D, "characters"); Directory.CreateDirectory(cd); File.WriteAllBytes(Path.Combine(cd, "guest.companion"), new byte[9]); File.WriteAllBytes(Path.Combine(cd, "quillington.companion"), Good("")); File.WriteAllBytes(Path.Combine(cd, "other.companion"), Good(""));
        File.WriteAllText(Path.Combine(h.D, "settings.txt"), "character=guest"); Rig k = new Rig(h.D); k.Go(); Ok(k.A.Pack.Name.StartsWith("Sir"), "broken selection falls back"); Ok(k.L.List().Count == 1 && k.L.Problems.Count == 3, "broken, shadowing and misnamed packs skipped"); k.A.End();
        foreach (string s in new[] { "character=../../x", "character=con", "\0\0\0", "", "character=quillington" }) { string d = NewDir(); Directory.CreateDirectory(d); File.WriteAllText(Path.Combine(d, "settings.txt"), s); Rig q = new Rig(d); q.Go(); Ok(q.A.Pack.Id == "quillington", "settings survive"); q.A.End(); }
    }
    static void State(Rig g, int s) {
        switch (s) {
            case 1: g.A.Talk(); break;
            case 2: g.A.ToggleCandle(); Ok(g.A.Night.Visible, "night up"); break;
            case 3: g.A.OpenForm(); break;
            case 4: g.A.Cap(); g.Run(250); Ok(g.A.Papers.Count == 1, "letter arrives"); break;
            case 5: for (int i = 0; i < 30; i++) g.A.Drip(new Point(50 * i, 100)); Ok(g.A.Blots.Count == App.MaxBlots, "blots capped"); g.A.Smear(); break;
            case 6: for (int i = 0; i < 21; i++) g.A.Talk(); Ok(g.A.Dry && g.A.Well.Visible, "runs dry"); break;
            case 7: g.S.Idle = 400; g.A.Tick(); Ok(g.A.Asleep, "sleeps"); break;
            case 8: g.A.Grab(new Point(10, 10)); g.A.DragTo(new Point(100, 100)); break;
            case 9: g.S.Full = true; g.A.Tick(); break;
            case 10: g.A.InstallFile(doorstop); break;
            case 11: g.A.StartAntic("irish"); Ok(g.A.Antic == "irish", "dancing"); break;
        }
    }
    static void Exits() {
        for (int s = 0; s <= 11; s++) {
            Rig g = new Rig(null); g.Go(); State(g, s); g.Panic(); g.Gone("panic in state " + s); g.A.End();
            g = new Rig(null); g.Go(); State(g, s); g.Click("Dismiss"); g.Gone("dismiss in state " + s);
            g = new Rig(null); g.Go(); State(g, s); g.A.Pet.Close(); Application.DoEvents(); g.Gone("close in state " + s);
        }
        Rig h = new Rig(null); h.Go(); Ok(h.A.Holder && h.S.Held == 1, "holds the shared key"); h.Panic(); Ok(h.S.Broadcasts == 1, "tells the other Office programs to leave"); h.Gone("shared quit");
        Rig l = new Rig(null); l.S.Panic = false; l.S.OfficeHeld = true; l.Go(); Ok(!l.A.Holder, "starts as a listener beside another Office program");
        l.Run(3); Ok(!l.A.Holder, "listener waits"); l.S.Panic = true; l.Run(3); Ok(l.A.Holder && l.S.Held == 1, "listener takes over the key when it is free"); l.Panic(); l.Gone("after takeover");
        l = new Rig(null); l.S.Panic = false; l.S.OfficeHeld = true; l.Go(); l.Leave(); l.Gone("leave message from another Office program");
        Rig n = new Rig(null); n.S.Panic = false; n.A = new App(n.S, n.L, n.D, new Random(1), delegate { return clock; }, true); Ok(!n.A.Start(false) && n.A.Pet == null && n.S.Menu == null, "no panic key, no start");
    }
    static void Overlays() {
        Rig g = new Rig(null); g.Go(); Ok(g.A.Night.ClickThrough && g.A.Bubble.ClickThrough && !g.A.Pet.ClickThrough, "overlays click-through"); g.A.Drip(new Point(1, 1)); Ok(g.A.Blots[0].Win.ClickThrough, "blots click-through");
        foreach (Sprite s in new[] { g.A.Pet, g.A.Bubble, g.A.Night, g.A.Well, g.A.Blots[0].Win }) { int ex = GetWindowLong(s.Handle, -20); Ok((ex & 0x08000000) != 0 && (ex & 0x80000) != 0, "never takes focus"); Ok(s == g.A.Pet || s == g.A.Well || (ex & 0x20) != 0, "style is click-through"); }
        g.Run(61); Ok(g.A.Blots.Count == 0 || g.A.Blots[0].Dies > clock, "blots expire"); g.A.ToggleCandle(); g.Run(181); Ok(!g.A.Candle && !g.A.Night.Visible, "candle always ends");
        g.A.ToggleCandle(); g.A.Grab(new Point(5, 5)); g.A.Drop(); Ok(!g.A.Candle, "a click lights the lamps"); g.A.ToggleCandle(); g.S.Full = true; g.A.Tick(); Ok(!g.A.Candle && !g.A.Pet.Visible && g.A.Saying == null, "full screen app: gone and silent");
        int sc = g.S.Scratches; g.Run(800); Ok(g.S.Scratches == sc, "stays silent"); g.S.Full = false; g.A.Tick(); Ok(g.A.Pet.Visible, "comes back");
        for (int i = 0; i < 9; i++) g.A.OpenForm(); Ok(g.A.Papers.Count <= 3, "papers capped"); FormWindow f = null; foreach (Form p in g.A.Papers) f = p as FormWindow ?? f;
        for (int i = 0; i < 7; i++) { f.Submit.PerformClick(); Ok(f.Verdict.Text.StartsWith("Gerald"), "Gerald answers"); } g.A.End(); g.Gone("overlays");
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    static void Places() {
        Rig g = new Rig(null); g.Go(); int sw = g.A.Pack.Pose("idle").Width, sh = g.A.Pack.Pose("idle").Height;
        foreach (Point c in new[] { new Point(-700, 100), new Point(-1400, 900), new Point(5000, 5000), new Point(800, -50), new Point(-9000, 10) }) { g.A.Grab(new Point(60, 60)); g.A.DragTo(c); g.A.Drop(); for (int i = 0; i < 400; i++) { clock = clock.AddMilliseconds(50); g.A.Tick(); } Rectangle w = g.S.WorkArea(new Point(g.A.At.X + sw / 2, g.A.At.Y + sh / 2)); Ok(g.A.At.X >= w.Left && g.A.At.X + sw <= w.Right && g.A.At.Y + sh == w.Bottom, "stands on a visible taskbar after " + c); }
        g.A.Grab(new Point(60, 60)); g.A.DragTo(new Point(1300, 500)); g.A.Drop(); g.A.Tick(); g.S.Area = new Rectangle(0, 0, 800, 560); for (int i = 0; i < 400; i++) { clock = clock.AddMilliseconds(50); g.A.Tick(); } Ok(g.A.At.X + sw <= 800 && g.A.At.Y + sh == 560, "follows a resolution change"); g.A.End();
    }
    static void Talking() {
        Pack p = Pack.Read(Program.BuiltInPack()); foreach (string s in new[] { "true", "false", "opinion", "late", "clerk", "letter" }) Ok(p.Of(s).Count > 0, "has " + s);
        Deck d = new Deck(p, new Random(3)); HashSet<string> seen = new HashSet<string>(); bool rep = false; int n = p.Of("opinion").Count; for (int i = 0; i < n; i++) rep |= !seen.Add(d.Draw("opinion").Id); Ok(!rep, "no repeats until exhausted");
        int lies = 0, first = 0, lates = 0; for (int t = 0; t < 400; t++) { Deck k = new Deck(p, new Random(t)); k.Lecture(false); if (k.LastSection == "false") first++; for (int i = 0; i < 15; i++) k.Lecture(false); k.Lecture(false); if (k.LastSection == "false") lies++; if (k.LastSection == "late") lates++; }
        Ok(first == 0, "opens with the truth"); Ok(lies > 140 && lies < 260, "about half lies later: " + lies); Ok(lates == 0, "late lines only at night");
        Rig g = new Rig(null); clock = new DateTime(2026, 12, 1, 14, 0, 0); g.Go(); int lied = 0, drips = 0; for (int i = 0; i < 20; i++) { int b = g.A.Blots.Count; g.A.Talk(); if (g.A.Deck.LastSection == "false") { lied++; if (g.A.Blots.Count == b + 1) drips++; } else Ok(g.A.Blots.Count == b, "truth does not drip"); foreach (Blot x in g.A.Blots) x.Dies = clock; g.A.Tick(); }
        Ok(lied > 0 && lied == drips, "every lie drips"); g.A.Talk(); Ok(g.A.Dry, "dry after 20"); g.A.Refill(); Ok(!g.A.Dry && !g.A.Well.Visible, "refilled");
        g.A.Cap(); int q = g.S.Scratches; g.Run(238); Ok(g.S.Scratches == q, "capped is quiet"); g.Run(4); Ok(g.A.Papers.Count == 1, "then a letter"); g.A.End();
        g = new Rig(null); g.Go(); q = g.S.Scratches; g.Run(361); Ok(g.S.Scratches > q, "speaks within six minutes"); g.A.End();
    }
    static void Antics() {
        Pack p = Pack.Read(Program.BuiltInPack());
        foreach (string pose in new[] { "nap", "jig1", "jig2", "squat1", "squat2", "push1", "push2", "sit1", "sit2" }) Ok(p.Art.ContainsKey(pose), "has pose " + pose);
        foreach (string s in new[] { "pace", "nap", "irish", "russian", "exercise" }) Ok(p.Of(s).Count > 0, "has lines for " + s);
        byte[] j = Sounds.Accordion(false), r = Sounds.Accordion(true);
        Ok(Voice.IsWav(j) && Voice.IsWav(r), "tunes are plain wav"); Ok(j.Length / 44100.0 > 5.5 && j.Length / 44100.0 < 7.5 && r.Length / 44100.0 > 6.5 && r.Length / 44100.0 < 9.5, "tunes last a few seconds");
        Rig g = new Rig(null); g.Go(); g.Run(10); int c;
        Ok(g.Find("Irish jig") != null && g.Find("Sit-ups") != null, "antics in the menu");
        foreach (string a in App.Antics) {
            c = g.S.Clips; g.Click(a == "pace" ? "Pace" : a == "nap" ? "Nap" : a == "irish" ? "Irish" : a == "russian" ? "Russian" : a == "pushups" ? "Push" : "Sit");
            Ok(g.A.Antic == a, a + " starts"); if (a == "irish" || a == "russian") Ok(g.S.Clips == c + 1, a + " plays music");
            HashSet<string> seen = new HashSet<string>(); int startX = g.A.At.X, far = 0;
            for (int i = 0; i < 900 && g.A.Antic != null; i++) { clock = clock.AddMilliseconds(50); g.A.Tick(); seen.Add(g.A.Drawn.Size.ToString() + g.A.Drawn.Y); far = Math.Max(far, Math.Abs(g.A.At.X - startX));
                Rectangle w = g.S.Area; Ok(g.A.Drawn.Left >= w.Left && g.A.Drawn.Right <= w.Right && g.A.Drawn.Bottom == w.Bottom, a + " drawn on screen, on the floor"); }
            Ok(g.A.Antic == null, a + " ends by itself"); if (a == "pace") Ok(far >= 100, "pacing moves"); else Ok(seen.Count >= 1, a + " drawn");
            g.Run(30);
        }
        g.A.Set.Mute = true; c = g.S.Clips; g.A.StartAntic("russian"); Ok(g.S.Clips == c, "mute silences the music"); g.A.Grab(new Point(5, 5)); Ok(g.A.Antic == null, "picking him up stops it"); g.A.Drop(); g.A.Set.Mute = false;
        g.A.StartAntic("nap"); g.A.Cap(); Ok(g.A.Antic == null, "quiet stops it"); g.Run(250);
        g.A.StartAntic("situps"); g.S.Idle = 400; g.A.Tick(); Ok(g.A.Antic == null && g.A.Asleep, "real sleep stops it"); g.S.Idle = 0; g.A.Tick();
        g.A.StartAntic("pushups"); g.S.Full = true; g.A.Tick(); Ok(g.A.Antic == null, "full screen stops it"); g.A.StartAntic("nap"); Ok(g.A.Antic == null, "none during full screen"); g.S.Full = false; g.A.Tick();
        g.A.StartAntic("cartwheel"); Ok(g.A.Antic == null, "unknown antic ignored");
        int done = g.A.AnticsDone; g.Run(600); Ok(g.A.AnticsDone > done, "does one by himself within ten minutes");
        Ok(g.S.FullAsked.X >= g.A.At.X && g.S.FullAsked.X <= g.A.At.X + 118, "full screen checked where he stands");
        g.A.Grab(new Point(5, 5)); g.A.DragTo(new Point(1500, 800)); g.A.Drop(); g.Run(5); g.A.StartAntic("nap"); g.Run(1); Ok(g.A.Drawn.Right <= g.S.Area.Right, "lying down at the edge stays on screen"); g.A.End(); g.Gone("antics");
        g = new Rig(null); g.Go(); g.A.Demo(); done = g.A.AnticsDone; for (int i = 0; i < 4000 && g.A.AnticsDone < done + 6; i++) { clock = clock.AddMilliseconds(100); g.A.Tick(); } Ok(g.A.AnticsDone == done + 6, "show runs all six"); g.A.End();
        g = new Rig(null); g.Go(); g.A.InstallFile(doorstop); foreach (string a in App.Antics) { g.A.StartAntic(a); g.Run(45); } Ok(g.A.Pack.Id == "doorstop" && g.A.Antic == null, "a pack without antic pictures still works"); g.A.End();
    }
    // The Department of Quiet Hours (Office No. 7).
    static void QuietHours() {
        Rig g = new Rig(null); g.Go(); g.Run(30);
        g.S.Quiet = true; g.Run(30);
        Ok(g.A.Asleep && g.A.QuietSleep && g.A.Saying == null, "quiet: he dozes off");
        Func<int> noise = delegate { return g.S.Clips + g.S.Scratches + g.S.Speeches; };
        int n0 = noise(), done = g.A.AnticsDone, checks = g.S.QuietChecks;
        g.Run(3 * 3600);
        Ok(noise() == n0 && g.A.AnticsDone == done && g.A.Saying == null && g.A.Papers.Count == 0, "quiet: three hours without a word or an antic");
        Ok(g.S.QuietChecks - checks <= 3 * 3600 + 5, "asks at most once a second (" + (g.S.QuietChecks - checks) + ")");
        g.A.StartAntic("pushups"); Ok(g.A.Antic == "pushups" && !g.A.Asleep, "an antic you ask for: he gets up for it");
        g.Run(20); Ok(g.A.Antic == null && g.A.Asleep && g.A.QuietSleep, "then dozes off again");
        g.A.Demo(); int d0 = g.A.AnticsDone; g.Run(600); Ok(g.A.AnticsDone >= d0 + 6, "quiet: the show you ask for still runs (" + (g.A.AnticsDone - d0) + ")");
        g.Run(60); Ok(g.A.Asleep, "asleep again after the show");
        g.A.Cap(); g.Run(300); Ok(g.A.Papers.Count == 0 && g.A.Capped, "quiet: the sealed letter waits");
        g.S.Quiet = false; g.Run((int)App.QuietGrace - 5);
        Ok(g.A.Asleep, "still asleep for 2 minutes after quiet");
        g.A.Capped = false; int n1 = noise(); g.Run(10);
        Ok(!g.A.Asleep && noise() == n1 && g.A.Saying == null, "wakes without a word");
        int talks = noise(); g.Run(1800); Ok(noise() > talks, "talks again later");
        g.A.End(); g.Gone("quiet");

        g = new Rig(null); g.Go(); g.Run(30); g.S.Quiet = true; g.Run(5); g.A.Cap(); g.Run(300);
        g.S.Quiet = false; g.Run((int)App.QuietGrace + 5);
        Ok(g.A.Papers.Count == 1, "the letter comes once quiet is over");
        g.A.End(); g.Gone("letter");
    }

    static void Source(string root) {
        string all = ""; foreach (string f in Directory.GetFiles(Path.Combine(root, "src"), "*.cs")) all += File.ReadAllText(f);
        foreach (string bad in new[] { "SetWindowsHook", "GetAsyncKeyState", "GetKeyState", "GetKeyboardState", "RegisterRawInput", "CopyFromScreen", "BitBlt", "PrintWindow", "Clipboard", "System.Net", "WebClient", "HttpClient", "Assembly.Load", "Registry", "keybd_event", "SendInput" }) Ok(all.IndexOf(bad) < 0, "source never uses " + bad);
        Ok(all.Split(new[] { "Process.Start" }, StringSplitOptions.None).Length == 2 && all.Contains("Process.Start(Community)"), "exactly one thing can be opened");
    }
    static void Shots(string to) {
        Rig g = new Rig(null); g.Go(); using (Bitmap b = new Bitmap(760, 520)) using (Graphics c = Graphics.FromImage(b)) {
            c.Clear(Color.FromArgb(0, 128, 128)); c.FillRectangle(Brushes.Silver, 0, 490, 760, 30); Pack p = g.A.Pack; Line l = new Line(); l.Text = "Electricity is merely lightning with a landlord.";
            using (Bitmap u = Pictures.Bubble(l.Text, p.Name)) c.DrawImage(u, 62, 132 - u.Height); c.DrawImage(p.Pose("talk"), 134, 130, 118, 360); c.DrawImage(p.Pose("dry"), 576, 130, 118, 360);
            using (Bitmap w = Pictures.Inkwell(p.Ink)) c.DrawImage(w, 420, 432, 64, 58); Random r = new Random(4); for (int i = 0; i < 4; i++) using (Bitmap w = Pictures.Blot(r, p.Ink, i == 3)) c.DrawImage(w, 360 + i * 62, 150 + i % 2 * 50, w.Width, w.Height); b.Save(Path.Combine(to, "desktop.png")); }
        FormWindow f = new FormWindow("x", g.A.Pack.Of("clerk")); f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-9000, -9000); f.ShowInTaskbar = false; f.Show(); f.Submit.PerformClick(); using (Bitmap b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(Path.Combine(to, "form.png")); } f.Close();
        PaperWindow w2 = new PaperWindow("A letter, sealed in wax", g.A.Pack.Of("letter")[1].Text, "Break the seal"); w2.StartPosition = FormStartPosition.Manual; w2.Location = new Point(-9000, -9000); w2.ShowInTaskbar = false; w2.Show(); using (Bitmap b = new Bitmap(w2.Width, w2.Height)) { w2.DrawToBitmap(b, new Rectangle(0, 0, w2.Width, w2.Height)); b.Save(Path.Combine(to, "letter.png")); } w2.Close(); g.A.End();
    }
    [STAThread] static int Main(string[] a) {
        doorstop = a[0]; clock = new DateTime(2026, 12, 1, 14, 0, 0); Application.EnableVisualStyles(); Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        dir = Path.Combine(Path.GetTempPath(), "quill_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); string n = doorstop; doorstop = Path.Combine(dir, "doorstop.companion"); File.Copy(n, doorstop);
        try { if (a.Length > 2) { Shots(a[2]); return 0; }
            Action[] all = { Hostile, Voices, Switching, Exits, Overlays, Places, Talking, Antics, QuietHours, delegate { Source(a[1]); } };
            string[] names = { "Hostile", "Voices", "Switching", "Exits", "Overlays", "Places", "Talking", "Antics", "QuietHours", "Source" };
            for (int i = 0; i < all.Length; i++) { try { all[i](); } catch (Exception e) { fails++; Console.WriteLine("FAIL " + names[i] + ": " + e); } Console.WriteLine("ran " + names[i]); }
        } finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        Console.WriteLine(passes + " passed, " + fails + " failed"); return fails == 0 ? 0 : 1;
    }
}
