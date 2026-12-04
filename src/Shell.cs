using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

// Everything that touches the real PC. Tests use a fake.
// There is deliberately no keyboard hook, screen capture, clipboard or network here.
public interface IShell : IDisposable {
    Point Cursor { get; }
    int IdleSeconds { get; }
    bool FullScreen(Point near);
    Rectangle WorkArea(Point near);
    bool RegisterPanic(IntPtr h);
    void UnregisterPanic(IntPtr h);
    // Ctrl+Alt+Q is shared by every Office of Useless Software program: one holds it, the rest listen.
    bool OfficeHolds();
    void HoldOffice();
    void BroadcastLeave();
    bool OfficeQuiet();   // the Department of Quiet Hours (Office No. 7)
    int LeaveMessage { get; }
    void ShowTray(ContextMenuStrip menu, Icon icon, string tip);
    void Scratch(int words);
    bool Clip(byte[] data);
    bool Speak(string text);
    void Hush();
    void OpenCommunityPage();
    string PickPack();
    bool Confirm(string text);
    void Tell(string text);
}

public class RealShell : IShell {
    // The only address this program can open. Nothing from a pack is ever passed to Windows to run.
    public const string Community = "https://github.com/revjmoney/quillingtons-desktop-companion/tree/main/characters";
    [StructLayout(LayoutKind.Sequential)] struct LASTINPUT { public uint Size, Time; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUT i);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern int mciSendString(string c, StringBuilder r, int n, IntPtr h);
    NotifyIcon tray; SoundPlayer player; MemoryStream wav; string temp; object synth; bool speechTried;

