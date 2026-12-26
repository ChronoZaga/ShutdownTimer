using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("ShutdownTimer")]
[assembly: AssemblyProduct("ShutdownTimer")]
[assembly: AssemblyDescription("Schedule, reschedule or cancel a Windows shutdown")]
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace ShutdownTimer
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            try { Native.SetProcessDPIAware(); }
            catch { }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ShutdownForm());
        }
    }

    static class Native
    {
        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern uint PrivateExtractIcons(string file, int index, int cx, int cy,
            IntPtr[] icons, int[] ids, uint count, uint flags);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr icon);
    }

    static class Dpi
    {
        private static readonly float Scale = GetScale();

        private static float GetScale()
        {
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                    return g.DpiX / 96F;
            }
            catch
            {
                return 1F;
            }
        }

        public static int S(int pixels)
        {
            return (int)Math.Round(pixels * Scale);
        }
    }

    class Palette
    {
        public bool Dark;
        public Color Content, Footer, FooterLine, Text, Muted;
        public Color InputBack, InputBorder, InputBottom;
        public Color ButtonBack, ButtonHover, ButtonPressed, ButtonBorder;
        public Color Accent, AccentHover, AccentPressed, AccentText;
    }

    static class Theme
    {
        public static Palette Current = Build();

        public static void Refresh()
        {
            Current = Build();
        }

        private static Palette Build()
        {
            bool dark = IsDark();
            Palette p = new Palette();
            p.Dark = dark;

            if (dark)
            {
                p.Content = Hex("#2B2B2B");
                p.Footer = Hex("#202020");
                p.FooterLine = Hex("#1A1A1A");
                p.Text = Hex("#FFFFFF");
                p.Muted = Hex("#C5C5C5");
                p.InputBack = Hex("#333333");
                p.InputBorder = Hex("#3F3F3F");
                p.InputBottom = Hex("#9A9A9A");
                p.ButtonBack = Hex("#373737");
                p.ButtonHover = Hex("#3D3D3D");
                p.ButtonPressed = Hex("#303030");
                p.ButtonBorder = Hex("#454545");
                p.Accent = AccentShade(1, Hex("#60CDFF"));
                p.AccentText = Hex("#000000");
            }
            else
            {
                p.Content = Hex("#FFFFFF");
                p.Footer = Hex("#F3F3F3");
                p.FooterLine = Hex("#E5E5E5");
                p.Text = Hex("#1B1B1B");
                p.Muted = Hex("#5F5F5F");
                p.InputBack = Hex("#FFFFFF");
                p.InputBorder = Hex("#D1D1D1");
                p.InputBottom = Hex("#8A8A8A");
                p.ButtonBack = Hex("#FDFDFD");
                p.ButtonHover = Hex("#F5F5F5");
                p.ButtonPressed = Hex("#EDEDED");
                p.ButtonBorder = Hex("#D1D1D1");
                p.Accent = AccentShade(4, Hex("#005FB8"));
                p.AccentText = Hex("#FFFFFF");
            }

            p.AccentHover = Blend(p.Accent, p.Footer, 0.10F);
            p.AccentPressed = Blend(p.Accent, p.Footer, 0.22F);
            return p;
        }

        private static bool IsDark()
        {
            try
            {
                object value = Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme", 1);
                return value is int && (int)value == 0;
            }
            catch
            {
                return false;
            }
        }

        private static Color AccentShade(int index, Color fallback)
        {
            try
            {
                byte[] shades = Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent",
                    "AccentPalette", null) as byte[];
                if (shades != null && shades.Length >= 32)
                    return Color.FromArgb(shades[index * 4], shades[index * 4 + 1], shades[index * 4 + 2]);
            }
            catch
            {
            }
            return fallback;
        }

        public static void SetTitleBar(IntPtr hwnd, bool dark)
        {
            try
            {
                int on = dark ? 1 : 0;
                if (Native.DwmSetWindowAttribute(hwnd, 20, ref on, 4) != 0)
                    Native.DwmSetWindowAttribute(hwnd, 19, ref on, 4);

                Native.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0020);
            }
            catch
            {
            }
        }

        public static Color Hex(string hex)
        {
            return ColorTranslator.FromHtml(hex);
        }

        public static Color Blend(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static GraphicsPath Rounded(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            if (d <= 0)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class RoundButton : Button
    {
        public bool Primary;
        private bool hover;
        private bool down;

        public RoundButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { down = true; Invalidate(); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            down = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Theme.Current;
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : p.Footer);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color fill, text;
            if (Primary)
            {
                fill = down ? p.AccentPressed : hover ? p.AccentHover : p.Accent;
                text = p.AccentText;
            }
            else
            {
                fill = down ? p.ButtonPressed : hover ? p.ButtonHover : p.ButtonBack;
                text = down ? p.Muted : p.Text;
            }

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.Rounded(r, Dpi.S(4)))
            {
                using (SolidBrush b = new SolidBrush(fill))
                    g.FillPath(b, path);
                if (!Primary)
                    using (Pen pen = new Pen(p.ButtonBorder))
                        g.DrawPath(pen, path);
            }

            if (Focused && ShowFocusCues)
            {
                int w = Math.Max(2, Dpi.S(2));
                Rectangle f = Rectangle.Inflate(r, -w / 2, -w / 2);
                using (GraphicsPath path = Theme.Rounded(f, Dpi.S(4)))
                using (Pen pen = new Pen(p.Text, w))
                    g.DrawPath(pen, path);
            }

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    public class ThemedCheckBox : CheckBox
    {
        private bool hover;

        public ThemedCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoSize = false;
        }

        private static int BoxSize
        {
            get { return Dpi.S(18); }
        }

        public void FitToText()
        {
            Size text = TextRenderer.MeasureText(Text, Font);
            Size = new Size(BoxSize + Dpi.S(8) + text.Width + Dpi.S(4), Math.Max(BoxSize, text.Height) + Dpi.S(6));
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Theme.Current;
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : p.Content);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int size = BoxSize;
            Rectangle r = new Rectangle(Dpi.S(1), (Height - size) / 2, size - 1, size - 1);
            using (GraphicsPath path = Theme.Rounded(r, Dpi.S(4)))
            {
                Color fill = Checked ? (hover ? p.AccentHover : p.Accent) : (hover ? p.ButtonHover : p.InputBack);
                using (SolidBrush b = new SolidBrush(fill))
                    g.FillPath(b, path);
                if (!Checked)
                    using (Pen pen = new Pen(p.InputBottom))
                        g.DrawPath(pen, path);
            }

            if (Checked)
            {
                PointF[] tick =
                {
                    new PointF(r.X + r.Width * 0.24F, r.Y + r.Height * 0.52F),
                    new PointF(r.X + r.Width * 0.43F, r.Y + r.Height * 0.71F),
                    new PointF(r.X + r.Width * 0.77F, r.Y + r.Height * 0.32F)
                };
                using (Pen pen = new Pen(p.AccentText, Math.Max(1.5F, Dpi.S(2))))
                    g.DrawLines(pen, tick);
            }

            if (Focused && ShowFocusCues)
            {
                Rectangle f = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath path = Theme.Rounded(f, Dpi.S(4)))
                using (Pen pen = new Pen(p.Text))
                    g.DrawPath(pen, path);
            }

            int x = r.Right + Dpi.S(8);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, Width - x, Height), p.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    public class InputBox : Control
    {
        public readonly TextBox Box = new TextBox();
        private bool focused;

        public InputBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Box.BorderStyle = BorderStyle.None;
            Box.AutoSize = false;
            Box.Enter += delegate { focused = true; Invalidate(); };
            Box.Leave += delegate { focused = false; Invalidate(); };
            Controls.Add(Box);
        }

        public int PreferredBoxHeight
        {
            get { return TextHeight + Dpi.S(14); }
        }

        private int TextHeight
        {
            get { return Font.Height + Dpi.S(4); }
        }

        public void ApplyColors()
        {
            Palette p = Theme.Current;
            Box.BackColor = p.InputBack;
            Box.ForeColor = p.Text;
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            Box.Font = Font;
            base.OnFontChanged(e);
            PerformLayout();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int x = Dpi.S(11);
            int h = TextHeight;
            Box.SetBounds(x, (Height - h) / 2 + Dpi.S(1), Math.Max(1, Width - 2 * x), h);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Box.Focus();
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Theme.Current;
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : p.Content);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.Rounded(r, Dpi.S(4)))
            {
                using (SolidBrush b = new SolidBrush(p.InputBack))
                    g.FillPath(b, path);
                using (Pen pen = new Pen(p.InputBorder))
                    g.DrawPath(pen, path);

                int line = focused ? Math.Max(2, Dpi.S(2)) : Math.Max(1, Dpi.S(1));
                g.SetClip(path);
                using (SolidBrush b = new SolidBrush(focused ? p.Accent : p.InputBottom))
                    g.FillRectangle(b, 0, Height - line, Width, line);
                g.ResetClip();
            }
        }
    }

    public class FooterPanel : Panel
    {
        public FooterPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(Theme.Current.FooterLine))
                e.Graphics.DrawLine(pen, 0, 0, Width, 0);
        }
    }

    public class ThemedForm : Form
    {
        private const int WM_SETTINGCHANGE = 0x001A;

        private readonly List<IDisposable> owned = new List<IDisposable>();

        public ThemedForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            Font = Own(new Font("Segoe UI", 10F));
            Opacity = 0.99;
        }

        protected T Own<T>(T item) where T : IDisposable
        {
            owned.Add(item);
            return item;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                foreach (IDisposable item in owned)
                    item.Dispose();
                owned.Clear();
            }
        }

        protected static int S(int pixels)
        {
            return Dpi.S(pixels);
        }

        protected Label MakeLabel(string text, bool muted, Font font)
        {
            Label l = new Label();
            l.AutoSize = true;
            l.Text = text;
            l.Font = font != null ? font : Font;
            l.Tag = muted ? "muted" : null;
            return l;
        }

        protected RoundButton MakeButton(string text, bool primary)
        {
            RoundButton b = new RoundButton();
            b.Text = text;
            b.Primary = primary;
            Size textSize = TextRenderer.MeasureText(text, Font);
            b.Size = new Size(Math.Max(S(100), textSize.Width + S(32)), Math.Max(S(32), Font.Height + S(14)));
            return b;
        }

        protected static Icon AppIcon(int size)
        {
            try
            {
                IntPtr[] handles = new IntPtr[1];
                int[] ids = new int[1];
                if (Native.PrivateExtractIcons(Application.ExecutablePath, 0, size, size, handles, ids, 1, 0) > 0 &&
                    handles[0] != IntPtr.Zero)
                {
                    Icon icon = (Icon)Icon.FromHandle(handles[0]).Clone();
                    Native.DestroyIcon(handles[0]);
                    return icon;
                }
            }
            catch
            {
            }

            try
            {
                return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                return SystemIcons.Application;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.SetTitleBar(Handle, Theme.Current.Dark);
            ApplyColors(this);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == WM_SETTINGCHANGE && m.LParam != IntPtr.Zero &&
                Marshal.PtrToStringUni(m.LParam) == "ImmersiveColorSet")
            {
                Theme.Refresh();
                Theme.SetTitleBar(Handle, Theme.Current.Dark);
                ApplyColors(this);
                Invalidate(true);
            }
        }

        private static void ApplyColors(Control parent)
        {
            Palette p = Theme.Current;

            if (parent is Form)
            {
                parent.BackColor = p.Content;
                parent.ForeColor = p.Text;
            }

            foreach (Control c in parent.Controls)
            {
                if (c is FooterPanel)
                {
                    c.BackColor = p.Footer;
                    ApplyColors(c);
                }
                else if (c is InputBox)
                {
                    ((InputBox)c).ApplyColors();
                }
                else if (c is Label)
                {
                    c.BackColor = parent.BackColor;
                    c.ForeColor = "muted".Equals(c.Tag) ? p.Muted : p.Text;
                }
                else if (c is PictureBox)
                {
                    c.BackColor = parent.BackColor;
                }

                c.Invalidate();
            }
        }
    }

    public class ConfirmForm : ThemedForm
    {
        public ConfirmForm(string message, bool restart, Icon icon)
        {
            SuspendLayout();
            Text = restart ? "Confirm Restart" : "Confirm Shutdown";
            Icon = icon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            int pad = S(24);
            int gap = S(8);

            Label title = MakeLabel(restart ? "Confirm restart" : "Confirm shutdown", false, Own(new Font("Segoe UI Semibold", 14F)));
            title.Location = new Point(pad, S(20));

            Size textSize = TextRenderer.MeasureText(message, Font, new Size(S(420), 0), TextFormatFlags.WordBreak);
            Label text = MakeLabel(message, false, null);
            text.AutoSize = false;
            text.Size = new Size(textSize.Width + S(4), textSize.Height + S(4));

            RoundButton yes = MakeButton("Yes", false);
            yes.DialogResult = DialogResult.Yes;
            RoundButton no = MakeButton("No", true);
            no.DialogResult = DialogResult.No;

            Controls.Add(title);
            Controls.Add(text);

            text.Location = new Point(pad, title.Top + title.PreferredHeight + S(10));
            int contentWidth = Math.Max(Math.Max(text.Width, title.PreferredWidth), S(360));

            FooterPanel footer = new FooterPanel();
            int footerPad = S(20);
            int buttonWidth = (contentWidth - gap) / 2;
            yes.SetBounds(pad, footerPad, buttonWidth, yes.Height);
            no.SetBounds(pad + buttonWidth + gap, footerPad, contentWidth - buttonWidth - gap, no.Height);
            footer.Controls.Add(yes);
            footer.Controls.Add(no);

            int footerTop = text.Bottom + S(24);
            footer.SetBounds(0, footerTop, contentWidth + 2 * pad, yes.Height + 2 * footerPad);
            Controls.Add(footer);

            ClientSize = new Size(contentWidth + 2 * pad, footer.Bottom);

            AcceptButton = no;
            CancelButton = no;
            ActiveControl = no;

            ResumeLayout(false);
            PerformLayout();
        }
    }

    static class PendingShutdown
    {
        private const string ShutdownPrefix = "Scheduled by ShutdownTimer to shut down in ";
        private const string RestartPrefix = "Scheduled by ShutdownTimer to restart in ";

        private const string Filter =
            "*[System[Provider[@Name='User32'] and (EventID=1074 or EventID=1075)] or " +
            "(System[Provider[@Name='Microsoft-Windows-Kernel-Boot'] and EventID=27] and " +
            "EventData[Data[@Name='BootType']!=2])]";

        public static string Comment(string duration, bool restart)
        {
            return (restart ? RestartPrefix : ShutdownPrefix) + duration + ".";
        }

        public static bool Find(out DateTime startedLocal, out DateTime? whenLocal, out bool restart)
        {
            startedLocal = DateTime.MinValue;
            whenLocal = null;
            restart = false;
            try
            {
                EventLogQuery query = new EventLogQuery("System", PathType.LogName, Filter);
                query.ReverseDirection = true;
                using (EventLogReader reader = new EventLogReader(query))
                using (EventRecord record = reader.ReadEvent())
                {
                    if (record == null || record.Id != 1074 || !record.TimeCreated.HasValue ||
                        !"User32".Equals(record.ProviderName, StringComparison.OrdinalIgnoreCase))
                        return false;

                    DateTime startedUtc = record.TimeCreated.Value.ToUniversalTime();
                    startedLocal = startedUtc.ToLocalTime();

                    if (record.Properties.Count > 4)
                        restart = "restart".Equals(record.Properties[4].Value as string, StringComparison.OrdinalIgnoreCase);

                    string comment = null;
                    if (record.Properties.Count > 5)
                        comment = record.Properties[5].Value as string;

                    if (comment != null && comment.StartsWith(RestartPrefix, StringComparison.Ordinal))
                        restart = true;

                    int seconds;
                    if (ParseSeconds(comment, out seconds))
                    {
                        DateTime whenUtc = startedUtc.AddSeconds(seconds);
                        if (whenUtc > DateTime.UtcNow)
                            whenLocal = whenUtc.ToLocalTime();
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool ParseSeconds(string comment, out int seconds)
        {
            seconds = 0;
            if (comment == null)
                return false;

            string prefix = comment.StartsWith(RestartPrefix, StringComparison.Ordinal) ? RestartPrefix : ShutdownPrefix;
            if (!comment.StartsWith(prefix, StringComparison.Ordinal))
                return false;

            string[] parts = comment.Substring(prefix.Length).Trim().TrimEnd('.').Split(' ');
            if (parts.Length == 0 || parts.Length % 2 != 0)
                return false;

            long total = 0;
            for (int i = 0; i < parts.Length; i += 2)
            {
                int n;
                if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out n))
                    return false;

                string unit = parts[i + 1].TrimEnd('s');
                if (unit == "day") total += n * 86400L;
                else if (unit == "hour") total += n * 3600L;
                else if (unit == "minute") total += n * 60L;
                else if (unit == "second") total += n;
                else return false;
            }

            if (total < 1 || total > int.MaxValue)
                return false;
            seconds = (int)total;
            return true;
        }
    }

    public class ShutdownForm : ThemedForm
    {
        private const int MaxSeconds = 315360000;

        private const int NoShutdownScheduled = 1116;

        private InputBox hoursInput;
        private TextBox hoursTextBox;
        private ThemedCheckBox restartCheckBox;
        private RoundButton scheduleButton;
        private RoundButton cancelShutdownButton;
        private RoundButton exitButton;
        private Label messageLabel;
        private FooterPanel footer;
        private int messageMinHeight;

        public ShutdownForm()
        {
            Icon = Own(AppIcon(S(32)));
            BuildLayout();
            ShowPendingShutdown();
        }

        private void ShowPendingShutdown()
        {
            DateTime started;
            DateTime? when;
            bool restart;
            if (!PendingShutdown.Find(out started, out when, out restart))
                return;

            string kind = restart ? "restart" : "shutdown";

            if (when.HasValue)
            {
                int seconds = Math.Max(1, (int)Math.Ceiling((when.Value - DateTime.Now).TotalSeconds));
                ShowMessage("A " + kind + " is scheduled for " + FormatWhen(when.Value) + "\n(in " + FormatDuration(seconds) + ").");
            }
            else
            {
                ShowMessage("A " + kind + " is scheduled, but the time is unknown.\n(It was set at " + FormatWhen(started) + ".)");
            }
        }

        private void BuildLayout()
        {
            Text = "ShutdownTimer";

            SuspendLayout();
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            int pad = S(24);
            int gap = S(8);
            int iconSize = S(40);

            PictureBox logo = new PictureBox();
            logo.Size = new Size(iconSize, iconSize);
            logo.SizeMode = PictureBoxSizeMode.Zoom;
            using (Icon big = AppIcon(iconSize))
                logo.Image = Own(big.ToBitmap());

            Label title = MakeLabel("Shutdown Timer", false, Own(new Font("Segoe UI Semibold", 15F)));
            Label subtitle = MakeLabel("Turn off or restart this PC after a set number of hours.", true, null);

            Label fieldLabel = MakeLabel("Hours until shutdown (0 to cancel)", false, null);

            hoursInput = new InputBox();
            hoursInput.Font = Own(new Font("Segoe UI", 10.5F));
            hoursTextBox = hoursInput.Box;

            restartCheckBox = new ThemedCheckBox();
            restartCheckBox.Text = "Restart instead of shutting down";
            restartCheckBox.Font = Font;
            restartCheckBox.FitToText();
            restartCheckBox.CheckedChanged += delegate
            {
                scheduleButton.Text = restartCheckBox.Checked ? "Schedule Restart" : "Schedule Shutdown";
                cancelShutdownButton.Text = restartCheckBox.Checked ? "Cancel Restart" : "Cancel Shutdown";
            };

            messageLabel = MakeLabel("", true, null);
            messageLabel.AutoSize = false;

            scheduleButton = MakeButton("Schedule Shutdown", true);
            scheduleButton.Click += ScheduleButton_Click;

            cancelShutdownButton = MakeButton("Cancel Shutdown", false);
            cancelShutdownButton.Click += CancelShutdownButton_Click;

            exitButton = MakeButton("Exit", false);
            exitButton.Click += delegate { Close(); };

            Controls.Add(logo);
            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(fieldLabel);
            Controls.Add(hoursInput);
            Controls.Add(restartCheckBox);
            Controls.Add(messageLabel);

            RoundButton[] buttons = { scheduleButton, cancelShutdownButton, exitButton };
            int buttonWidth = 0;
            foreach (RoundButton b in buttons)
                buttonWidth = Math.Max(buttonWidth, b.Width);
            int headerWidth = iconSize + S(14) + Math.Max(title.PreferredWidth, subtitle.PreferredWidth);
            int contentWidth = Math.Max(Math.Max(buttons.Length * buttonWidth + (buttons.Length - 1) * gap, headerWidth),
                                        Math.Max(fieldLabel.PreferredWidth, S(380)));

            int textBlock = title.PreferredHeight + subtitle.PreferredHeight;
            int headerHeight = Math.Max(iconSize, textBlock);
            logo.Location = new Point(pad, pad + (headerHeight - iconSize) / 2);
            title.Location = new Point(pad + iconSize + S(14), pad + (headerHeight - textBlock) / 2);
            subtitle.Location = new Point(title.Left + S(1), title.Top + title.PreferredHeight);

            int y = pad + headerHeight + S(24);
            fieldLabel.Location = new Point(pad, y);
            y += fieldLabel.PreferredHeight + S(6);

            hoursInput.SetBounds(pad, y, contentWidth, hoursInput.PreferredBoxHeight);
            y += hoursInput.Height + S(10);

            restartCheckBox.Location = new Point(pad, y);
            y += restartCheckBox.Height + S(10);

            messageMinHeight = Font.Height * 2 + S(4);
            messageLabel.SetBounds(pad, y, contentWidth, messageMinHeight);
            y += messageLabel.Height + S(16);

            footer = new FooterPanel();
            int footerPad = S(20);
            int x = pad;
            foreach (RoundButton b in buttons)
            {
                b.SetBounds(x, footerPad, buttonWidth, b.Height);
                footer.Controls.Add(b);
                x += buttonWidth + gap;
            }
            int rowWidth = x - gap - pad;
            if (rowWidth < contentWidth)
            {
                int extra = contentWidth - rowWidth;
                x = pad;
                for (int i = 0; i < buttons.Length; i++)
                {
                    int w = buttonWidth + extra / buttons.Length + (i < extra % buttons.Length ? 1 : 0);
                    buttons[i].SetBounds(x, footerPad, w, buttons[i].Height);
                    x += w + gap;
                }
            }
            footer.SetBounds(0, y, contentWidth + 2 * pad, scheduleButton.Height + 2 * footerPad);
            Controls.Add(footer);

            ClientSize = new Size(contentWidth + 2 * pad, footer.Bottom);

            AcceptButton = scheduleButton;
            CancelButton = exitButton;
            ActiveControl = hoursTextBox;

            ResumeLayout(false);
            PerformLayout();
        }

        private void ScheduleButton_Click(object sender, EventArgs e)
        {
            string input = hoursTextBox.Text.Trim();
            double hours;

            if (!TryParseHours(input, out hours))
            {
                ShowMessage("Enter a number of hours, like 1.5");
                return;
            }

            if (hours < 0)
            {
                ShowMessage("Enter a number of hours that is 0 or more.");
                return;
            }

            if (hours == 0)
            {
                CancelShutdown(true);
                hoursTextBox.Clear();
                return;
            }

            double rawSeconds = Math.Round(hours * 3600.0);
            if (rawSeconds < 1)
            {
                ShowMessage("That is less than 1 second. Enter a larger number.");
                return;
            }
            if (rawSeconds > MaxSeconds)
            {
                ShowMessage("Windows allows at most 87600 hours (10 years).");
                return;
            }

            bool restart = restartCheckBox.Checked;
            int seconds = (int)rawSeconds;
            DateTime when = DateTime.Now.AddSeconds(seconds);
            string duration = FormatDuration(seconds);

            DialogResult answer;
            using (ConfirmForm confirm = new ConfirmForm(
                (restart ? "Restart in " : "Shut down in ") + duration + ", at " + FormatWhen(when) + "?\n\n" +
                "Any shutdown or restart already scheduled will be replaced.\n" +
                "Windows will force open apps to close, so save your work first.",
                restart, Icon))
            {
                answer = confirm.ShowDialog(this);
            }

            if (answer != DialogResult.Yes)
            {
                ShowMessage("Nothing changed.");
                return;
            }

            int canceled = CancelShutdown(false);

            string error;
            DateTime issued = DateTime.Now;
            int code = RunShutdown((restart ? "/r" : "/s") + " /f /t " + seconds.ToString(CultureInfo.InvariantCulture) +
                                   " /d p:0:0 /c \"" + PendingShutdown.Comment(duration, restart) + "\"", out error);
            if (code == 0)
            {
                when = issued.AddSeconds(seconds);
                ShowMessage((restart ? "Restart" : "Shutdown") + " set for " + FormatWhen(when) + "\n(in " + duration + ").");
                hoursTextBox.Clear();
            }
            else
            {
                string message = "Could not schedule the " + (restart ? "restart" : "shutdown") + ": " + Describe(code, error);
                if (canceled == 0)
                    message += "\nThe shutdown or restart that was already scheduled was canceled, so none is scheduled now.";
                ShowMessage(message);
            }
        }

        private void CancelShutdownButton_Click(object sender, EventArgs e)
        {
            CancelShutdown(true);
            hoursTextBox.Clear();
        }

        private int CancelShutdown(bool report)
        {
            string error;
            int code = RunShutdown("/a", out error);
            if (code == 0)
                LogCancel(report);
            if (!report)
                return code;

            if (code == 0)
                ShowMessage("The scheduled shutdown or restart was canceled.");
            else if (code == NoShutdownScheduled)
                ShowMessage("No shutdown or restart was scheduled.");
            else
                ShowMessage("Could not cancel the shutdown or restart: " + Describe(code, error));
            return code;
        }

        private static void LogCancel(bool requested)
        {
            try
            {
                const string source = "Application";
                if (!EventLog.SourceExists(source))
                    return;

                string user = Environment.UserDomainName + "\\" + Environment.UserName;
                string message = requested
                    ? "ShutdownTimer: the scheduled shutdown or restart was canceled by " + user + "."
                    : "ShutdownTimer: the scheduled shutdown or restart was canceled by " + user + " to set a new one.";
                EventLog.WriteEntry(source, message, EventLogEntryType.Information, 1075);
            }
            catch
            {
            }
        }

        private static int RunShutdown(string arguments, out string error)
        {
            error = "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Path.Combine(Environment.SystemDirectory, "shutdown.exe");
                psi.Arguments = arguments;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardError = true;

                using (Process process = Process.Start(psi))
                {
                    error = process.StandardError.ReadToEnd().Trim();
                    process.WaitForExit();
                    return process.ExitCode;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return -1;
            }
        }

        private static string Describe(int code, string error)
        {
            if (error.Length > 0)
                return error;
            return "error " + code + ".";
        }

        private static bool TryParseHours(string input, out double hours)
        {
            NumberStyles style = NumberStyles.Float;
            if (!double.TryParse(input, style, CultureInfo.CurrentCulture, out hours) &&
                !double.TryParse(input, style, CultureInfo.InvariantCulture, out hours))
                return false;

            return !double.IsNaN(hours) && !double.IsInfinity(hours);
        }

        private static string FormatDuration(int totalSeconds)
        {
            TimeSpan t = TimeSpan.FromSeconds(totalSeconds);
            string result = "";

            if (t.Days > 0) result = Join(result, Plural(t.Days, "day"));
            if (t.Hours > 0) result = Join(result, Plural(t.Hours, "hour"));
            if (t.Minutes > 0) result = Join(result, Plural(t.Minutes, "minute"));
            if (t.Seconds > 0) result = Join(result, Plural(t.Seconds, "second"));

            return result;
        }

        private static string Join(string a, string b)
        {
            return a.Length == 0 ? b : a + " " + b;
        }

        private static string Plural(int n, string unit)
        {
            return n + " " + unit + (n == 1 ? "" : "s");
        }

        private static string FormatWhen(DateTime when)
        {
            string time = when.ToShortTimeString();
            if (when.Date == DateTime.Today)
                return time;
            return when.ToString("ddd ") + when.ToShortDateString() + " " + time;
        }

        private void ShowMessage(string text)
        {
            messageLabel.Text = text;

            Size needed = TextRenderer.MeasureText(text, messageLabel.Font, new Size(messageLabel.Width, 0),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            int height = Math.Max(messageMinHeight, needed.Height + S(4));
            if (height == messageLabel.Height)
                return;

            messageLabel.Height = height;
            footer.Top = messageLabel.Bottom + S(16);
            ClientSize = new Size(ClientSize.Width, footer.Bottom);
        }
    }
}
