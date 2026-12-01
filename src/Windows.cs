using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// A picture on the desktop. Never takes focus.
public class Sprite : Form {
    [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref PT size, IntPtr src, ref PT from, int key, ref BLEND b, int flags);
    readonly bool through;
    public bool ClickThrough { get { return through; } }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08080088 | (through ? 0x20 : 0); return c; }   // no-activate, layered, tool window, topmost
    }
    public Sprite(bool clickThrough) { through = clickThrough; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Location = new Point(-9000, -9000); }
    public void Draw(Bitmap b, Point at, byte alpha) {
        IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), hb = IntPtr.Zero, old = IntPtr.Zero;
        try {
            hb = b.GetHbitmap(Color.FromArgb(0)); old = SelectObject(mem, hb);
            PT pos = new PT(), size = new PT(), zero = new PT(); pos.X = at.X; pos.Y = at.Y; size.X = b.Width; size.Y = b.Height;
            BLEND f = new BLEND(); f.Alpha = alpha; f.Format = 1;
            UpdateLayeredWindow(Handle, screen, ref pos, ref size, mem, ref zero, 0, ref f, 2);
        } finally {
            if (hb != IntPtr.Zero) { SelectObject(mem, old); DeleteObject(hb); }
            DeleteDC(mem); ReleaseDC(IntPtr.Zero, screen);
        }
    }
    public static Bitmap Canvas(int w, int h) { return new Bitmap(w, h, PixelFormat.Format32bppPArgb); }
}

public static class Pictures {
    public static Bitmap Bubble(string text, string name) {
        using (Font f = new Font("Georgia", 10.5f)) using (Font s = new Font("Georgia", 7.5f, FontStyle.Italic)) {
            Size z; using (Bitmap t = new Bitmap(1, 1)) using (Graphics g = Graphics.FromImage(t)) z = Size.Ceiling(g.MeasureString(text, f, 280));
            int w = Math.Max(150, z.Width + 28), h = z.Height + 38;
            Bitmap b = Sprite.Canvas(w, h + 12);
            using (Graphics g = Graphics.FromImage(b)) using (GraphicsPath p = new GraphicsPath()) {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                p.AddArc(1, 1, 16, 16, 180, 90); p.AddArc(w - 18, 1, 16, 16, 270, 90); p.AddArc(w - 18, h - 18, 16, 16, 0, 90);
                p.AddLine(w / 2 + 9, h - 2, w / 2, h + 10); p.AddLine(w / 2, h + 10, w / 2 - 9, h - 2);
                p.AddArc(1, h - 18, 16, 16, 90, 90); p.CloseFigure();
                using (SolidBrush k = new SolidBrush(Color.FromArgb(250, 243, 222))) g.FillPath(k, p);
                using (Pen e = new Pen(Color.FromArgb(120, 84, 40), 1.4f)) g.DrawPath(e, p);
                using (SolidBrush k = new SolidBrush(Color.FromArgb(45, 30, 16))) g.DrawString(text, f, k, new RectangleF(14, 10, w - 24, z.Height + 4));
                using (SolidBrush k = new SolidBrush(Color.FromArgb(140, 100, 60))) g.DrawString(name, s, k, new RectangleF(14, h - 20, w - 24, 16));
            }
            return b;
        }
    }
    public static Bitmap Blot(Random r, Color ink, bool smeared) {
        int w = smeared ? 130 : 44, h = 44; Bitmap b = Sprite.Canvas(w, h);
        using (Graphics g = Graphics.FromImage(b)) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush k = new SolidBrush(Color.FromArgb(smeared ? 90 : 225, ink))) {
                if (smeared) { g.FillEllipse(k, 2, 13, 126, 18); g.FillEllipse(k, 14, 9, 70, 24); }
                g.FillEllipse(k, 9, 9, 26, 25);
                for (int i = 0; i < 6; i++) { double a = r.NextDouble() * 6.28; int d = r.Next(12, 18), s = r.Next(3, 8); g.FillEllipse(k, (float)(22 + Math.Cos(a) * d - s / 2), (float)(22 + Math.Sin(a) * d - s / 2), s, s); }
            }
        }
        return b;
    }
    public static Bitmap Inkwell(Color ink) {
        Bitmap b = Sprite.Canvas(64, 58);
        using (Graphics g = Graphics.FromImage(b)) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush k = new SolidBrush(Color.FromArgb(170, 190, 200, 215))) g.FillRectangle(k, 6, 20, 52, 36);
            using (SolidBrush k = new SolidBrush(ink)) { g.FillRectangle(k, 10, 32, 44, 20); g.FillEllipse(k, 20, 10, 24, 10); }
            using (Pen p = new Pen(Color.FromArgb(60, 60, 80), 2)) { g.DrawRectangle(p, 6, 20, 52, 36); g.DrawRectangle(p, 18, 8, 28, 12); }
        }
        return b;
    }
    // Twice the screen with a warm hole in the middle, so it only has to be moved to follow the cursor.
    public static Bitmap Night(Size screen) {
        int w = screen.Width * 2, h = screen.Height * 2; Bitmap b = Sprite.Canvas(w, h);
        using (Graphics g = Graphics.FromImage(b)) {
            g.Clear(Color.FromArgb(205, 12, 6, 2));
            g.CompositingMode = CompositingMode.SourceCopy;
            for (int r = 230; r > 0; r -= 3) {
                int a = (int)(205 * Math.Pow(r / 230.0, 1.6));
                using (SolidBrush k = new SolidBrush(Color.FromArgb(Math.Max(16, a), 40 - r / 8, 18 - r / 14, 2))) g.FillEllipse(k, w / 2 - r, h / 2 - r, r * 2, r * 2);
            }
        }
        return b;
    }
}

