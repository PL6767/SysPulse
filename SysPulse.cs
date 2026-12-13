using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Management;
using System.Text;
using System.ServiceProcess;
using System.Security.Principal;
using System.Threading;
using System.Net.NetworkInformation;
using Microsoft.Win32;

namespace SysPulse
{
    static class Program
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.Run(new MainForm());
        }
    }

    static class Pal
    {
        public static float S = 1f;

        public static readonly Color Bg = Color.FromArgb(7, 9, 12);
        public static readonly Color Panel = Color.FromArgb(13, 17, 24);
        public static readonly Color Panel2 = Color.FromArgb(17, 22, 30);
        public static readonly Color Line = Color.FromArgb(34, 45, 58);
        public static readonly Color Text = Color.FromArgb(234, 240, 246);
        public static readonly Color Dim = Color.FromArgb(136, 147, 159);
        public static readonly Color Dim2 = Color.FromArgb(82, 92, 104);
        public static readonly Color Cyan = Color.FromArgb(125, 211, 252);
        public static readonly Color Amber = Color.FromArgb(251, 191, 36);
        public static readonly Color Red = Color.FromArgb(248, 113, 113);
        public static readonly Color Green = Color.FromArgb(74, 222, 128);
        public static readonly Color Violet = Color.FromArgb(167, 139, 250);

        public static int X(int v) { return (int)Math.Round(v * S); }
        public static int X(float v) { return (int)Math.Round(v * S); }

        public static Font TryFont(string name, float size, FontStyle st)
        {
            try
            {
                Font f = new Font(name, size * S, st, GraphicsUnit.Point);
                if (string.Equals(f.FontFamily.Name, name, StringComparison.OrdinalIgnoreCase)) return f;
                f.Dispose();
            }
            catch { }
            return null;
        }

        static Font Chain(string[] names, float size, FontStyle st)
        {
            for (int i = 0; i < names.Length; i++)
            {
                Font f = TryFont(names[i], size, st);
                if (f != null) return f;
            }
            try { return new Font(FontFamily.GenericSansSerif, size * S, st, GraphicsUnit.Point); }
            catch { return new Font(FontFamily.GenericSansSerif, 9f * S, FontStyle.Regular, GraphicsUnit.Point); }
        }

        static readonly string[] Sans = { "等线", "DengXian", "Microsoft YaHei UI", "Noto Sans SC" };
        static readonly string[] SansBold = { "等线", "DengXian", "Microsoft YaHei UI", "Noto Sans SC Medium" };
        static readonly string[] Mono = { "Bahnschrift", "Segoe UI", "Consolas" };
        static readonly string[] MonoBold = { "Bahnschrift", "Segoe UI", "Consolas" };

        public static Font UIF(float s) { return Chain(Sans, s, FontStyle.Bold); }
        public static Font UIB(float s) { return Chain(SansBold, s, FontStyle.Bold); }
        public static Font MN(float s) { return Chain(Mono, s, FontStyle.Regular); }
        public static Font MNB(float s) { return Chain(MonoBold, s, FontStyle.Bold); }

        public static GraphicsPath Round(Rectangle r, int rad)
        {
            GraphicsPath p = new GraphicsPath();
            int d = Math.Max(rad * 2, 2);
            if (d > r.Width) d = Math.Max(r.Width, 1);
            if (d > r.Height) d = Math.Max(r.Height, 1);
            if (d < 2) d = 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Txt(Graphics g, string s, Font f, int x, int y, Color c)
        {
            TextRenderer.DrawText(g, s, f, new Point(x, y), c,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        public static void TxtR(Graphics g, string s, Font f, int right, int y, Color c)
        {
            Size sz = TextRenderer.MeasureText(g, s, f, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, s, f, new Point(right - sz.Width, y), c,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        public static int TxtW(Graphics g, string s, Font f)
        {
            return TextRenderer.MeasureText(g, s, f, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
        }

        public static string Rate(double bps)
        {
            if (bps >= 1048576.0) return (bps / 1048576.0).ToString("F2") + " MB/s";
            if (bps >= 1024.0) return (bps / 1024.0).ToString("F0") + " KB/s";
            return bps.ToString("F0") + " B/s";
        }
    }

    static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct FILETIME { public uint dwLowDateTime; public uint dwHighDateTime; }

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

        [StructLayout(LayoutKind.Sequential)]
        public class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
            public MEMORYSTATUSEX() { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)); }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        [DllImport("kernel32.dll")]
        public static extern ulong GetTickCount64();

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HT_CAPTION = 0x2;

        public static long ToLong(FILETIME ft)
        {
            return ((long)ft.dwHighDateTime << 32) | (long)ft.dwLowDateTime;
        }
    }

    class CpuGraph : Control
    {
        public float[] Data = new float[60];

        public CpuGraph()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Pal.Panel;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Pal.Panel);

            int padL = Pal.X(48), padR = Pal.X(18), padT = Pal.X(16), padB = Pal.X(28);
            int w = Width - padL - padR;
            int h = Height - padT - padB;
            if (w <= 10 || h <= 10) return;

            using (Pen gp = new Pen(Color.FromArgb(20, 255, 255, 255), Math.Max(1f, Pal.S)))
            {
                for (int i = 0; i <= 4; i++)
                {
                    int y = padT + h * i / 4;
                    g.DrawLine(gp, padL, y, padL + w, y);
                    Pal.Txt(g, (100 - i * 25).ToString() + "%", Pal.MN(7.5f), Pal.X(6), y - Pal.X(8), Pal.Dim2);
                }
            }

            int n = 60;
            PointF[] pts = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                float v = Data[i];
                if (v < 0) v = 0;
                if (v > 100) v = 100;
                float x = padL + w * (float)i / (n - 1);
                float y = padT + h * (1f - v / 100f);
                pts[i] = new PointF(x, y);
            }

            using (GraphicsPath area = new GraphicsPath())
            {
                area.AddLines(pts);
                area.AddLine(pts[n - 1].X, padT + h, pts[0].X, padT + h);
                area.CloseFigure();
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new Rectangle(padL, padT, Math.Max(w, 1), Math.Max(h, 1)),
                    Color.FromArgb(100, Pal.Cyan), Color.FromArgb(0, Pal.Cyan), LinearGradientMode.Vertical))
                    g.FillPath(lg, area);
            }

            using (Pen lp = new Pen(Pal.Cyan, Math.Max(1.6f, 1.6f * Pal.S)))
            {
                lp.LineJoin = LineJoin.Round;
                g.DrawLines(lp, pts);
            }

            PointF last = pts[n - 1];
            float gr = 7f * Pal.S;
            using (SolidBrush glow = new SolidBrush(Color.FromArgb(55, Pal.Cyan)))
                g.FillEllipse(glow, last.X - gr, last.Y - gr, gr * 2, gr * 2);
            float cr = 2.6f * Pal.S;
            using (SolidBrush core = new SolidBrush(Color.White))
                g.FillEllipse(core, last.X - cr, last.Y - cr, cr * 2, cr * 2);

            Pal.Txt(g, "60 秒前", Pal.UIF(8f), padL, padT + h + Pal.X(6), Pal.Dim2);
            Pal.TxtR(g, "现在", Pal.UIF(8f), padL + w, padT + h + Pal.X(6), Pal.Dim2);
        }
    }

    class MemRing : Control
    {
        public double UsedPct = 0;
        public string Line1 = "";
        public string Line2 = "";

        public MemRing()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Pal.Panel;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Pal.Panel);

            float thick = Math.Max(6f, 7f * Pal.S);
            int maxByHeight = Height - (int)(thick * 2) - Pal.X(8);
            int size = Math.Min(maxByHeight, Pal.X(92));
            if (size < 20) size = 20;
            int left = Pal.X(10) + (int)thick / 2;
            int cx = left + size / 2;
            int cy = Height / 2;
            Rectangle arc = new Rectangle(cx - size / 2, cy - size / 2, size, size);

            using (Pen bgp = new Pen(Color.FromArgb(26, 255, 255, 255), thick))
                g.DrawArc(bgp, arc, 0, 360);

            float sweep = (float)(UsedPct / 100.0 * 360.0);
            Color c = UsedPct > 85 ? Pal.Red : (UsedPct > 70 ? Pal.Amber : Pal.Cyan);
            using (Pen fg = new Pen(c, thick))
            {
                fg.StartCap = LineCap.Round;
                fg.EndCap = LineCap.Round;
                g.DrawArc(fg, arc, -90, sweep);
            }

            string pct = ((int)Math.Round(UsedPct)).ToString() + "%";
            Font pf = Pal.MNB(13f);
            Size psz = TextRenderer.MeasureText(pct, pf);
            Pal.Txt(g, pct, pf, cx - psz.Width / 2, cy - psz.Height / 2, Color.White);

            int tx = cx + size / 2 + Pal.X(16);
            Pal.Txt(g, "物理内存", Pal.UIF(9f), tx, cy - Pal.X(32), Pal.Dim);
            Pal.Txt(g, Line1, Pal.MNB(10f), tx, cy - Pal.X(10), Pal.Text);
            Pal.Txt(g, Line2, Pal.UIF(8.5f), tx, cy + Pal.X(13), Pal.Dim2);
        }
    }

    class DiskBars : Control
    {
        public class Item { public string Name; public double FreeGB; public double TotalGB; }

        public List<Item> Items = new List<Item>();

        public DiskBars()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Pal.Panel;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Pal.Panel);

            int y = Pal.X(2);
            int rowH = Pal.X(33);
            foreach (Item it in Items)
            {
                double used = it.TotalGB - it.FreeGB;
                double pct = it.TotalGB > 0 ? used / it.TotalGB : 0;
                double freePct = it.TotalGB > 0 ? it.FreeGB / it.TotalGB : 0;

                Color barColor = freePct < 0.12 ? Pal.Red : (freePct < 0.25 ? Pal.Amber : Pal.Cyan);

                Pal.Txt(g, it.Name, Pal.MNB(9f), Pal.X(14), y, Pal.Text);
                Pal.TxtR(g, it.FreeGB.ToString("F1") + " GB 可用", Pal.MN(8.5f),
                    Width - Pal.X(14), y + Pal.X(2), barColor);

                int by = y + Pal.X(25);
                int bw = Width - Pal.X(28);
                int bh = Math.Max(4, Pal.X(5));
                Rectangle track = new Rectangle(Pal.X(14), by, bw, bh);
                using (GraphicsPath tp = Pal.Round(track, bh / 2))
                using (SolidBrush tb3 = new SolidBrush(Color.FromArgb(24, 255, 255, 255)))
                    g.FillPath(tb3, tp);

                int fillW = (int)(bw * pct);
                if (fillW < 3) fillW = 3;
                Rectangle fill = new Rectangle(Pal.X(14), by, fillW, bh);
                using (GraphicsPath fp = Pal.Round(fill, bh / 2))
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new Rectangle(fill.X, fill.Y, Math.Max(fill.Width, 1), fill.Height),
                    Color.FromArgb(190, barColor), barColor, LinearGradientMode.Horizontal))
                    g.FillPath(lg, fp);

                y += rowH;
            }
        }
    }

    class NetCard : Control
    {
        public double Rx = 0;
        public double Tx = 0;
        public float[] Down = new float[45];
        public float[] Up = new float[45];

        public NetCard()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Pal.Panel;
        }

        float Norm(float v, float max)
        {
            if (max <= 1f) return 0f;
            return v / max;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Pal.Panel);

            Pal.Txt(g, "↓", Pal.UIF(10f), Pal.X(12), Pal.X(4), Pal.Cyan);
            Pal.Txt(g, Pal.Rate(Rx), Pal.MNB(13.5f), Pal.X(34), Pal.X(1), Pal.Cyan);

            Pal.Txt(g, "↑", Pal.UIF(10f), Pal.X(12), Pal.X(40), Pal.Violet);
            Pal.Txt(g, Pal.Rate(Tx), Pal.MN(10f), Pal.X(34), Pal.X(39), Pal.Violet);

            int padB = Pal.X(6);
            int top = (int)(Height * 0.5f);
            int gh = Height - top - padB;
            int gw = Width - Pal.X(20);
            int gx = Pal.X(12);
            if (gh < 10 || gw < 20) return;

            float maxV = 1024f;
            for (int i = 0; i < Down.Length; i++)
            {
                if (Down[i] > maxV) maxV = Down[i];
                if (Up[i] > maxV) maxV = Up[i];
            }

            using (Pen gp = new Pen(Color.FromArgb(18, 255, 255, 255), 1))
            {
                g.DrawLine(gp, gx, top, gx + gw, top);
                g.DrawLine(gp, gx, top + gh, gx + gw, top + gh);
            }

            DrawCurve(g, Down, gx, top, gw, gh, maxV, Pal.Cyan, 1.7f);
            DrawCurve(g, Up, gx, top, gw, gh, maxV, Pal.Violet, 1.2f);
        }

        void DrawCurve(Graphics g, float[] data, int x, int y, int w, int h, float maxV, Color c, float thick)
        {
            int n = data.Length;
            PointF[] pts = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                float v = Norm(data[i], maxV);
                if (v < 0) v = 0;
                if (v > 1) v = 1;
                pts[i] = new PointF(x + w * (float)i / (n - 1), y + h * (1f - v));
            }
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddLines(pts);
                gp.AddLine(pts[n - 1].X, y + h, pts[0].X, y + h);
                gp.CloseFigure();
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new Rectangle(x, y, Math.Max(w, 1), Math.Max(h, 1)),
                    Color.FromArgb(70, c), Color.FromArgb(0, c), LinearGradientMode.Vertical))
                    g.FillPath(lg, gp);
            }
            using (Pen p = new Pen(c, Math.Max(1f, thick * Pal.S)))
            {
                p.LineJoin = LineJoin.Round;
                g.DrawLines(p, pts);
            }
        }
    }

    class ProcList : Control
    {
        public class Item { public string Name; public double MB; }
        public List<Item> Items = new List<Item>();
        public int Selected = -1;

        public ProcList()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Pal.Panel;
        }

        public int RowHeight { get { return Pal.X(18); } }
        public int TopPad { get { return Pal.X(4); } }

        public int HitTest(int y)
        {
            int idx = (y - TopPad) / Math.Max(RowHeight, 1);
            if (idx >= 0 && idx < Items.Count) return idx;
            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Pal.Panel);
            if (Items.Count == 0) return;

            double max = Items[0].MB;
            int rowH = RowHeight;
            int y = TopPad;
            int barW = Pal.X(96);
            int barX = Width - Pal.X(186);
            int bh = Math.Max(4, Pal.X(5));

            for (int i = 0; i < Items.Count; i++)
            {
                Item it = Items[i];

                if (i == Selected)
                {
                    Rectangle sel = new Rectangle(Pal.X(6), y - Pal.X(1), Width - Pal.X(12), rowH);
                    using (GraphicsPath sp = Pal.Round(sel, 3))
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(26, Pal.Cyan)))
                        g.FillPath(sb, sp);
                }

                Pal.Txt(g, (i + 1).ToString("00"), Pal.MN(7.5f), Pal.X(12), y + Pal.X(3), Pal.Dim2);

                string nm = it.Name;
                if (nm.Length > 22) nm = nm.Substring(0, 21) + "…";
                Pal.Txt(g, nm, Pal.MN(9f), Pal.X(38), y + Pal.X(1),
                    i == Selected ? Color.White : Color.FromArgb(178, 191, 203));

                Rectangle track = new Rectangle(barX, y + Pal.X(6), barW, bh);
                using (GraphicsPath tp = Pal.Round(track, bh / 2))
                using (SolidBrush tb3 = new SolidBrush(Color.FromArgb(22, 255, 255, 255)))
                    g.FillPath(tb3, tp);

                int fw = (int)(barW * (it.MB / max));
                if (fw < 3) fw = 3;
                Rectangle fill = new Rectangle(barX, y + Pal.X(6), fw, bh);
                using (GraphicsPath fp = Pal.Round(fill, bh / 2))
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new Rectangle(fill.X, fill.Y, Math.Max(fill.Width, 1), fill.Height),
                    Color.FromArgb(80, 71, 85, 105), Pal.Cyan, LinearGradientMode.Horizontal))
                    g.FillPath(lg, fp);

                string val = it.MB >= 1024 ? (it.MB / 1024).ToString("F2") + " GB" : ((int)it.MB).ToString() + " MB";
                Pal.TxtR(g, val, Pal.MN(8.5f), Width - Pal.X(14), y + Pal.X(1), Pal.Dim);

                y += rowH;
            }
        }
    }

    class CardPanel : Panel
    {
        public string Idx = "";
        public string Title = "";
        public string SubText = "";
        Label lblIdx, lblTitle;
        int subX = 0;

        public CardPanel()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Pal.Panel;
            lblIdx = new Label();
            lblIdx.AutoSize = true;
            lblIdx.BackColor = Pal.Panel;
            lblIdx.ForeColor = Pal.Dim2;
            lblIdx.Font = Pal.MN(7.5f);
            Controls.Add(lblIdx);
            lblTitle = new Label();
            lblTitle.AutoSize = true;
            lblTitle.BackColor = Pal.Panel;
            lblTitle.ForeColor = Pal.Text;
            lblTitle.Font = Pal.UIB(10f);
            Controls.Add(lblTitle);
        }

        public void ApplyLabels()
        {
            lblIdx.Text = Idx;
            lblTitle.Text = Title;
            lblIdx.Location = new Point(Pal.X(15), Pal.X(13));
            lblTitle.Location = new Point(Pal.X(38), Pal.X(7));
            subX = lblTitle.Left + lblTitle.PreferredWidth + Pal.X(30);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Pal.Panel);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath gp = Pal.Round(r, Pal.X(10)))
            {
                using (SolidBrush b = new SolidBrush(Pal.Panel)) g.FillPath(b, gp);
                using (Pen pen = new Pen(Pal.Line, Math.Max(1f, Pal.S))) g.DrawPath(pen, gp);
            }

            if (SubText.Length > 0)
                Pal.Txt(g, SubText, Pal.MN(9f), subX, Pal.X(10), Pal.Dim);
        }
    }

    class StartupItem
    {
        public string Name;
        public string Command;
        public string Scope;
        public bool Enabled;
        public bool OrigEnabled;
    }

    class StartupForm : Form
    {
        List<StartupItem> items = new List<StartupItem>();
        Panel listPanel;
        Label lblStatus;
        Font fName, fSmall, fAlt, fTag, fCmd;
        bool hovX = false;

        const string BackupRoot = @"Software\SysPulse\DisabledStartup";

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int v = 1;
                DwmSetWindowAttribute(Handle, 20, ref v, 4);
                int cap = ColorTranslator.ToWin32(Pal.Bg);
                DwmSetWindowAttribute(Handle, 35, ref cap, 4);
            }
            catch { }
        }

        public StartupForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(Pal.X(740), Pal.X(556));
            BackColor = Pal.Bg;
            Text = "启动项管理";
            Font = Pal.UIF(9f);
            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs ke) { if (ke.KeyCode == Keys.Escape) Close(); };

            fName = Pal.UIF(9f);
            fSmall = Pal.UIF(8f);
            fAlt = Pal.MN(8f);
            fTag = Pal.UIF(8f);
            fCmd = Pal.MN(7.5f);

            Panel bar = new Panel();
            bar.Bounds = new Rectangle(0, 0, Pal.X(740), Pal.X(46));
            bar.BackColor = Pal.Bg;
            bar.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Pal.Bg);

                using (SolidBrush b = new SolidBrush(Pal.Violet))
                    g.FillRectangle(b, Pal.X(20), Pal.X(18), Pal.X(3), Pal.X(16));
                Pal.Txt(g, "启动项管理", Pal.UIB(11f), Pal.X(30), Pal.X(12), Pal.Text);

                Rectangle cr = CloseRect;
                if (hovX)
                {
                    using (GraphicsPath gp = Pal.Round(cr, Pal.X(5)))
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(150, 58, 48)))
                        g.FillPath(sb, gp);
                }
                int cxp = cr.X + cr.Width / 2;
                int cyp = cr.Y + cr.Height / 2;
                int arm = Math.Min(cr.Width, cr.Height) / 2 - Pal.X(9);
                if (arm < 3) arm = 3;
                using (Pen p = new Pen(hovX ? Color.White : Pal.Dim, Math.Max(1.4f, 1.5f * Pal.S)))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawLine(p, cxp - arm, cyp - arm, cxp + arm, cyp + arm);
                    g.DrawLine(p, cxp + arm, cyp - arm, cxp - arm, cyp + arm);
                }

                using (Pen lp = new Pen(Pal.Line, Math.Max(1f, Pal.S)))
                    g.DrawLine(lp, Pal.X(20), Pal.X(45), Pal.X(720), Pal.X(45));
            };
            bar.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                if (CloseRect.Contains(e.Location)) return;
                Native.ReleaseCapture();
                Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, Native.HT_CAPTION, 0);
            };
            bar.MouseMove += delegate(object s, MouseEventArgs e)
            {
                bool h = CloseRect.Contains(e.Location);
                if (h != hovX)
                {
                    hovX = h;
                    bar.Cursor = h ? Cursors.Hand : Cursors.Default;
                    bar.Invalidate();
                }
            };
            bar.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (CloseRect.Contains(e.Location)) Close();
            };
            Controls.Add(bar);

            Label title = new Label();
            title.AutoSize = false;
            title.Bounds = new Rectangle(Pal.X(20), Pal.X(62), Pal.X(620), Pal.X(32));
            title.ForeColor = Pal.Text;
            title.Font = Pal.UIB(13f);
            title.Text = "开机启动项";
            title.BackColor = Pal.Bg;
            Controls.Add(title);

            Label sub = new Label();
            sub.AutoSize = false;
            sub.Bounds = new Rectangle(Pal.X(20), Pal.X(96), Pal.X(620), Pal.X(24));
            sub.ForeColor = Pal.Dim;
            sub.Font = Pal.UIF(8.5f);
            sub.Text = "取消勾选 = 禁用该项（自动备份，可随时恢复），勾选 = 重新启用";
            sub.BackColor = Pal.Bg;
            Controls.Add(sub);

            listPanel = new Panel();
            listPanel.Bounds = new Rectangle(Pal.X(20), Pal.X(126), Pal.X(700), Pal.X(368));
            listPanel.BackColor = Pal.Panel;
            listPanel.Cursor = Cursors.Hand;
            listPanel.Paint += ListPaint;
            listPanel.MouseClick += delegate(object s, MouseEventArgs e)
            {
                int idx = (e.Y - Pal.X(8)) / Math.Max(Pal.X(50), 1);
                if (idx < 0 || idx >= items.Count) return;
                int rowTop = Pal.X(8) + idx * Pal.X(50);
                if (e.Y > rowTop + Pal.X(48)) return;
                items[idx].Enabled = !items[idx].Enabled;
                listPanel.Invalidate();
                UpdateStatus();
            };
            Controls.Add(listPanel);

            lblStatus = new Label();
            lblStatus.AutoSize = false;
            lblStatus.Bounds = new Rectangle(Pal.X(20), Pal.X(506), Pal.X(320), Pal.X(34));
            lblStatus.ForeColor = Pal.Dim2;
            lblStatus.Font = Pal.UIF(8.5f);
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblStatus.BackColor = Pal.Bg;
            Controls.Add(lblStatus);

            Panel btnApply = MakeDlgBtn("应用更改", 550, 502, 170, 40, Pal.Green,
                Color.FromArgb(42, 70, 60), Color.FromArgb(20, 34, 28),
                delegate { Apply(); });

            Panel btnClose = MakeDlgBtn("关闭", 456, 502, 84, 40, Pal.Dim,
                Pal.Line, Pal.Panel2,
                delegate { Close(); });

            LoadItems();
            RenderList();
        }

        Panel MakeDlgBtn(string txt, int x, int y, int w, int h, Color fg, Color border, Color hoverColor, EventHandler onClick)
        {
            Panel p = new Panel();
            p.Bounds = new Rectangle(Pal.X(x), Pal.X(y), Pal.X(w), Pal.X(h));
            p.BackColor = Pal.Panel;
            p.Cursor = Cursors.Hand;
            bool hov = false;
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, p.Width - 1, p.Height - 1);
                using (GraphicsPath gp = Pal.Round(r, Pal.X(6)))
                {
                    using (SolidBrush b = new SolidBrush(hov ? hoverColor : Pal.Panel)) g.FillPath(b, gp);
                    using (Pen pen = new Pen(border, Math.Max(1f, Pal.S))) g.DrawPath(pen, gp);
                }
                Font f = Pal.UIF(9.5f);
                int tw = Pal.TxtW(g, txt, f);
                int ty = (p.Height - f.Height) / 2;
                if (ty < 0) ty = 0;
                Pal.Txt(g, txt, f, (p.Width - tw) / 2, ty, fg);
                f.Dispose();
            };
            p.MouseEnter += delegate { hov = true; p.Invalidate(); };
            p.MouseLeave += delegate { hov = false; p.Invalidate(); };
            p.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) onClick(s, e);
            };
            Controls.Add(p);
            return p;
        }

        Rectangle CloseRect { get { return new Rectangle(Pal.X(686), Pal.X(9), Pal.X(38), Pal.X(30)); } }

        void ListPaint(object s, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Pal.Panel);

            int y = Pal.X(8);
            foreach (StartupItem it in items)
            {
                Rectangle box = new Rectangle(Pal.X(16), y + Pal.X(6), Pal.X(12), Pal.X(12));
                if (it.Enabled)
                {
                    using (GraphicsPath gp = Pal.Round(box, Pal.X(3)))
                    using (SolidBrush b = new SolidBrush(Pal.Cyan))
                        g.FillPath(b, gp);
                    int cx = box.X, cy = box.Y, cw = box.Width, ch = box.Height;
                    using (Pen p = new Pen(Pal.Bg, Math.Max(1.4f, 1.7f * Pal.S)))
                    {
                        p.StartCap = LineCap.Round;
                        p.EndCap = LineCap.Round;
                        g.DrawLine(p, cx + cw * 0.24f, cy + ch * 0.52f, cx + cw * 0.44f, cy + ch * 0.74f);
                        g.DrawLine(p, cx + cw * 0.44f, cy + ch * 0.74f, cx + cw * 0.78f, cy + ch * 0.26f);
                    }
                }
                else
                {
                    using (GraphicsPath gp = Pal.Round(box, Pal.X(3)))
                    using (Pen p = new Pen(Pal.Dim2, Math.Max(1f, 1.2f * Pal.S)))
                        g.DrawPath(p, gp);
                }

                Color nameColor = it.Enabled ? Color.FromArgb(214, 226, 236) : Pal.Dim2;

                string badge = it.Scope;
                int bw = Pal.TxtW(g, badge, fTag);
                int badgeX = listPanel.Width - Pal.X(14) - bw;

                // 名字在徽章左侧，先按 9pt 排，放不下缩到 8pt，再不行换紧凑字体
                int nameW = badgeX - Pal.X(40) - Pal.X(20);
                string nm = it.Name;
                Font fDraw = fName;
                if (Pal.TxtW(g, nm, fName) > nameW)
                {
                    if (Pal.TxtW(g, nm, fSmall) <= nameW) fDraw = fSmall;
                    else if (Pal.TxtW(g, nm, fAlt) <= nameW) fDraw = fAlt;
                    else
                    {
                        int hardW = nameW - Pal.X(14);
                        while (nm.Length > 1 && Pal.TxtW(g, nm, fAlt) > hardW)
                            nm = nm.Substring(0, nm.Length - 1);
                        nm = nm.TrimEnd() + "…";
                        fDraw = fAlt;
                    }
                }
                Pal.Txt(g, nm, fDraw, Pal.X(40), y, nameColor);
                Pal.Txt(g, badge, fTag, badgeX, y + Pal.X(3), Pal.Dim2);

                // 路径独享整行
                int cmdW = listPanel.Width - Pal.X(40) - Pal.X(16);
                string cmd = it.Command;
                while (cmd.Length > 1 && Pal.TxtW(g, cmd, fCmd) > cmdW)
                    cmd = cmd.Substring(0, cmd.Length - 1);
                if (cmd.Length < it.Command.Length) cmd = cmd.TrimEnd() + "…";
                Pal.Txt(g, cmd, fCmd, Pal.X(40), y + Pal.X(26), Pal.Dim2);

                y += Pal.X(50);
            }

            if (items.Count == 0)
                Pal.Txt(g, "没有找到任何启动项", fName, Pal.X(24), Pal.X(24), Pal.Dim2);

            Rectangle r = new Rectangle(0, 0, listPanel.Width - 1, listPanel.Height - 1);
            using (GraphicsPath gp = Pal.Round(r, Pal.X(8)))
            using (Pen p = new Pen(Pal.Line, 1))
                g.DrawPath(p, gp);
        }

        void LoadItems()
        {
            items.Clear();
            ReadRunKey(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Run", "用户");
            ReadRunKey(Registry.LocalMachine, @"Software\Microsoft\Windows\CurrentVersion\Run", "系统");
            ReadRunKey(Registry.LocalMachine, @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "系统32");
            ReadDisabled(Registry.CurrentUser, "用户");
            ReadDisabled(Registry.LocalMachine, "系统");
            ReadDisabled(Registry.LocalMachine, "系统32");
        }

        void ReadRunKey(RegistryKey root, string path, string scope)
        {
            try
            {
                using (RegistryKey k = root.OpenSubKey(path))
                {
                    if (k == null) return;
                    foreach (string name in k.GetValueNames())
                    {
                        StartupItem it = new StartupItem();
                        it.Name = name;
                        object v = k.GetValue(name);
                        it.Command = v == null ? "" : v.ToString();
                        it.Scope = scope;
                        it.Enabled = true;
                        it.OrigEnabled = true;
                        items.Add(it);
                    }
                }
            }
            catch { }
        }

        void ReadDisabled(RegistryKey root, string scope)
        {
            try
            {
                using (RegistryKey k = root.OpenSubKey(BackupRoot + "\\" + scope))
                {
                    if (k == null) return;
                    foreach (string name in k.GetValueNames())
                    {
                        StartupItem it = new StartupItem();
                        it.Name = name;
                        object v = k.GetValue(name);
                        it.Command = v == null ? "" : v.ToString();
                        it.Scope = scope;
                        it.Enabled = false;
                        it.OrigEnabled = false;
                        items.Add(it);
                    }
                }
            }
            catch { }
        }

        void RenderList()
        {
            listPanel.Controls.Clear();
            listPanel.Invalidate();
            UpdateStatus();
        }

        void UpdateStatus()
        {
            int changed = 0;
            foreach (StartupItem it in items) if (it.Enabled != it.OrigEnabled) changed++;
            lblStatus.Text = "共 " + items.Count + " 项，待更改 " + changed + " 项";
        }

        void Apply()
        {
            int changed = 0;
            foreach (StartupItem it in items) if (it.Enabled != it.OrigEnabled) changed++;
            if (changed == 0)
            {
                MessageBox.Show("没有需要应用的更改。", "SysPulse");
                return;
            }
            if (MessageBox.Show("将修改 " + changed + " 个启动项。\n禁用项会被备份，随时可以恢复。\n\n继续？",
                "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            int ok = 0, fail = 0;
            foreach (StartupItem it in items)
            {
                if (it.Enabled == it.OrigEnabled) continue;
                try
                {
                    RegistryKey root = (it.Scope == "用户") ? Registry.CurrentUser : Registry.LocalMachine;
                    string runPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
                    if (it.Scope == "系统32") runPath = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";

                    if (it.Enabled)
                    {
                        using (RegistryKey run = root.OpenSubKey(runPath, true))
                        {
                            if (run == null) throw new Exception("无法打开启动项注册表");
                            run.SetValue(it.Name, it.Command);
                        }
                        using (RegistryKey bak = root.OpenSubKey(BackupRoot + "\\" + it.Scope, true))
                        {
                            if (bak != null) bak.DeleteValue(it.Name, false);
                        }
                    }
                    else
                    {
                        using (RegistryKey run = root.OpenSubKey(runPath, true))
                        {
                            if (run != null) run.DeleteValue(it.Name, false);
                        }
                        using (RegistryKey bak = root.CreateSubKey(BackupRoot + "\\" + it.Scope))
                        {
                            if (bak != null) bak.SetValue(it.Name, it.Command);
                        }
                    }
                    ok++;
                }
                catch { fail++; }
            }

            MessageBox.Show("应用完成\n\n成功 " + ok + " 项，失败 " + fail + " 项" +
                (fail > 0 ? "\n\n失败通常是权限不足，试试以管理员身份运行。" : ""),
                "SysPulse", MessageBoxButtons.OK, MessageBoxIcon.Information);

            LoadItems();
            RenderList();
        }
    }

    class MainForm : Form
    {
        CpuGraph cpuGraph = new CpuGraph();
        MemRing memRing = new MemRing();
        DiskBars diskBars = new DiskBars();
        ProcList procList = new ProcList();
        NetCard netCard = new NetCard();

        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        Label lblCpuVal, lblHint;
        string txtUptime = "", txtStatus = "", txtClock = "";
        Button btnClean, btnRepair, btnScan, btnStartup;
        Panel header;
        CardPanel cardCpu, cardMem, cardDisk, cardProc, cardNet;

        long prevIdle = 0, prevKernel = 0, prevUser = 0;
        float cpuNow = 0f;
        DateTime bootTime = DateTime.Now;
        int tick = 0;
        bool hovClose = false, hovMin = false;
        bool scanning = false;
        List<ProcList.Item> procItems = new List<ProcList.Item>();

        long lastRx = -1, lastTx = -1;
        DateTime lastNetTime = DateTime.Now;

        public MainForm()
        {
            float sc = 1f;
            try
            {
                using (Graphics gg = Graphics.FromHwnd(IntPtr.Zero)) sc = gg.DpiX / 96f;
            }
            catch { sc = 1f; }
            if (sc < 1f) sc = 1f;
            if (sc > 3f) sc = 3f;
            Pal.S = sc;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Pal.X(1000), Pal.X(724));
            BackColor = Pal.Bg;
            Text = "SysPulse";
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs ke) { if (ke.KeyCode == Keys.Escape) Close(); };

            BuildUi();
            InitCounters();
            Thread.Sleep(280);
            SampleCpuTick();
            for (int j = 0; j < cpuGraph.Data.Length; j++) cpuGraph.Data[j] = cpuNow;
            Refresh1s();

            timer.Interval = 1000;
            timer.Tick += delegate { Refresh1s(); };
            timer.Start();
        }

        void InitCounters()
        {
            Native.FILETIME i, k, u;
            Native.GetSystemTimes(out i, out k, out u);
            prevIdle = Native.ToLong(i);
            prevKernel = Native.ToLong(k);
            prevUser = Native.ToLong(u);
            bootTime = DateTime.Now.AddMilliseconds(-(double)Native.GetTickCount64());
        }

        void SampleCpuTick()
        {
            Native.FILETIME i, k, u;
            if (!Native.GetSystemTimes(out i, out k, out u)) return;
            long idle = Native.ToLong(i);
            long kernel = Native.ToLong(k);
            long user = Native.ToLong(u);
            long dIdle = idle - prevIdle;
            long dKernel = kernel - prevKernel;
            long dUser = user - prevUser;
            long total = dKernel + dUser;
            if (total > 0)
            {
                float val = (float)(1.0 - (double)dIdle / (double)total) * 100f;
                if (val < 0) val = 0;
                if (val > 100) val = 100;
                cpuNow = val;
            }
            prevIdle = idle; prevKernel = kernel; prevUser = user;
        }

        void SampleNet()
        {
            long rx = 0, tx = 0;
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    try
                    {
                        IPv4InterfaceStatistics st = ni.GetIPv4Statistics();
                        rx += st.BytesReceived;
                        tx += st.BytesSent;
                    }
                    catch { }
                }
            }
            catch { }

            double dt = (DateTime.Now - lastNetTime).TotalSeconds;
            if (lastRx >= 0 && dt > 0.05)
            {
                double rxRate = (rx - lastRx) / dt;
                double txRate = (tx - lastTx) / dt;
                if (rxRate < 0) rxRate = 0;
                if (txRate < 0) txRate = 0;
                netCard.Rx = rxRate;
                netCard.Tx = txRate;

                for (int i = 0; i < netCard.Down.Length - 1; i++)
                {
                    netCard.Down[i] = netCard.Down[i + 1];
                    netCard.Up[i] = netCard.Up[i + 1];
                }
                netCard.Down[netCard.Down.Length - 1] = (float)rxRate;
                netCard.Up[netCard.Up.Length - 1] = (float)txRate;
                netCard.Invalidate();
            }
            lastRx = rx; lastTx = tx; lastNetTime = DateTime.Now;
        }

        CardPanel Card(int x, int y, int w, int h, string idx, string title)
        {
            CardPanel p = new CardPanel();
            p.Idx = idx;
            p.Title = title;
            p.Bounds = new Rectangle(Pal.X(x), Pal.X(y), Pal.X(w), Pal.X(h));
            p.ApplyLabels();
            Controls.Add(p);
            return p;
        }

        Rectangle RectClose { get { return new Rectangle(Pal.X(946), Pal.X(10), Pal.X(38), Pal.X(38)); } }
        Rectangle RectMin { get { return new Rectangle(Pal.X(904), Pal.X(10), Pal.X(38), Pal.X(38)); } }

        void BuildUi()
        {
            header = new Panel();
            header.Bounds = new Rectangle(0, 0, Pal.X(1000), Pal.X(58));
            header.BackColor = Pal.Bg;
            header.Paint += HeaderPaint;
            header.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (RectClose.Contains(e.Location) || RectMin.Contains(e.Location)) return;
                DragMove(s, e);
            };
            header.MouseMove += delegate(object s, MouseEventArgs e)
            {
                bool a = RectClose.Contains(e.Location);
                bool b = RectMin.Contains(e.Location);
                if (a != hovClose || b != hovMin)
                {
                    hovClose = a; hovMin = b;
                    header.Cursor = (a || b) ? Cursors.Hand : Cursors.Default;
                    header.Invalidate();
                }
            };
            header.MouseLeave += delegate
            {
                if (hovClose || hovMin) { hovClose = false; hovMin = false; header.Invalidate(); }
            };
            header.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (RectClose.Contains(e.Location)) Close();
                else if (RectMin.Contains(e.Location)) WindowState = FormWindowState.Minimized;
            };
            Controls.Add(header);

            cardCpu = Card(20, 70, 618, 300, "01", "CPU 实时负载");
            cardCpu.SubText = "Ryzen 7 4800U";
            cardCpu.ApplyLabels();
            cpuGraph.Bounds = new Rectangle(Pal.X(12), Pal.X(46), Pal.X(594), Pal.X(242));
            cardCpu.Controls.Add(cpuGraph);

            lblCpuVal = new Label();
            lblCpuVal.AutoSize = false;
            lblCpuVal.ForeColor = Pal.Cyan;
            lblCpuVal.BackColor = Pal.Panel;
            lblCpuVal.Font = Pal.MNB(12f);
            lblCpuVal.TextAlign = ContentAlignment.MiddleRight;
            lblCpuVal.UseCompatibleTextRendering = true;
            int cpuLblH = (int)Math.Ceiling(lblCpuVal.Font.Height / Pal.S) + 4;
            lblCpuVal.Bounds = new Rectangle(Pal.X(410), Pal.X(1), Pal.X(192), Pal.X(cpuLblH));
            lblCpuVal.Text = "--";
            cardCpu.Controls.Add(lblCpuVal);
            lblCpuVal.BringToFront();

            cardMem = Card(650, 70, 330, 150, "02", "内存");
            memRing.Bounds = new Rectangle(Pal.X(6), Pal.X(36), Pal.X(318), Pal.X(106));
            cardMem.Controls.Add(memRing);

            cardDisk = Card(650, 228, 330, 142, "03", "磁盘");
            diskBars.Bounds = new Rectangle(Pal.X(8), Pal.X(38), Pal.X(314), Pal.X(100));
            cardDisk.Controls.Add(diskBars);

            cardProc = Card(20, 386, 696, 194, "04", "内存占用 TOP 8    双击结束进程");
            procList.Bounds = new Rectangle(Pal.X(12), Pal.X(32), Pal.X(672), Pal.X(158));
            procList.MouseClick += delegate(object s, MouseEventArgs e)
            {
                int i = procList.HitTest(e.Y);
                if (i != procList.Selected) { procList.Selected = i; procList.Invalidate(); }
            };
            procList.MouseDoubleClick += delegate(object s, MouseEventArgs e)
            {
                int i = procList.HitTest(e.Y);
                if (i >= 0 && i < procItems.Count) KillProc(procItems[i].Name);
            };
            cardProc.Controls.Add(procList);

            cardNet = Card(730, 386, 250, 194, "05", "网络速率");
            netCard.Bounds = new Rectangle(Pal.X(8), Pal.X(32), Pal.X(234), Pal.X(156));
            cardNet.Controls.Add(netCard);

            btnClean = MakeWideBtn("清理临时文件", 20, 592, 118, Pal.Cyan,
                Color.FromArgb(42, 58, 76), Color.FromArgb(22, 30, 40));
            btnClean.Click += delegate { CleanTemp(); };

            btnRepair = MakeWideBtn("Win11 升级修复", 0, 592, 132, Pal.Amber,
                Color.FromArgb(62, 52, 28), Color.FromArgb(30, 26, 16));
            btnRepair.Left = btnClean.Right + Pal.X(6);
            btnRepair.Click += delegate { RepairWin11(); };

            btnScan = MakeWideBtn("磁盘空间分析", 0, 592, 112, Pal.Green,
                Color.FromArgb(32, 56, 40), Color.FromArgb(18, 32, 22));
            btnScan.Left = btnRepair.Right + Pal.X(6);
            btnScan.Click += delegate { ScanDisk(); };

            btnStartup = MakeWideBtn("启动项管理", 0, 592, 100, Pal.Violet,
                Color.FromArgb(48, 42, 68), Color.FromArgb(26, 22, 40));
            btnStartup.Left = btnScan.Right + Pal.X(6);
            btnStartup.Click += delegate
            {
                using (StartupForm f = new StartupForm()) f.ShowDialog(this);
            };

            lblHint = new Label();
            lblHint.AutoSize = false;
            lblHint.Bounds = new Rectangle(0, Pal.X(596), Pal.X(110), Pal.X(24));
            lblHint.BackColor = Pal.Bg;
            lblHint.ForeColor = Pal.Amber;
            lblHint.Font = Pal.UIF(8.5f);
            lblHint.TextAlign = ContentAlignment.MiddleRight;
            lblHint.Text = "";
            Controls.Add(lblHint);
            lblHint.Left = Pal.X(976) - lblHint.Width;
        }

        Button MakeWideBtn(string txt, int x, int y, int minW, Color fg, Color border, Color hover)
        {
            Button b = new Button();
            b.Text = txt;
            Font f = Pal.UIB(9f);
            int tw = 0;
            try { using (Graphics g = CreateGraphics()) tw = TextRenderer.MeasureText(g, txt, f).Width; }
            catch { tw = Pal.X(txt.Length * 16); }
            int w = Math.Max(Pal.X(minW), tw + Pal.X(24));
            b.Bounds = new Rectangle(Pal.X(x), Pal.X(y), w, Pal.X(32));
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = border;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = hover;
            b.BackColor = Pal.Panel;
            b.ForeColor = fg;
            b.Font = f;
            b.Cursor = Cursors.Hand;
            Controls.Add(b);
            return b;
        }

        void HeaderPaint(object s, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Pal.Bg);

            int dp = Pal.X(7);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(42, Pal.Green)))
                g.FillEllipse(b, Pal.X(18), Pal.X(22), dp * 2 - 1, dp * 2 - 1);
            using (SolidBrush b = new SolidBrush(Pal.Green))
                g.FillEllipse(b, Pal.X(21), Pal.X(25), dp, dp);

            Font bf = Pal.MNB(12.5f);
            Pal.Txt(g, "SYSPULSE", bf, Pal.X(40), Pal.X(16), Pal.Cyan);
            int bw = Pal.TxtW(g, "SYSPULSE", bf);
            Pal.Txt(g, "v3", Pal.MN(8f), Pal.X(40) + bw + Pal.X(6), Pal.X(23), Pal.Dim2);

            Pal.TxtR(g, "LAPTOP-20H50F77   ·   WIN 10 22H2   ·   R7 4800U",
                Pal.MN(8.5f), Pal.X(890), Pal.X(22), Pal.Dim2);

            Rectangle rm = RectMin;
            if (hovMin)
            {
                using (GraphicsPath gp = Pal.Round(rm, Pal.X(5)))
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(32, 42, 54)))
                    g.FillPath(sb, gp);
            }
            int mc = rm.X + rm.Width / 2;
            int mcy = rm.Y + rm.Height / 2;
            int half = Pal.X(8);
            using (Pen mp = new Pen(hovMin ? Color.White : Pal.Dim, Math.Max(1.4f, 1.4f * Pal.S)))
            {
                mp.StartCap = LineCap.Round;
                mp.EndCap = LineCap.Round;
                g.DrawLine(mp, mc - half, mcy, mc + half, mcy);
            }

            // 关闭：正方形叉号，严格等宽等高
            Rectangle rc = RectClose;
            if (hovClose)
            {
                using (GraphicsPath gp = Pal.Round(rc, Pal.X(5)))
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(150, 58, 48)))
                    g.FillPath(sb, gp);
            }
            int ccx = rc.X + rc.Width / 2;
            int ccy = rc.Y + rc.Height / 2;
            int arm = Math.Min(rc.Width, rc.Height) / 2 - Pal.X(9);
            if (arm < 3) arm = 3;
            using (Pen cp = new Pen(hovClose ? Color.White : Pal.Dim, Math.Max(1.5f, 1.6f * Pal.S)))
            {
                cp.StartCap = LineCap.Round;
                cp.EndCap = LineCap.Round;
                g.DrawLine(cp, ccx - arm, ccy - arm, ccx + arm, ccy + arm);
                g.DrawLine(cp, ccx + arm, ccy - arm, ccx - arm, ccy + arm);
            }

            int ly = Pal.X(56);
            using (Pen p = new Pen(Pal.Line, Math.Max(1f, Pal.S)))
                g.DrawLine(p, Pal.X(20), ly, Pal.X(980), ly);
            using (LinearGradientBrush lg = new LinearGradientBrush(
                new Rectangle(Pal.X(20), ly, Pal.X(300), 1),
                Pal.Cyan, Color.FromArgb(0, Pal.Cyan), LinearGradientMode.Horizontal))
                g.DrawLine(new Pen(lg, Math.Max(1f, Pal.S)), Pal.X(20), ly, Pal.X(320), ly);
        }

        void DragMove(object s, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Native.ReleaseCapture();
                Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, Native.HT_CAPTION, 0);
            }
        }

        void Refresh1s()
        {
            tick++;
            SampleCpuTick();
            SampleNet();

            float[] d = cpuGraph.Data;
            for (int j = 0; j < d.Length - 1; j++) d[j] = d[j + 1];
            d[d.Length - 1] = cpuNow;
            cpuGraph.Invalidate();

            lblCpuVal.Text = cpuNow.ToString("F0") + " %";
            lblCpuVal.ForeColor = cpuNow > 80 ? Pal.Red : (cpuNow > 50 ? Pal.Amber : Pal.Cyan);

            Native.MEMORYSTATUSEX ms = new Native.MEMORYSTATUSEX();
            if (Native.GlobalMemoryStatusEx(ms))
            {
                double totalGB = ms.ullTotalPhys / 1024.0 / 1024.0 / 1024.0;
                double availGB = ms.ullAvailPhys / 1024.0 / 1024.0 / 1024.0;
                double usedGB = totalGB - availGB;
                memRing.UsedPct = totalGB > 0 ? usedGB / totalGB * 100.0 : 0;
                memRing.Line1 = usedGB.ToString("F1") + " / " + totalGB.ToString("F1") + " GB";
                memRing.Line2 = "可用 " + availGB.ToString("F1") + " GB";
                memRing.Invalidate();
            }

            List<DiskBars.Item> dl = new List<DiskBars.Item>();
            try
            {
                List<DriveInfo> drives = new List<DriveInfo>(DriveInfo.GetDrives());
                drives.Sort(delegate(DriveInfo a, DriveInfo b) { return string.Compare(a.Name, b.Name); });
                foreach (DriveInfo dr in drives)
                {
                    if (dr.DriveType != DriveType.Fixed) continue;
                    try
                    {
                        if (!dr.IsReady) continue;
                        DiskBars.Item it = new DiskBars.Item();
                        it.Name = dr.Name.Substring(0, 2);
                        it.FreeGB = dr.TotalFreeSpace / 1024.0 / 1024.0 / 1024.0;
                        it.TotalGB = dr.TotalSize / 1024.0 / 1024.0 / 1024.0;
                        dl.Add(it);
                    }
                    catch { }
                }
            }
            catch { }
            diskBars.Items = dl;
            diskBars.Invalidate();

            List<ProcList.Item> pl = new List<ProcList.Item>();
            int procCount = 0;
            try
            {
                Process[] ps = Process.GetProcesses();
                procCount = ps.Length;
                Dictionary<string, double> agg = new Dictionary<string, double>();
                foreach (Process p in ps)
                {
                    try
                    {
                        double mb = p.WorkingSet64 / 1024.0 / 1024.0;
                        string nm = p.ProcessName;
                        if (agg.ContainsKey(nm)) agg[nm] += mb; else agg[nm] = mb;
                    }
                    catch { }
                    finally { try { p.Dispose(); } catch { } }
                }
                foreach (KeyValuePair<string, double> kv in agg)
                {
                    ProcList.Item it = new ProcList.Item();
                    it.Name = kv.Key;
                    it.MB = kv.Value;
                    pl.Add(it);
                }
                pl.Sort(delegate(ProcList.Item a, ProcList.Item b) { return b.MB.CompareTo(a.MB); });
                while (pl.Count > 8) pl.RemoveAt(pl.Count - 1);
            }
            catch { }
            procItems = pl;
            procList.Items = pl;
            procList.Invalidate();

            TimeSpan up = DateTime.Now - bootTime;
            txtUptime = string.Format("UPTIME   {0}d {1}h {2}m        PID {3}        .NET Framework 4.0",
                up.Days, up.Hours, up.Minutes, Process.GetCurrentProcess().Id);

            txtStatus = "进程 " + procCount + "        采样 " + tick + " 次        kernel32 直采";
            txtClock = DateTime.Now.ToString("yyyy-MM-dd    HH:mm:ss");

            Invalidate(new Rectangle(0, Pal.X(632), Width, Pal.X(68)));
        }

        void KillProc(string name)
        {
            string[] protect = { "explorer", "csrss", "winlogon", "services", "lsass", "svchost",
                                 "System", "Idle", "smss", "wininit", "fontdrvhost", "dwm" };
            foreach (string p in protect)
            {
                if (string.Equals(p, name, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("「" + name + "」是系统关键进程，不允许在此结束。", "SysPulse",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }
            if (MessageBox.Show("确定结束进程 " + name + " ？\n未保存的数据可能丢失。", "结束进程",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            int ok = 0, fail = 0;
            foreach (Process p in Process.GetProcessesByName(name))
            {
                try { p.Kill(); ok++; }
                catch { fail++; }
                finally { try { p.Dispose(); } catch { } }
            }
            if (fail > 0) MessageBox.Show("结束 " + ok + " 个，失败 " + fail + " 个（权限不足或受保护）", "SysPulse");
            Refresh1s();
        }

        void CleanTemp()
        {
            long freed = 0;
            int ok = 0, fail = 0;
            Cursor = Cursors.WaitCursor;
            string[] dirs = { Path.GetTempPath(), @"C:\Windows\Temp" };
            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                try
                {
                    foreach (string f in Directory.GetFiles(dir))
                    {
                        try { FileInfo fi = new FileInfo(f); long s = fi.Length; fi.Delete(); freed += s; ok++; }
                        catch { fail++; }
                    }
                    foreach (string sub in Directory.GetDirectories(dir))
                    {
                        try { Directory.Delete(sub, true); ok++; }
                        catch { fail++; }
                    }
                }
                catch { }
            }
            Cursor = Cursors.Default;
            MessageBox.Show("清理完成\n\n删除 " + ok + " 项       跳过 " + fail + " 项\n释放空间约 " +
                (freed / 1024.0 / 1024.0).ToString("F1") + " MB",
                "SysPulse", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Refresh1s();
        }

        static bool IsAdmin()
        {
            try
            {
                WindowsIdentity wi = WindowsIdentity.GetCurrent();
                WindowsPrincipal wp = new WindowsPrincipal(wi);
                return wp.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        void RelaunchAsAdmin()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath);
                psi.Verb = "runas";
                psi.UseShellExecute = true;
                Process.Start(psi);
                Close();
            }
            catch { MessageBox.Show("提权失败，已取消。", "SysPulse"); }
        }

        void RepairWin11()
        {
            if (!IsAdmin())
            {
                DialogResult r = MessageBox.Show(
                    "修复 Windows 更新需要管理员权限。\n\n是否以管理员身份重新启动 SysPulse？",
                    "需要提权", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r == DialogResult.Yes) RelaunchAsAdmin();
                return;
            }

            DialogResult ok = MessageBox.Show(
                "即将执行以下操作：\n\n" +
                "1.  停止 Windows 更新相关服务\n" +
                "2.  清理升级残留目录 $WINDOWS.~BT\n" +
                "3.  重置更新缓存 SoftwareDistribution\n" +
                "4.  重置证书缓存 Catroot2\n" +
                "5.  重新启动更新服务\n" +
                "6.  检测组件事务挂起状态\n\n" +
                "不会删除任何个人文件，但会需要重启系统。继续？",
                "Win11 升级修复", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (ok != DialogResult.Yes) return;

            Cursor = Cursors.WaitCursor;
            btnRepair.Enabled = false;
            StringBuilder log = new StringBuilder();
            log.AppendLine("=== Win11 升级修复日志 ===");
            log.AppendLine();

            log.AppendLine("[1] 停止更新服务");
            Svc("wuauserv", false, log);
            Svc("bits", false, log);
            Svc("usosvc", false, log);
            Svc("dosvc", false, log);

            log.AppendLine();
            log.AppendLine("[2] 清理升级残留");
            DelDir(@"C:\$WINDOWS.~BT", log);
            DelDir(@"C:\$WINDOWS.~WS", log);
            DelDir(@"C:\Windows.old", log);

            log.AppendLine();
            log.AppendLine("[3] 重置更新缓存");
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            RenameDir(@"C:\Windows\SoftwareDistribution", "SoftwareDistribution.bak-" + stamp, log);
            RenameDir(@"C:\Windows\System32\catroot2", "catroot2.bak-" + stamp, log);

            log.AppendLine();
            log.AppendLine("[4] 重新启动更新服务");
            Svc("wuauserv", true, log);
            Svc("bits", true, log);
            Svc("usosvc", true, log);
            Svc("dosvc", true, log);

            log.AppendLine();
            log.AppendLine("[5] 组件事务状态");
            bool cbs = false;
            try
            {
                cbs = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing",
                    "RebootPending", null) != null;
            }
            catch { }
            log.AppendLine("  RebootPending = " + (cbs ? "True  （仍有挂起操作）" : "False"));

            log.AppendLine();
            log.AppendLine("=== 完成 ===");
            log.AppendLine(cbs ? "请立即重启，挂起事务会在重启时收尾。" : "环境已刷新，可重新检测更新。");

            Cursor = Cursors.Default;
            btnRepair.Enabled = true;

            MessageBox.Show(log.ToString(), "修复完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Refresh1s();
        }

        void Svc(string name, bool start, StringBuilder log)
        {
            try
            {
                ServiceController sc = new ServiceController(name);
                if (start)
                {
                    if (sc.Status != ServiceControllerStatus.Running)
                    {
                        sc.Start();
                        sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(15));
                        log.AppendLine("  [启动] " + name);
                    }
                    else log.AppendLine("  [运行中] " + name);
                }
                else
                {
                    if (sc.Status != ServiceControllerStatus.Stopped)
                    {
                        sc.Stop();
                        sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
                        log.AppendLine("  [停止] " + name);
                    }
                    else log.AppendLine("  [已停止] " + name);
                }
                sc.Dispose();
            }
            catch (Exception ex)
            {
                log.AppendLine("  [失败] " + name + "  " + ex.Message);
            }
        }

        long DirSize(string path)
        {
            long total = 0;
            try
            {
                foreach (string f in Directory.GetFiles(path))
                {
                    try { total += new FileInfo(f).Length; } catch { }
                }
                foreach (string d in Directory.GetDirectories(path))
                {
                    try { total += DirSize(d); } catch { }
                }
            }
            catch { }
            return total;
        }

        void DelDir(string path, StringBuilder log)
        {
            if (!Directory.Exists(path))
            {
                log.AppendLine("  [跳过] " + path + "  不存在");
                return;
            }
            long size = DirSize(path);
            try
            {
                Directory.Delete(path, true);
                log.AppendLine("  [删除] " + path + "  释放 " + (size / 1024.0 / 1024.0 / 1024.0).ToString("F2") + " GB");
            }
            catch (Exception ex)
            {
                log.AppendLine("  [失败] " + path + "  " + ex.Message);
            }
        }

        void RenameDir(string path, string newName, StringBuilder log)
        {
            if (!Directory.Exists(path))
            {
                log.AppendLine("  [跳过] " + path + "  不存在");
                return;
            }
            try
            {
                string parent = Path.GetDirectoryName(path);
                string target = Path.Combine(parent, newName);
                if (Directory.Exists(target)) Directory.Delete(target, true);
                Directory.Move(path, target);
                log.AppendLine("  [重置] " + Path.GetFileName(path) + "  →  " + newName);
            }
            catch (Exception ex)
            {
                log.AppendLine("  [失败] " + Path.GetFileName(path) + "  " + ex.Message);
            }
        }

        void ScanDisk()
        {
            if (scanning) return;
            scanning = true;
            Cursor = Cursors.WaitCursor;
            btnScan.Enabled = false;
            lblHint.Text = "扫描中…";

            Thread t = new Thread(delegate()
            {
                List<KeyValuePair<string, long>> res = new List<KeyValuePair<string, long>>();
                try
                {
                    foreach (string d in Directory.GetDirectories(@"C:\"))
                    {
                        long sz = DirSize(d);
                        res.Add(new KeyValuePair<string, long>(Path.GetFileName(d), sz));
                    }
                }
                catch { }
                res.Sort(delegate(KeyValuePair<string, long> a, KeyValuePair<string, long> b)
                {
                    return b.Value.CompareTo(a.Value);
                });
                try { Invoke((MethodInvoker)delegate { ShowScan(res); }); }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }

        void ShowScan(List<KeyValuePair<string, long>> res)
        {
            scanning = false;
            Cursor = Cursors.Default;
            btnScan.Enabled = true;
            lblHint.Text = "";

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("C 盘目录占用  TOP 12");
            sb.AppendLine("─────────────────────────────");
            long total = 0;
            int shown = 0;
            foreach (KeyValuePair<string, long> kv in res)
            {
                total += kv.Value;
                if (shown >= 12) continue;
                string unit;
                double v;
                if (kv.Value >= 1073741824L) { v = kv.Value / 1073741824.0; unit = " GB"; }
                else { v = kv.Value / 1048576.0; unit = " MB"; }
                sb.AppendLine(kv.Key.PadRight(22) + v.ToString("F2").PadLeft(9) + unit);
                shown++;
            }
            sb.AppendLine("─────────────────────────────");
            sb.AppendLine("合计   " + (total / 1073741824.0).ToString("F2") + " GB");

            MessageBox.Show(sb.ToString(), "磁盘空间分析", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.Clear(Pal.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Pen p = new Pen(Pal.Line, Math.Max(1f, Pal.S)))
                g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);

            if (txtUptime.Length > 0)
                Pal.Txt(g, txtUptime, Pal.MNB(8.5f), Pal.X(22), Pal.X(634), Pal.Dim2);

            if (txtStatus.Length > 0)
            {
                Pal.Txt(g, "●", Pal.UIF(9f), Pal.X(20), Pal.X(682), Pal.Green);
                Pal.Txt(g, txtStatus, Pal.UIB(8.5f), Pal.X(42), Pal.X(680), Pal.Green);
            }

            if (txtClock.Length > 0)
                Pal.TxtR(g, txtClock, Pal.MNB(9f), Pal.X(978), Pal.X(633), Pal.Dim);
        }
    }
}
