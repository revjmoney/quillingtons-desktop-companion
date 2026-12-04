using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

// Deals every line once before repeating. True facts lead, inventions take over.
public class Deck {
    readonly Random r; readonly Dictionary<string, List<Line>> left = new Dictionary<string, List<Line>>(); readonly Pack p;
    public int Spoken;
    public Deck(Pack pack, Random rnd) { p = pack; r = rnd; }
    public Line Draw(string section) {
        List<Line> l;
        if (!left.TryGetValue(section, out l) || l.Count == 0) { l = new List<Line>(p.Of(section)); left[section] = l; }
        if (l.Count == 0) return null;
        int i = r.Next(l.Count); Line x = l[i]; l.RemoveAt(i); return x;
    }
    public Line Lecture(bool late) {
        double lies = Math.Min(0.5, Spoken * 0.05);
        string s = late && r.Next(4) == 0 ? "late" : r.NextDouble() < lies ? "false" : r.Next(2) == 0 ? "true" : "opinion";
        Spoken++;
        foreach (string t in new[] { s, "opinion", "true", "false", "late" }) { Line l = Draw(t); if (l != null) { LastSection = t; return l; } }
        return null;
    }
    public string LastSection = "";
}

public class Settings {
    public string Character = Pack.BuiltIn; public bool Mute, Speech;
    public static Settings Load(string path) {
        Settings s = new Settings();
        try {
            foreach (string l in File.ReadAllLines(path)) {
                if (l.StartsWith("character=") && Text.IsId(l.Substring(10))) s.Character = l.Substring(10);
                if (l == "mute=1") s.Mute = true;
                if (l == "speech=1") s.Speech = true;
            }
        } catch (Exception) { }
        return s;
    }
    public void Save(string path) {
        try { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllLines(path, new[] { "character=" + Character, "mute=" + (Mute ? 1 : 0), "speech=" + (Speech ? 1 : 0) }); } catch (Exception) { }
    }
}

public class App {
    public readonly IShell Shell; public readonly Library Lib; public readonly Settings Set; public Pack Pack; public Voice Voice; public Deck Deck;
    public readonly List<Blot> Blots = new List<Blot>(); public readonly List<Form> Papers = new List<Form>();
    public Sprite Pet, Bubble, Night, Well; public ContextMenuStrip Menu;
    public bool Ended, Capped, Asleep, Candle, Dry, HideBubble = true, Holder; DateTime lastRetry;
    public string Saying; public Point At; public DateTime NextTalk, BubbleEnds, CapEnds, CandleEnds;
    public event Action OnEnd;
    readonly Func<DateTime> now; readonly Random rnd; readonly string setPath; readonly Host host; readonly bool offscreen;
    Bitmap bubblePic, nightPic, wellPic; Point wellAt; int target, sinceRefill, step; bool dragging, moved; Point grab, lastDrip;
    string drawn = ""; Timer timer; bool ending; Icon icon;
    public const int MaxBlots = 12;
    // Antics: things he does by himself when left alone.
    public static readonly string[] Antics = { "pace", "nap", "irish", "russian", "pushups", "situps" };
    public string Antic; public DateTime AnticEnds, NextAntic; public int AnticsDone; public Rectangle Drawn;
    DateTime anticStart; int paceLegs, paceA, paceB; readonly Queue<string> demo = new Queue<string>();