    public Point Cursor { get { return System.Windows.Forms.Cursor.Position; } }
    public int IdleSeconds {
        get {
            LASTINPUT i = new LASTINPUT(); i.Size = 8;
            return GetLastInputInfo(ref i) ? (int)(unchecked((uint)Environment.TickCount - i.Time) / 1000) : 0;
        }
    }
    // Only a real full-screen app on his own monitor counts. A maximized window also fills
    // the monitor when the taskbar auto-hides, so maximized windows never count.
    public bool FullScreen(Point near) {
        IntPtr h = GetForegroundWindow(); RECT r;
        if (h == IntPtr.Zero || IsZoomed(h) || !GetWindowRect(h, out r)) return false;
        StringBuilder c = new StringBuilder(64); GetClassName(h, c, 64);
        string n = c.ToString();
        if (n == "Progman" || n == "WorkerW" || n == "Shell_TrayWnd" || n.StartsWith("XamlExplorerHost")) return false;
        Rectangle w = Rectangle.FromLTRB(r.L, r.T, r.R, r.B);
        Rectangle m = Screen.FromPoint(near).Bounds;
        return Screen.FromRectangle(w).Bounds == m && w.Contains(m);
    }
    public Rectangle WorkArea(Point near) { return Screen.FromPoint(near).WorkingArea; }
    public bool RegisterPanic(IntPtr h) { return RegisterHotKey(h, 95, 0x4003, 0x51); }
    public void UnregisterPanic(IntPtr h) { UnregisterHotKey(h, 95); }
    public const string OfficeMutex = @"Local\OfficeOfUselessSoftware.QuitKey", OfficeLeave = "OfficeOfUselessSoftware.Leave";
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string s);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    System.Threading.Mutex office; int leave;
    public bool OfficeHolds() { System.Threading.Mutex m; if (System.Threading.Mutex.TryOpenExisting(OfficeMutex, out m)) { m.Dispose(); return true; } return false; }
    public void HoldOffice() { if (office == null) office = new System.Threading.Mutex(false, OfficeMutex); }
    public void BroadcastLeave() { PostMessage((IntPtr)0xFFFF, LeaveMessage, IntPtr.Zero, IntPtr.Zero); }
    // Quiet Hours protocol v1 (see the catalog's docs/quiet-protocol.md): is the Department of Quiet Hours asking us to keep quiet?
    // Never keeps a handle and never creates one; any trouble means "not quiet".
    public bool OfficeQuiet() { return QuietName(@"Local\OfficeOfUselessSoftware.Quiet") || QuietName(@"Local\OfficeOfUselessSoftware.Quiet.Quillington"); }
    static bool QuietName(string name) {
        System.Threading.Mutex m = null;
        try { return System.Threading.Mutex.TryOpenExisting(name, System.Security.AccessControl.MutexRights.Synchronize, out m); }
        catch (Exception) { return false; }
        finally { if (m != null) m.Dispose(); }
    }
    public int LeaveMessage { get { if (leave == 0) leave = RegisterWindowMessage(OfficeLeave); return leave; } }
    public void ShowTray(ContextMenuStrip menu, Icon icon, string tip) {
        if (tray == null) tray = new NotifyIcon();
        tray.Icon = icon; tray.Text = tip.Length > 60 ? tip.Substring(0, 60) : tip; tray.ContextMenuStrip = menu; tray.Visible = true;
    }
    public void Scratch(int words) {
        Hush();
        try {
            wav = new MemoryStream(Sounds.Scratch(Math.Max(1, Math.Min(40, words)))); player = new SoundPlayer(wav); player.Play();
        } catch (Exception) { }
    }
    public bool Clip(byte[] d) {
        Hush();
        try {
            if (Voice.IsWav(d)) { wav = new MemoryStream(d); player = new SoundPlayer(wav); player.Play(); return true; }
            temp = Path.Combine(Path.GetTempPath(), "quillington_" + Guid.NewGuid().ToString("N") + ".mp3");
            File.WriteAllBytes(temp, d);
            if (mciSendString("open \"" + temp + "\" type mpegvideo alias quill", null, 0, IntPtr.Zero) == 0
                && mciSendString("play quill", null, 0, IntPtr.Zero) == 0) return true;
        } catch (Exception) { }
        Hush();
        return false;
    }
    public bool Speak(string text) {
        Hush();
        try {
            if (!speechTried) { speechTried = true; synth = Talker.Make(); }
            if (synth == null) return false;
            Talker.Say(synth, text); return true;
        } catch (Exception) { synth = null; return false; }
    }
    public void Hush() {
        try { if (player != null) { player.Stop(); player.Dispose(); player = null; } } catch (Exception) { }
        try { if (synth != null) Talker.Stop(synth); } catch (Exception) { synth = null; }
        mciSendString("close quill", null, 0, IntPtr.Zero);
        try { if (temp != null) File.Delete(temp); } catch (Exception) { }
        temp = null;
    }
    public void OpenCommunityPage() { try { using (Process.Start(Community)) { } } catch (Exception) { Tell("The post is not running today."); } }
    public string PickPack() {
        using (OpenFileDialog d = new OpenFileDialog()) {
            d.Title = "Install a character or voice"; d.Filter = "Characters and voices|*.companion;*.voice";
            return d.ShowDialog() == DialogResult.OK ? d.FileName : null;
        }
    }
    public bool Confirm(string t) { return MessageBox.Show(t, "Quillington's Desktop Companion", MessageBoxButtons.YesNo) == DialogResult.Yes; }
    public void Tell(string t) { MessageBox.Show(t, "Quillington's Desktop Companion"); }
    public void Dispose() {
        if (office != null) { office.Dispose(); office = null; }
        Hush();
        if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
    }
}

static class Talker {   // kept apart so a broken speech install fails inside a try
    public static object Make() {
        System.Speech.Synthesis.SpeechSynthesizer s = new System.Speech.Synthesis.SpeechSynthesizer();
        s.SetOutputToDefaultAudioDevice();
        if (s.GetInstalledVoices().Count == 0) return null;
        s.Rate = -2; return s;
    }
    public static void Say(object o, string t) { ((System.Speech.Synthesis.SpeechSynthesizer)o).SpeakAsync(t); }
    public static void Stop(object o) { ((System.Speech.Synthesis.SpeechSynthesizer)o).SpeakAsyncCancelAll(); }
}

