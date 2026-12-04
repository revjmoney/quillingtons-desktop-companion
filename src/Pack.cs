using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

public class PackException : Exception { public PackException(string m) : base(m) { } }

// Zip entries read into memory under strict limits. Nothing is ever unpacked to disk.
public static class SafeZip {
    static readonly Regex Name = new Regex(@"^[a-z0-9_-]{1,40}\.[a-z0-9]{2,4}\z");
    public static Dictionary<string, byte[]> Read(byte[] zip, string[] ext, int maxEntries, int maxEach, int maxTotal) {
        Dictionary<string, byte[]> files = new Dictionary<string, byte[]>();
        try {
            using (ZipArchive z = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read)) {
                if (z.Entries.Count > maxEntries) throw new PackException("Too many files in the pack.");
                long total = 0;
                foreach (ZipArchiveEntry e in z.Entries) {
                    string n = e.FullName;
                    if (!Name.IsMatch(n)) throw new PackException("File name not allowed: " + Text.Clean(n, 60));
                    if (Array.IndexOf(ext, Path.GetExtension(n)) < 0) throw new PackException("File type not allowed: " + n);
                    if (files.ContainsKey(n)) throw new PackException("Duplicate file: " + n);
                    using (Stream s = e.Open()) {
                        MemoryStream m = new MemoryStream(); byte[] buf = new byte[8192]; int got;
                        // Counts real bytes. The size written in the zip is not trusted.
                        while ((got = s.Read(buf, 0, buf.Length)) > 0) {
                            total += got; m.Write(buf, 0, got);
                            if (m.Length > maxEach || total > maxTotal) throw new PackException("Pack is too large: " + n);
                        }
                        files[n] = m.ToArray();
                    }
                }
            }
        } catch (PackException) { throw; }
        catch (Exception) { throw new PackException("This file is not a readable pack."); }
        return files;
    }
    public static byte[] Load(string path, int max) {
        using (FileStream f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)) {
            if (f.Length > max) throw new PackException("File is too large.");
            byte[] b = new byte[(int)f.Length]; int at = 0, got;
            while (at < b.Length && (got = f.Read(b, at, b.Length - at)) > 0) at += got;
            return b;
        }
    }
}

public static class Text {
    // Drops control and direction-override characters, so a pack cannot disguise what it shows.
    public static string Clean(string s, int max) {
        StringBuilder b = new StringBuilder();
        foreach (char c in s) {
            UnicodeCategory k = char.GetUnicodeCategory(c);
            if (k == UnicodeCategory.Control || k == UnicodeCategory.Format || k == UnicodeCategory.LineSeparator || k == UnicodeCategory.ParagraphSeparator) continue;
            b.Append(c);
            if (b.Length >= max) break;
        }
        return b.ToString().Trim();
    }
    static readonly Regex Id = new Regex(@"^[a-z0-9_-]{1,32}\z");
    static readonly Regex Reserved = new Regex(@"^(con|prn|aux|nul|com[0-9]|lpt[0-9])\z");
    public static bool IsId(string s) { return Id.IsMatch(s) && !Reserved.IsMatch(s); }
}

public class Line { public string Id, Text; }

public class Pack {
    public const string BuiltIn = "quillington";
    public const int MaxFile = 8 << 20, MaxSprite = 384, MaxLines = 400, MaxText = 240;
    public static readonly string[] Poses = { "idle", "blink", "talk", "walk1", "walk2", "sleep", "dry", "nap", "jig1", "jig2", "squat1", "squat2", "push1", "push2", "sit1", "sit2" };
    public static readonly string[] Sections = { "greet", "true", "false", "opinion", "late", "click", "drag", "sleep", "wake", "dry", "refill", "candle", "capped", "letter", "form", "clerk", "blot", "bye", "pace", "nap", "irish", "russian", "exercise" };

    public string Id, Name, Author = "", About = "", License = "";
    public int SpeakMin = 120, SpeakMax = 360, DryAfter = 20;
    public Color Ink = Color.FromArgb(24, 32, 72);
    public bool Drips;
    public readonly Dictionary<string, Bitmap> Art = new Dictionary<string, Bitmap>();
    public readonly Dictionary<string, List<Line>> Lines = new Dictionary<string, List<Line>>();

    public List<Line> Of(string section) { List<Line> l; return Lines.TryGetValue(section, out l) ? l : new List<Line>(); }
    public Bitmap Pose(string p) { Bitmap b; return Art.TryGetValue(p, out b) ? b : Art["idle"]; }