    public App(IShell shell, Library lib, string dir, Random r, Func<DateTime> clock, bool off) {
        Shell = shell; Lib = lib; rnd = r; now = clock; offscreen = off; setPath = Path.Combine(dir, "settings.txt");
        Set = Settings.Load(setPath); host = new Host(this);
    }
    public bool Start(bool ticking) {
        // The first Office program holds Ctrl+Alt+Q. Later ones listen for its leave message. Anything else holding it: no start.
        if (Shell.RegisterPanic(host.Handle)) { Holder = true; Shell.HoldOffice(); }
        else if (!Shell.OfficeHolds()) { host.Dispose(); Ended = true; return false; }
        lastRetry = now();
        Pet = new Sprite(false); Bubble = new Sprite(true); Night = new Sprite(true); Well = new Sprite(false);
        Pet.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Grab(e.Location); };
        Pet.MouseMove += delegate { if (dragging) DragTo(Shell.Cursor); };
        Pet.MouseUp += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Drop(); };
        Pet.FormClosing += Guard; Bubble.FormClosing += Guard; Night.FormClosing += Guard; Well.FormClosing += Guard;
        Well.MouseClick += delegate { Refill(); };
        Choose(Set.Character, false);
        Rectangle w = Shell.WorkArea(Shell.Cursor); At = new Point(w.Right - 260, w.Bottom - Size.Height); target = At.X;
        Pet.Show(); Paint();
        Say(Deck.Draw("greet"));
        if (ticking) { timer = new Timer(); timer.Interval = 50; timer.Tick += delegate { Tick(); }; timer.Start(); }
        return true;
    }
    // Alt+F4 on any piece of him is a dismissal, not a half-closed program.
    void Guard(object s, FormClosingEventArgs e) { if (!ending) { e.Cancel = true; host.BeginInvoke((Action)End); } }
    Size Size { get { return Pack.Pose("idle").Size; } }
    bool Full { get { return Shell.FullScreen(new Point(At.X + Size.Width / 2, At.Y + Size.Height / 2)); } }

    public void Choose(string id, bool greet) {
        Pack = Lib.Open(id); Voice = Lib.OpenVoice(Pack.Id); Deck = new Deck(Pack, rnd);
        Antic = null; demo.Clear(); ScheduleAntic(); Capped = Asleep = Dry = false; sinceRefill = 0; LightLamps(); Silence(); ClearBlots(); HideWell(); ClosePapers(); drawn = "";
        Set.Character = Pack.Id; BuildMenu(); Schedule();
        if (greet) { Set.Save(setPath); Settle(); Paint(); Say(Deck.Draw("greet")); }
    }
    void Schedule() { NextTalk = now().AddSeconds(rnd.Next(Pack.SpeakMin, Pack.SpeakMax + 1)); }

    ToolStripMenuItem Item(string text, Action a) {
        ToolStripMenuItem i = new ToolStripMenuItem(text.Replace("&", "&&")); i.Click += delegate { if (!Ended) a(); }; return i;
    }
    void BuildMenu() {
        ContextMenuStrip m = new ContextMenuStrip();
        ToolStripMenuItem chars = new ToolStripMenuItem("Characters");
        foreach (KeyValuePair<string, string> k in Lib.List()) {
            string id = k.Key; ToolStripMenuItem i = Item(k.Value, delegate { Choose(id, true); });
            i.Name = "char_" + id; i.Checked = id == Pack.Id; chars.DropDownItems.Add(i);
        }
        if (Lib.Problems.Count > 0) { ToolStripMenuItem bad = new ToolStripMenuItem(Lib.Problems.Count + " unreadable, skipped"); bad.Enabled = false; chars.DropDownItems.Add(bad); }
        chars.DropDownItems.Add(new ToolStripSeparator());
        chars.DropDownItems.Add(Item("Install from file...", Install));
        chars.DropDownItems.Add(Item("Find more characters (GitHub)", delegate { Shell.OpenCommunityPage(); }));
        if (Pack.Id != Pack.BuiltIn) chars.DropDownItems.Add(Item("Remove " + Pack.Name, RemoveCurrent));
        m.Items.Add(chars); m.Items.Add(new ToolStripSeparator());
        m.Items.Add(Item("Say something", delegate { Talk(); }));
        m.Items.Add(Item("Candlelight", ToggleCandle));
        m.Items.Add(Item("Save to scroll", OpenForm));
        m.Items.Add(Item("Offer the blotter", Smear));
        m.Items.Add(Item("Ask for quiet (4 minutes)", Cap));
        ToolStripMenuItem antics = new ToolStripMenuItem("Antics");
        string[] names = { "Pace about", "Nap (bored)", "Irish jig", "Russian dance", "Push-ups", "Sit-ups" };
        for (int i = 0; i < Antics.Length; i++) { string a = Antics[i]; antics.DropDownItems.Add(Item(names[i], delegate { StartAntic(a); })); }
        m.Items.Add(antics);
        m.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem mute = Item("Mute", delegate { Set.Mute = !Set.Mute; if (Set.Mute) Shell.Hush(); Set.Save(setPath); BuildMenu(); }); mute.Checked = Set.Mute; m.Items.Add(mute);
        ToolStripMenuItem sp = Item("Use Windows speech", delegate { Set.Speech = !Set.Speech; Set.Save(setPath); BuildMenu(); }); sp.Checked = Set.Speech; m.Items.Add(sp);
        m.Items.Add(Item("About " + Pack.Name, delegate { Paper(Pack.Name, Pack.About + "\r\n\r\nBy " + Pack.Author + "\r\nLicense: " + Pack.License, "Very well"); }));
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add(Item("Dismiss " + Pack.Name + "  (Ctrl+Alt+Q)", End));
        Menu = m;   // an old menu may still be on screen, so it is left for the collector
        if (Pet != null) Pet.ContextMenuStrip = m;
        Icon old = icon; icon = MakeIcon(); Shell.ShowTray(m, icon, Pack.Name);
        if (old != null) { IntPtr h = old.Handle; old.Dispose(); DestroyIcon(h); }
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    Icon MakeIcon() {
        if (Pack.Id == "quillington") return OfficeIcon.Tray(false, null);   // Nibsworth himself: the pen. Other characters: their own picture.
        using (Bitmap b = new Bitmap(32, 32)) {
            Bitmap p = Pack.Pose("idle"); double s = Math.Min(32.0 / p.Width, 32.0 / p.Height); int w = Math.Max(1, (int)(p.Width * s)), h = Math.Max(1, (int)(p.Height * s));
            using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(p, (32 - w) / 2, (32 - h) / 2, w, h); }
            return Icon.FromHandle(b.GetHicon());
        }
    }
    void Install() { string f = Shell.PickPack(); if (f != null) InstallFile(f); }
    public void InstallFile(string f) {
        try {
            string id = Lib.Install(f);
            if (f.EndsWith(".voice", StringComparison.OrdinalIgnoreCase)) { Voice = Lib.OpenVoice(Pack.Id); Shell.Tell("Voice installed."); }
            else Choose(id, true);
        } catch (PackException e) { Shell.Tell("Declined. " + e.Message); }
        catch (Exception) { Shell.Tell("Declined. The file could not be read or stored."); }
    }
    void RemoveCurrent() {
        if (!Shell.Confirm("Remove " + Pack.Name + " and any installed voice? The files will be deleted.")) return;
        try { Lib.Remove(Pack.Id); Choose(Pack.BuiltIn, true); } catch (Exception) { Shell.Tell("It would not leave."); }
    }

    public void Say(Line l) {
        if (Ended || l == null || Full) return;
        Saying = l.Text;
        if (bubblePic != null) bubblePic.Dispose();
        bubblePic = Pictures.Bubble(l.Text, Pack.Name);
        BubbleEnds = now().AddSeconds(3 + l.Text.Length * 0.06); HideBubble = false;
        Bubble.Show(); PlaceBubble();
        if (Set.Mute) return;
        byte[] clip;
        if (Voice != null && Voice.Clips.TryGetValue(l.Id, out clip) && Shell.Clip(clip)) return;
        if (Set.Speech && Shell.Speak(l.Text)) return;
        Shell.Scratch(l.Text.Split(' ').Length);
    }
    public void Silence() { Saying = null; HideBubble = true; if (Bubble != null) Bubble.Hide(); Shell.Hush(); }
    public void Talk() {
        if (Capped || Antic != null) return;
        Schedule();
        if (Dry) { Say(Deck.Draw("dry")); return; }
        if (Pack.DryAfter > 0 && sinceRefill >= Pack.DryAfter) { Dry = true; ShowWell(); Say(Deck.Draw("dry")); return; }
        int h = now().Hour; Line l = Deck.Lecture(h >= 21 || h < 5); sinceRefill++;
        Say(l);
        if (Deck.LastSection == "false") Drip(new Point(At.X + Size.Width / 2, At.Y + Size.Height - 40));   // the tell
    }
    public void Tick() {
        if (Ended) return;
        DateTime t = now(); bool full = Full;
        if (!Holder && (t - lastRetry).TotalSeconds >= 5) { lastRetry = t; if (Shell.RegisterPanic(host.Handle)) { Holder = true; Shell.HoldOffice(); } }
        if (full && Antic != null) StopAntic(false);
        if (full) { if (Saying != null) Silence(); if (Pet.Visible) Pet.Hide(); if (Candle) LightLamps(); foreach (Blot b in Blots) b.Win.Hide(); Well.Hide(); }
        else if (!Pet.Visible) { Pet.Show(); drawn = ""; if (Dry) ShowWell(); }
        if (Saying != null && t >= BubbleEnds) { Saying = null; HideBubble = true; Bubble.Hide(); }
        for (int i = Blots.Count - 1; i >= 0; i--) if (t >= Blots[i].Dies) { Kill(Blots[i]); Blots.RemoveAt(i); }
            else if (!full) Fade(Blots[i], t);
        if (Candle && t >= CandleEnds) LightLamps();
        if (Candle) MoveNight(t);
        bool hush = Hushed(t);
        if (Capped && t >= CapEnds && !hush) { Capped = false; Line l = Deck.Draw("letter"); if (l != null && !full) Paper("A letter, sealed in wax", l.Text, "Break the seal"); Schedule(); }
        if (full) return;
        bool idle = Shell.IdleSeconds >= 300;
        // Quiet hours: he dozes off without a word, and gets up only for something you ask of him.
        bool sleepy = idle || (hush && Antic == null && Saying == null && !dragging);
        if (Asleep && hush) QuietSleep = true;
        if (sleepy && !Asleep) { Asleep = true; QuietSleep = hush; if (Antic != null) StopAntic(false); if (!Capped && !hush) Say(Deck.Draw("sleep")); }
        else if (!sleepy && Asleep) { Asleep = false; bool q = QuietSleep; QuietSleep = false; if (!Capped && !q) Say(Deck.Draw("wake")); Schedule(); if (q) ScheduleAntic(); }
        if (Antic != null && t >= AnticEnds) StopAntic(true);
        if (Antic == null && (!Asleep || (QuietSleep && demo.Count > 0)) && !Capped && !Dry && !dragging && Saying == null && t >= NextAntic && (!hush || demo.Count > 0))
            StartAntic(demo.Count > 0 ? demo.Dequeue() : Antics[rnd.Next(Antics.Length)]);
        if (!Asleep && !Capped && Antic == null && t >= NextTalk && !hush) Talk();
        if (!dragging) Settle();
        Paint();
    }
    void Settle() {
        Rectangle w = Shell.WorkArea(new Point(At.X + Size.Width / 2, At.Y + Size.Height / 2)); int floor = w.Bottom - Size.Height;
        if (At.Y < floor) At.Y = Math.Min(floor, At.Y + 24); else At.Y = floor;
        int max = Math.Max(w.Left, w.Right - Size.Width);
        target = Math.Max(w.Left, Math.Min(max, target));
        At.X = Math.Max(w.Left, Math.Min(max, At.X));   // the screen may have changed under him
        if (Antic == "pace") {
            paceA = Math.Max(w.Left, Math.Min(max, paceA)); paceB = Math.Max(w.Left, Math.Min(max, paceB));
            if (Math.Abs(target - At.X) <= 2) { At.X = target; if (--paceLegs <= 0) StopAntic(true); else target = target == paceA ? paceB : paceA; }
            else { At.X += target > At.X ? 2 : -2; step++; }
            return;
        }
        if (Asleep || Saying != null || Capped || Antic != null) return;
        if (Math.Abs(target - At.X) <= 2) { At.X = target; if (rnd.Next(240) == 0) target = rnd.Next(w.Left, max + 1); }
        else At.X += target > At.X ? 2 : -2;
        step++;
    }
    string PoseNow() {
        if (Asleep) return "sleep";
        if (Dry) return "dry";
        if (Antic != null) {
            int ms = (int)(now() - anticStart).TotalMilliseconds;
            switch (Antic) {
                case "pace": return step / 5 % 2 == 0 ? "walk1" : "walk2";
                case "nap": return "nap";
                case "irish": return ms / 190 % 2 == 0 ? "jig1" : "jig2";
                case "russian": return ms / 240 % 2 == 0 ? "squat1" : "squat2";
                case "pushups": return ms / 700 % 2 == 0 ? "push1" : "push2";
                default: return ms / 900 % 2 == 0 ? "sit1" : "sit2";
            }
        }
        if (Saying != null) return (now().Millisecond / 250) % 2 == 0 ? "talk" : "idle";
        if (Math.Abs(target - At.X) > 2 && !Capped) return step / 5 % 2 == 0 ? "walk1" : "walk2";
        return now().Second % 5 == 0 && now().Millisecond < 180 ? "blink" : "idle";
    }
    Point Screenish(Point p) { return offscreen ? new Point(p.X - 20000, p.Y - 20000) : p; }
    void Paint() {
        string pose = PoseNow(), key = pose + At.X + "," + At.Y;
        if (key == drawn) return;
        drawn = key; Bitmap b = Pack.Pose(pose);
        Rectangle w = Shell.WorkArea(new Point(At.X + Size.Width / 2, At.Y + Size.Height / 2));
        int x = At.X + Size.Width / 2 - b.Width / 2; x = Math.Max(w.Left, Math.Min(Math.Max(w.Left, w.Right - b.Width), x));
        Drawn = new Rectangle(x, At.Y + Size.Height - b.Height, b.Width, b.Height);
        Pet.Draw(b, Screenish(Drawn.Location), 255); PlaceBubble();
    }
    void PlaceBubble() {
        if (HideBubble || bubblePic == null) return;
        Rectangle w = Shell.WorkArea(At);
        Rectangle me = Drawn.Width > 0 ? Drawn : new Rectangle(At, Size);
        int x = Math.Max(w.Left, Math.Min(w.Right - bubblePic.Width, me.X + me.Width / 2 - bubblePic.Width / 2));
        Bubble.Draw(bubblePic, Screenish(new Point(x, Math.Max(w.Top, me.Y - bubblePic.Height))), 255);
    }

    public void Grab(Point inside) { if (Antic != null) StopAntic(false); dragging = true; moved = false; grab = inside; lastDrip = At; }
    public void DragTo(Point cursor) {
        Point p = new Point(cursor.X - grab.X, cursor.Y - grab.Y);
        if (!moved && Math.Abs(p.X - At.X) + Math.Abs(p.Y - At.Y) < 6) return;
        moved = true; At = p;
        if (Math.Abs(At.X - lastDrip.X) + Math.Abs(At.Y - lastDrip.Y) > 130) { lastDrip = At; Drip(new Point(At.X + Size.Width / 2, At.Y + Size.Height)); }
        Paint();
    }
    public void Drop() {
        if (!dragging) return;
        dragging = false; target = At.X;
        if (Candle && !moved) { LightLamps(); return; }
        if (!Capped) Say(Deck.Draw(moved ? "drag" : "click"));
    }
    public void Drip(Point at) {
        if (!Pack.Drips || Full) return;
        if (Blots.Count >= MaxBlots) { Kill(Blots[0]); Blots.RemoveAt(0); }
        Blot b = new Blot(); b.Win = new Sprite(true); b.At = new Point(at.X - 22, at.Y - 22); b.Pic = Pictures.Blot(rnd, Pack.Ink, false);
        b.Dies = now().AddSeconds(60); Blots.Add(b); b.Win.Show(); Fade(b, now());
    }
    void Fade(Blot b, DateTime t) {
        int a = (int)Math.Max(0, Math.Min(255, (b.Dies - t).TotalSeconds * 25));
        if (a == b.Shown && b.Win.Visible) return;
        b.Shown = a; if (!b.Win.Visible) b.Win.Show();
        b.Win.Draw(b.Pic, Screenish(b.At), (byte)a);
    }
    void Kill(Blot b) { b.Win.Close(); b.Win.Dispose(); b.Pic.Dispose(); }
    void ClearBlots() { foreach (Blot b in Blots) Kill(b); Blots.Clear(); }
    public void Smear() {
        foreach (Blot b in Blots) { b.Pic.Dispose(); b.Pic = Pictures.Blot(rnd, Pack.Ink, true); b.Shown = -1; Fade(b, now()); }
        Say(Deck.Draw("blot"));
    }
    void ShowWell() {
        Rectangle w = Shell.WorkArea(At);
        wellAt = new Point(At.X < w.Left + w.Width / 2 ? w.Right - 90 : w.Left + 26, w.Bottom - 58);
        if (wellPic != null) wellPic.Dispose();
        wellPic = Pictures.Inkwell(Pack.Ink); Well.Show(); Well.Draw(wellPic, Screenish(wellAt), 255);
    }
    void HideWell() { if (Well != null) Well.Hide(); }
    public void Refill() { Dry = false; sinceRefill = 0; HideWell(); Schedule(); Say(Deck.Draw("refill")); }
    public void ToggleCandle() {
        if (Candle) { LightLamps(); return; }
        if (Full) return;
        Candle = true; CandleEnds = now().AddMinutes(3);
        nightPic = Pictures.Night(Shell.WorkArea(Shell.Cursor).Size); Night.Show(); MoveNight(now());
        Pet.BringToFront(); Bubble.BringToFront(); Say(Deck.Draw("candle"));
    }
    void MoveNight(DateTime t) {
        Point c = Shell.Cursor; double s = t.TimeOfDay.TotalSeconds;
        byte a = (byte)(236 + 12 * Math.Sin(s * 1.9));   // about one slow breath every three seconds
        Night.Draw(nightPic, Screenish(new Point(c.X - nightPic.Width / 2, c.Y - nightPic.Height / 2)), a);
    }
    public void LightLamps() { Candle = false; if (Night != null) Night.Hide(); if (nightPic != null) { nightPic.Dispose(); nightPic = null; } }
    public void Cap() { if (Antic != null) StopAntic(false); Say(Deck.Draw("capped")); Capped = true; CapEnds = now().AddMinutes(4); }
    void Show(Form f) {
        if (Papers.Count >= 3) { Form o = Papers[0]; o.Close(); }
        if (offscreen) { f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-9000, -9000); f.ShowInTaskbar = false; }
        Papers.Add(f); f.FormClosed += delegate { Papers.Remove(f); f.Dispose(); }; f.Show();
    }
    public void Paper(string title, string body, string button) { Show(new PaperWindow(title, body, button)); }
    public void OpenForm() { Show(new FormWindow(Pack.Name, Pack.Of("clerk"))); Say(Deck.Draw("form")); }
    void ClosePapers() { foreach (Form f in Papers.ToArray()) f.Close(); Papers.Clear(); }

    // The Department of Quiet Hours: asked at most once a second; quiet lasts 2 minutes past what it says.
    public const double QuietGrace = 120;
    public bool QuietSleep, QuietNow; DateTime quietChecked, quietEnded;
    public bool Hushed(DateTime t) {
        if ((t - quietChecked).TotalSeconds >= 1 || t < quietChecked) {
            quietChecked = t; bool q = false;
            try { q = Shell.OfficeQuiet(); } catch (Exception) { }
            if (QuietNow && !q) quietEnded = t;
            QuietNow = q;
        }
        if (t < quietEnded) quietEnded = t;   // the clock went back: the grace starts again, never ends early
        return QuietNow || (t - quietEnded).TotalSeconds < QuietGrace;
    }
    void ScheduleAntic() { NextAntic = now().AddSeconds(rnd.Next(180, 481)); }
    public void Demo() { demo.Clear(); foreach (string a in Antics) demo.Enqueue(a); NextAntic = now().AddSeconds(4); }
    public void StartAntic(string a) {
        if (Ended || (Asleep && !QuietSleep) || Capped || Dry || dragging || Full || Array.IndexOf(Antics, a) < 0) return;
        if (Asleep) { Asleep = false; QuietSleep = false; }   // quiet hours: he gets up for an antic you asked for
        if (Antic != null) StopAntic(false);
        Antic = a; anticStart = now(); AnticEnds = anticStart.AddSeconds(a == "nap" ? rnd.Next(20, 41) : a == "irish" ? 6.4 : a == "russian" ? 8 : 10);   // dances last as long as their tune
        if (a == "pace") {
            Rectangle w = Shell.WorkArea(new Point(At.X + Size.Width / 2, At.Y)); int max = Math.Max(w.Left, w.Right - Size.Width);
            paceA = At.X; paceB = At.X + 160 <= max ? At.X + 160 : Math.Max(w.Left, At.X - 160);
            target = paceB; paceLegs = 4; AnticEnds = anticStart.AddSeconds(40);
        }
        if (a == "irish" || a == "russian") { Silence(); if (!Set.Mute) Shell.Clip(Sounds.Accordion(a == "russian")); }
        else Say(Deck.Draw(a == "pushups" || a == "situps" ? "exercise" : a));
        drawn = ""; Paint();
    }
    public void StopAntic(bool finished) {
        string a = Antic; if (a == null) return;
        Antic = null; target = At.X; AnticsDone++; ScheduleAntic(); drawn = "";
        if (demo.Count > 0) NextAntic = now().AddSeconds(3);
        if (!finished) { Shell.Hush(); return; }
        if (a == "irish" || a == "russian") Say(Deck.Draw(a));
        if (NextTalk < now().AddSeconds(20)) NextTalk = now().AddSeconds(20);
    }

    // Ctrl+Alt+Q: every Office program leaves.
    public void Quit() { if (Ended) return; if (Holder) Shell.BroadcastLeave(); End(); }
    // Every exit ends here. Safe to call twice, and from a crash handler.
    public void End() {
        if (Ended) return;
        Ended = true; ending = true;
        if (timer != null) timer.Stop();
        Action[] steps = { delegate { if (Holder) Shell.UnregisterPanic(host.Handle); Holder = false; }, Silence, ClosePapers, ClearBlots, LightLamps,
            delegate { Set.Save(setPath); }, delegate { foreach (Sprite s in new[] { Pet, Bubble, Night, Well }) if (s != null) { s.Close(); s.Dispose(); } },
            delegate { Shell.Dispose(); }, delegate { host.Dispose(); } };
        foreach (Action a in steps) try { a(); } catch (Exception) { }
        if (OnEnd != null) OnEnd();
    }
    class Host : Form {
        // Never shown. ShowInTaskbar = false would give it a hidden owner, and the Office leave broadcast skips owned windows.
        readonly App a; public Host(App app) { a = app; }
        protected override void WndProc(ref Message m) {
            if (m.Msg == 0x312) { a.Quit(); return; }
            if (m.Msg != 0 && m.Msg == a.Shell.LeaveMessage) { a.End(); return; }
            base.WndProc(ref m);
        }
    }
}