public static class Sounds {
    // Two original little tunes for a wheezy accordion: a jig in D (6/8) and a Russian-ish dance in A minor that speeds up.
    // Notes are MIDI numbers, 0 holds the note before. Chords are bass roots, one per bar.
    static readonly int[] Jig = { 74, 78, 81, 81, 78, 74, 76, 79, 83, 83, 79, 76, 74, 78, 81, 86, 85, 83, 81, 79, 78, 76, 74, 73, 71, 74, 78, 76, 73, 69, 74, 0, 0, 0, 0, 0 };
    static readonly int[] JigBass = { 50, 52, 50, 45, 45, 50 };
    static readonly int[] Kazak = { 76, 76, 74, 72, 71, 72, 74, 71, 69, 71, 72, 74, 76, 0, 76, 0, 77, 77, 76, 74, 72, 74, 76, 72, 71, 69, 80, 71, 69, 0, 69, 0, 76, 76, 74, 72, 71, 72, 74, 71, 69, 0, 0, 0 };
    static readonly int[] KazakBass = { 45, 40, 45, 45, 50, 45, 40, 45, 45, 40, 45 };
    public static byte[] Accordion(bool russian) {
        const int rate = 22050; int[] tune = russian ? Kazak : Jig, bass = russian ? KazakBass : JigBass; int per = russian ? 4 : 6;
        List<double> starts = new List<double>(); double t = 0;
        for (int i = 0; i <= tune.Length; i++) { starts.Add(t); t += russian ? 0.24 - 0.12 * i / tune.Length : 0.172; }
        int total = (int)(t * rate) + rate / 4; double[] mix = new double[total];
        for (int i = 0; i < tune.Length; i++) {
            if (tune[i] == 0) continue;
            int j = i + 1; while (j < tune.Length && tune[j] == 0) j++;
            Reed(mix, rate, tune[i], starts[i], starts[j] - starts[i], 0.30);
            if (i % per == 0) Reed(mix, rate, bass[Math.Min(bass.Length - 1, i / per)] - 12, starts[i], (starts[j] - starts[i]) * 0.6, 0.22);   // oom
            if (i % per == per / 2) foreach (int k in new[] { 0, 4, 7 }) Reed(mix, rate, bass[Math.Min(bass.Length - 1, i / per)] + k + (russian && k == 4 ? -1 : 0), starts[i], starts[i + 1] - starts[i], 0.07);   // pah
        }
        MemoryStream s = new MemoryStream(); BinaryWriter w = new BinaryWriter(s);
        w.Write("RIFF".ToCharArray()); w.Write(36 + total * 2); w.Write("WAVEfmt ".ToCharArray());
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data".ToCharArray()); w.Write(total * 2);
        for (int i = 0; i < total; i++) w.Write((short)(Math.Tanh(mix[i] * (0.9 + 0.1 * Math.Sin(i * 2 * Math.PI * 4.5 / rate))) * 22000));   // bellows wobble
        w.Flush(); return s.ToArray();
    }
    // Two slightly mistuned reeds, the way a cheap accordion sounds.
    static void Reed(double[] mix, int rate, int note, double start, double len, double vol) {
        double f = 440 * Math.Pow(2, (note - 69) / 12.0); int a = (int)(start * rate), n = (int)(len * rate);
        for (int i = 0; i < n && a + i < mix.Length; i++) {
            double x = i / (double)rate, env = Math.Min(1, x / 0.012) * Math.Min(1, (n - i) / (0.03 * rate)), v = 0;
            for (int h = 1; h <= 5; h++) v += (Math.Sin(2 * Math.PI * f * h * x) + Math.Sin(2 * Math.PI * f * 1.006 * h * x)) / (h * 1.6);
            mix[a + i] += v * vol * env * 0.5;
        }
    }
    public static byte[] Scratch(int words) {
        const int rate = 22050; int per = rate * 170 / 1000, total = per * words; Random r = new Random(7);
        MemoryStream s = new MemoryStream(); BinaryWriter w = new BinaryWriter(s);
        w.Write("RIFF".ToCharArray()); w.Write(36 + total * 2); w.Write("WAVEfmt ".ToCharArray());
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data".ToCharArray()); w.Write(total * 2);
        double last = 0;
        for (int k = 0; k < words; k++) for (int i = 0; i < per; i++) {
            double t = i / (double)per, env = t > 0.7 ? 0 : Math.Sin(Math.PI * t / 0.7) * (0.6 + 0.4 * Math.Sin(t * 60 + k));
            last = last * 0.55 + (r.NextDouble() * 2 - 1) * 0.45;
            w.Write((short)(last * env * 5200));
        }
        w.Flush(); return s.ToArray();
    }
}