    public static Pack Read(byte[] zip) {
        if (zip.Length > MaxFile) throw new PackException("File is too large.");
        Dictionary<string, byte[]> f = SafeZip.Read(zip, new[] { ".txt", ".png" }, 64, 1 << 20, 16 << 20);
        if (!f.ContainsKey("character.txt") || !f.ContainsKey("lines.txt") || !f.ContainsKey("idle.png"))
            throw new PackException("A character needs character.txt, lines.txt and idle.png.");
        Pack p = new Pack();
        p.ReadManifest(Decode(f["character.txt"]));
        p.ReadLines(Decode(f["lines.txt"]));
        foreach (string pose in Poses) if (f.ContainsKey(pose + ".png")) p.Art[pose] = Png(f[pose + ".png"], pose);
        return p;
    }
    static string[] Decode(byte[] b) { return Encoding.UTF8.GetString(b).TrimStart('﻿').Replace("\r", "").Split('\n'); }

    void ReadManifest(string[] lines) {
        Dictionary<string, string> d = new Dictionary<string, string>();
        foreach (string raw in lines) {
            if (raw.StartsWith("#")) continue;
            int i = raw.IndexOf('=');
            if (i > 0) d[raw.Substring(0, i).Trim()] = Text.Clean(raw.Substring(i + 1), 200);
        }
        string v;
        if (!d.TryGetValue("format", out v) || v != "1") throw new PackException("Unknown pack format. This program reads format=1.");
        if (!d.TryGetValue("id", out Id) || !Text.IsId(Id)) throw new PackException("The id may only use a to z, 0 to 9, - and _.");
        if (!d.TryGetValue("name", out Name) || Name == "") throw new PackException("The character needs a name.");
        Name = Text.Clean(Name, 60);
        if (d.TryGetValue("author", out v)) Author = Text.Clean(v, 60);
        if (d.TryGetValue("about", out v)) About = v;
        if (d.TryGetValue("license", out v)) License = Text.Clean(v, 60);
        Drips = d.TryGetValue("drips", out v) && v == "yes";
        // Whatever a pack asks for, the engine decides the limits.
        SpeakMin = Num(d, "speak_min", SpeakMin, 30, 3600);
        SpeakMax = Math.Max(SpeakMin, Num(d, "speak_max", SpeakMax, 30, 3600));
        DryAfter = Num(d, "dry_after", DryAfter, 0, 1000);
        if (d.TryGetValue("ink", out v) && Regex.IsMatch(v, @"^#[0-9a-fA-F]{6}\z")) Ink = ColorTranslator.FromHtml(v);
    }
    static int Num(Dictionary<string, string> d, string k, int def, int min, int max) {
        string v; int n;
        if (!d.TryGetValue(k, out v) || !int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n)) return def;
        return Math.Max(min, Math.Min(max, n));
    }
    void ReadLines(string[] lines) {
        string section = null; int total = 0; HashSet<string> ids = new HashSet<string>();
        foreach (string raw in lines) {
            string s = raw.Trim();
            if (s == "" || s[0] == '#') continue;
            if (s[0] == '[') {
                section = s.Trim('[', ']');
                if (Array.IndexOf(Sections, section) < 0) throw new PackException("Unknown section: " + Text.Clean(section, 30));
                continue;
            }
            int i = s.IndexOf('|');
            if (section == null || i < 1) throw new PackException("Every line needs a section above it and the form id|text.");
            Line l = new Line(); l.Id = s.Substring(0, i).Trim(); l.Text = Text.Clean(s.Substring(i + 1), MaxText);
            if (!Text.IsId(l.Id) || !ids.Add(l.Id)) throw new PackException("Bad or repeated line id: " + Text.Clean(l.Id, 32));
            if (l.Text == "") continue;
            if (++total > MaxLines) throw new PackException("Too many lines. The limit is " + MaxLines + ".");
            if (!Lines.ContainsKey(section)) Lines[section] = new List<Line>();
            Lines[section].Add(l);
        }
        if (total == 0) throw new PackException("This character has nothing to say.");
    }
    static Bitmap Png(byte[] b, string name) {
        byte[] sig = { 137, 80, 78, 71, 13, 10, 26, 10 };
        if (b.Length < 33) throw new PackException("Not a PNG: " + name);
        for (int i = 0; i < 8; i++) if (b[i] != sig[i]) throw new PackException("Not a PNG: " + name);
        if (Encoding.ASCII.GetString(b, 12, 4) != "IHDR") throw new PackException("Not a PNG: " + name);
        // The size is checked before anything is decoded.
        long w = Be(b, 16), h = Be(b, 20);
        if (w < 16 || h < 16 || w > MaxSprite || h > MaxSprite) throw new PackException("Pictures must be 16 to " + MaxSprite + " pixels: " + name);
        try {
            using (MemoryStream m = new MemoryStream(b)) using (Image src = Image.FromStream(m)) {
                if (src.Width != w || src.Height != h) throw new PackException("Picture size mismatch: " + name);
                Bitmap o = new Bitmap((int)w, (int)h, PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(o)) g.DrawImage(src, new Rectangle(0, 0, (int)w, (int)h));
                return o;
            }
        } catch (PackException) { throw; } catch (Exception) { throw new PackException("Unreadable picture: " + name); }
    }
    static long Be(byte[] b, int i) { return ((long)b[i] << 24) | ((long)b[i + 1] << 16) | ((long)b[i + 2] << 8) | b[i + 3]; }
}

