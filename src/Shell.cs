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
    bool FullScreenApp { get; }
    Rectangle WorkArea(Point near);
    bool RegisterPanic(IntPtr h);
    void UnregisterPanic(IntPtr h);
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
    public bool FullScreenApp {
        get {
            IntPtr h = GetForegroundWindow(); RECT r;
            if (h == IntPtr.Zero || !GetWindowRect(h, out r)) return false;
            StringBuilder c = new StringBuilder(64); GetClassName(h, c, 64);
            string n = c.ToString();
            if (n == "Progman" || n == "WorkerW" || n == "Shell_TrayWnd" || n.StartsWith("XamlExplorerHost")) return false;
            Rectangle w = Rectangle.FromLTRB(r.L, r.T, r.R, r.B);
            return w.Contains(Screen.FromRectangle(w).Bounds);
        }
    }
    public Rectangle WorkArea(Point near) { return Screen.FromPoint(near).WorkingArea; }
    public bool RegisterPanic(IntPtr h) { return RegisterHotKey(h, 95, 0x4003, 0x51); }
    public void UnregisterPanic(IntPtr h) { UnregisterHotKey(h, 95); }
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