public class Blot { public Sprite Win; public Point At; public DateTime Dies; public Bitmap Pic; public int Shown = -1; }

// Both dialogs are filled in by the pack. The engine only supplies the paper.
public class PaperWindow : Form {
    public readonly Button Ok;
    protected override bool ShowWithoutActivation { get { return true; } }
    public PaperWindow(string title, string body, string button) {
        Text = title; ClientSize = new Size(430, 300); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false;
        BackColor = Color.FromArgb(250, 243, 222); StartPosition = FormStartPosition.CenterScreen;
        Label l = new Label(); l.SetBounds(24, 22, 382, 210); l.Font = new Font("Georgia", 11); l.Text = body; l.UseMnemonic = false; Controls.Add(l);
        Ok = new Button(); Ok.Text = button; Ok.SetBounds(140, 246, 150, 32); Ok.UseMnemonic = false; Ok.Click += delegate { Close(); }; Controls.Add(Ok);
    }
}
public class FormWindow : Form {
    public readonly Button Submit; public readonly Label Verdict; int n;
    public FormWindow(string who, List<Line> clerk) {
        Text = "Ostrich Skin Requisition, Form 1-O"; ClientSize = new Size(430, 330); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false;
        BackColor = Color.FromArgb(250, 243, 222); StartPosition = FormStartPosition.CenterScreen;
        string[] f = { "Number of scrolls", "Purpose of scroll", "Is the ostrich aware?", "Signature of ostrich" };
        for (int i = 0; i < f.Length; i++) {
            Label l = new Label(); l.Text = f[i]; l.SetBounds(24, 24 + i * 40, 150, 20); Controls.Add(l);
            TextBox t = new TextBox(); t.SetBounds(180, 22 + i * 40, 225, 22); Controls.Add(t);   // never read by anything
            if (i == 3) { t.ReadOnly = true; t.Text = "(ostrich only)"; }
        }
        Verdict = new Label(); Verdict.SetBounds(24, 190, 382, 80); Verdict.Font = new Font("Georgia", 10, FontStyle.Italic); Verdict.UseMnemonic = false;
        Verdict.Text = "Nothing is saved. Nothing was ever going to be saved."; Controls.Add(Verdict);
        Submit = new Button(); Submit.Text = "Submit to ostrich"; Submit.SetBounds(140, 280, 150, 32); Controls.Add(Submit);
        Submit.Click += delegate {
            if (clerk.Count == 0) Verdict.Text = "The ostrich is away from its desk.";
            else Verdict.Text = clerk[n++ % clerk.Count].Text;
        };
    }
}