// Optional sound clips for one character, named after line ids.
public class Voice {
    public const int MaxFile = 40 << 20;
    public readonly Dictionary<string, byte[]> Clips = new Dictionary<string, byte[]>();
    public string For = "";
    public static Voice Read(byte[] zip) {
        if (zip.Length > MaxFile) throw new PackException("File is too large.");
        Dictionary<string, byte[]> f = SafeZip.Read(zip, new[] { ".txt", ".wav", ".mp3" }, 820, 2 << 20, 64 << 20);
        if (!f.ContainsKey("voice.txt")) throw new PackException("A voice pack needs voice.txt.");
        Voice v = new Voice();
        foreach (string l in Encoding.UTF8.GetString(f["voice.txt"]).Split('\n'))
            if (l.StartsWith("for=")) v.For = l.Substring(4).Trim();
        if (!Text.IsId(v.For)) throw new PackException("voice.txt must say for=<character id>.");
        foreach (KeyValuePair<string, byte[]> k in f) {
            if (k.Key.EndsWith(".txt")) continue;
            if (IsWav(k.Value) ? !k.Key.EndsWith(".wav") : !(IsMp3(k.Value) && k.Key.EndsWith(".mp3")))
                throw new PackException("Not really a sound file: " + k.Key);
            v.Clips[Path.GetFileNameWithoutExtension(k.Key)] = k.Value;
        }
        return v;
    }
    public static bool IsWav(byte[] b) {   // plain PCM only
        return b.Length > 44 && Encoding.ASCII.GetString(b, 0, 4) == "RIFF" && Encoding.ASCII.GetString(b, 8, 4) == "WAVE"
            && Encoding.ASCII.GetString(b, 12, 4) == "fmt " && b[20] == 1 && b[21] == 0;
    }
    public static bool IsMp3(byte[] b) {
        return b.Length > 128 && ((b[0] == 'I' && b[1] == 'D' && b[2] == '3') || (b[0] == 0xFF && (b[1] & 0xE6) == 0xE2));
    }
}

// Installed packs live as single files under one folder.
public class Library {
    public readonly string Dir;
    readonly byte[] builtIn;
    public readonly List<string> Problems = new List<string>();
    public Library(string dir, byte[] builtInPack) { Dir = dir; builtIn = builtInPack; }
    string CharFile(string id) { return Path.Combine(Dir, "characters", id + ".companion"); }
    string VoiceFile(string id) { return Path.Combine(Dir, "voices", id + ".voice"); }

    public Pack Default() { return Pack.Read(builtIn); }
    public Dictionary<string, string> List() {
        Dictionary<string, string> r = new Dictionary<string, string>(); Problems.Clear();
        r[Pack.BuiltIn] = Default().Name;
        string d = Path.Combine(Dir, "characters");
        try {
            if (Directory.Exists(d)) foreach (string f in Directory.GetFiles(d, "*.companion")) {
                if (r.Count >= 50) break;
                string id = Path.GetFileNameWithoutExtension(f);
                try {
                    Pack p = Pack.Read(SafeZip.Load(f, Pack.MaxFile));
                    if (p.Id == id && id != Pack.BuiltIn) r[id] = p.Name; else Problems.Add(id);
                } catch (Exception) { Problems.Add(id); }
            }
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
        return r;
    }
    public Pack Open(string id) {   // anything wrong means the built-in character
        try {
            if (Text.IsId(id) && id != Pack.BuiltIn) {
                Pack p = Pack.Read(SafeZip.Load(CharFile(id), Pack.MaxFile));
                if (p.Id == id) return p;
            }
        } catch (Exception) { }
        return Default();
    }
    public Voice OpenVoice(string id) {
        try { Voice v = Voice.Read(SafeZip.Load(VoiceFile(id), Voice.MaxFile)); return v.For == id ? v : null; }
        catch (Exception) { return null; }
    }
    // Returns the character id. Throws PackException with a message for people.
    public string Install(string path) {
        if (path.EndsWith(".voice", StringComparison.OrdinalIgnoreCase)) {
            byte[] b = SafeZip.Load(path, Voice.MaxFile); Voice v = Voice.Read(b);
            Put(VoiceFile(v.For), b); return v.For;
        }
        byte[] c = SafeZip.Load(path, Pack.MaxFile); Pack p = Pack.Read(c);
        if (p.Id == Pack.BuiltIn) throw new PackException("That id is taken. There is only one Sir Nibsworth.");
        Put(CharFile(p.Id), c); return p.Id;
    }
    static void Put(string to, byte[] b) {
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        File.WriteAllBytes(to + ".new", b);
        if (File.Exists(to)) File.Delete(to);
        File.Move(to + ".new", to);
    }
    public void Remove(string id) { if (Text.IsId(id) && id != Pack.BuiltIn) { Drop(CharFile(id)); Drop(VoiceFile(id)); } }
    static void Drop(string f) { if (File.Exists(f)) File.Delete(f); }
}