static class Program {
    static App app; static bool crashed;
    static void Crash() {
        if (crashed) return;
        crashed = true; if (app != null) app.End();
        MessageBox.Show("He has been taken ill and must lie down.", "Quillington's Desktop Companion"); Environment.Exit(1);
    }
    public static byte[] BuiltInPack() {
        using (Stream s = typeof(Program).Assembly.GetManifestResourceStream("quillington.companion")) { MemoryStream m = new MemoryStream(); s.CopyTo(m); return m.ToArray(); }
    }
    [STAThread]
    static void Main(string[] args) {
        Application.EnableVisualStyles(); OfficeIcon.UseForWindows();
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Quillington");
        if (Array.IndexOf(args, "/inkwell") >= 0) {
            try { File.Delete(Path.Combine(dir, "settings.txt")); } catch (Exception) { }
            MessageBox.Show("Settings forgotten. Installed characters were kept.", "Quillington's Desktop Companion"); return;
        }
        bool mine;
        using (System.Threading.Mutex m = new System.Threading.Mutex(true, "Local\\QuillingtonCompanion", out mine)) {
            if (!mine) { MessageBox.Show("He is already here.", "Quillington's Desktop Companion"); return; }
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate { Crash(); }; AppDomain.CurrentDomain.UnhandledException += delegate { Crash(); };
            app = new App(new RealShell(), new Library(dir, BuiltInPack()), dir, new Random(), delegate { return DateTime.Now; }, false);
            app.OnEnd += delegate { Application.ExitThread(); };
            bool show = Array.IndexOf(args, "/antics") >= 0;
            if (!app.Start(true)) { MessageBox.Show("Ctrl+Alt+Q is in use by another program (BigLetters95, perhaps), so the emergency exit is blocked. He will not enter a room without one.", "Quillington's Desktop Companion"); return; }
            if (show && !app.Ended) app.Demo();
            if (!app.Ended) Application.Run();
            GC.KeepAlive(m);
        }
    }
}
