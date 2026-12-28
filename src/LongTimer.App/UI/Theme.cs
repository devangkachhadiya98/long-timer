using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LongTimer
{
    sealed class AccentPreset
    {
        public readonly string Name;
        public readonly Color Primary;
        public readonly Color Hover;
        public readonly Color Pressed;
        public readonly Color BrightAccent;
        public readonly Color Sidebar;
        public readonly Color HeroSurface;

        public AccentPreset(string name, Color primary, Color hover, Color pressed, Color brightAccent, Color sidebar, Color heroSurface)
        {
            Name = name;
            Primary = primary;
            Hover = hover;
            Pressed = pressed;
            BrightAccent = brightAccent;
            Sidebar = sidebar;
            HeroSurface = heroSurface;
        }

        public override string ToString()
        {
            return Name;
        }
    }

    enum SurfaceRole
    {
        None,
        Paper,
        Card,
        CardAlt,
        Sidebar,
        Hero
    }

    enum LabelTone
    {
        None,
        Primary,
        Muted,
        Accent,
        BrightAccent,
        HeroTitle,
        HeroCaption,
        Danger
    }

    static class UI
    {
        public static readonly AccentPreset[] Accents =
        {
            new AccentPreset("Teal",
                Color.FromArgb(16, 126, 116), Color.FromArgb(21, 149, 138), Color.FromArgb(12, 101, 93),
                Color.FromArgb(92, 224, 210), Color.FromArgb(18, 35, 43), Color.FromArgb(21, 42, 51)),
            new AccentPreset("Blue",
                Color.FromArgb(25, 91, 167), Color.FromArgb(33, 110, 196), Color.FromArgb(19, 71, 133),
                Color.FromArgb(120, 184, 255), Color.FromArgb(21, 32, 53), Color.FromArgb(25, 39, 64)),
            new AccentPreset("Violet",
                Color.FromArgb(106, 62, 161), Color.FromArgb(126, 79, 187), Color.FromArgb(84, 47, 130),
                Color.FromArgb(199, 155, 255), Color.FromArgb(30, 24, 51), Color.FromArgb(37, 30, 63)),
            new AccentPreset("Rose",
                Color.FromArgb(157, 49, 87), Color.FromArgb(184, 59, 103), Color.FromArgb(126, 37, 68),
                Color.FromArgb(255, 143, 179), Color.FromArgb(43, 24, 36), Color.FromArgb(52, 29, 44)),
            new AccentPreset("Slate",
                Color.FromArgb(72, 90, 108), Color.FromArgb(89, 111, 133), Color.FromArgb(56, 71, 86),
                Color.FromArgb(168, 193, 218), Color.FromArgb(27, 34, 43), Color.FromArgb(34, 43, 54))
        };

        sealed class SurfaceBox { public SurfaceRole Role; }
        sealed class ToneBox { public LabelTone Tone; }

        static readonly ConditionalWeakTable<Control, SurfaceBox> SurfaceRoles = new ConditionalWeakTable<Control, SurfaceBox>();
        static readonly ConditionalWeakTable<Control, ToneBox> LabelTones = new ConditionalWeakTable<Control, ToneBox>();
        static readonly ConditionalWeakTable<ListView, object> StyledListViews = new ConditionalWeakTable<ListView, object>();
        static readonly ConditionalWeakTable<ComboBox, object> StyledComboBoxes = new ConditionalWeakTable<ComboBox, object>();
        static readonly ConditionalWeakTable<Control, object> ScrollbarHooked = new ConditionalWeakTable<Control, object>();

        public static bool IsDark { get; private set; }
        public static AppThemeMode CurrentMode { get; private set; } = AppThemeMode.System;
        public static AccentPreset ActiveAccent { get; private set; } = Accents[0];

        public static Color Teal { get; set; } = Accents[0].Primary;
        public static Color AccentHover { get; private set; } = Accents[0].Hover;
        public static Color AccentPressed { get; private set; } = Accents[0].Pressed;
        public static Color BrightAccent { get; private set; } = Accents[0].BrightAccent;

        public static Color Green { get; private set; } = Color.FromArgb(27, 38, 59);
        public static Color Text { get { return Green; } }
        public static Color Paper { get; private set; } = Color.FromArgb(243, 245, 249);
        public static Color Muted { get; private set; } = Color.FromArgb(90, 103, 125);
        public static Color Navy { get; private set; } = Accents[0].Sidebar;
        public static Color Line { get; private set; } = Color.FromArgb(226, 232, 240);
        public static Color Danger { get; private set; } = Color.FromArgb(180, 35, 44);

        public static Color CardBg { get; private set; } = Color.White;
        public static Color CardAltBg { get; private set; } = Color.FromArgb(248, 250, 252);
        public static Color CardShadow { get; private set; } = Color.FromArgb(221, 227, 237);
        public static Color CardBorder { get; private set; } = Color.FromArgb(220, 227, 238);
        public static Color InputBg { get; private set; } = Color.White;
        public static Color InputBorder { get; private set; } = Color.FromArgb(203, 213, 225);

        public static Color ButtonBg { get; private set; } = Color.White;
        public static Color ButtonHover { get; private set; } = Color.FromArgb(222, 237, 236);
        public static Color ButtonDown { get; private set; } = Color.FromArgb(203, 229, 226);
        public static Color ButtonBorder { get; private set; } = Color.FromArgb(203, 213, 225);
        public static Color DisabledBg { get; private set; } = Color.FromArgb(237, 241, 246);
        public static Color DisabledBorder { get; private set; } = Color.FromArgb(220, 227, 236);
        public static Color DisabledText { get; private set; } = Color.FromArgb(148, 163, 184);

        public static Color GridHeaderBg { get; private set; } = Color.FromArgb(248, 250, 252);
        public static Color GridHeaderFg { get; private set; } = Color.FromArgb(71, 85, 105);
        public static Color SelectionBg { get; private set; } = Color.FromArgb(222, 237, 236);
        public static Color SelectionFg { get; private set; } = Color.FromArgb(12, 96, 88);
        public static Color StatusRunningFg { get; private set; } = Accents[0].Primary;

        public static Color NavSelectedBg { get; private set; } = Color.FromArgb(33, 71, 74);
        public static Color NavHoverBg { get; private set; } = Color.FromArgb(33, 49, 58);
        public static Color NavIconInactive { get; private set; } = Color.FromArgb(148, 167, 194);
        public static Color NavTextInactive { get; private set; } = Color.FromArgb(197, 210, 228);

        public static Color HeroSurface { get; private set; } = Accents[0].HeroSurface;
        public static Color HeroBorder { get; private set; } = Color.FromArgb(38, 86, 89);
        public static Color HeroBrightText { get; private set; } = Color.FromArgb(244, 248, 252);
        public static Color HeroCaption { get; private set; } = Color.FromArgb(186, 204, 224);
        public static Color HeroDivider { get; private set; } = Color.FromArgb(63, 80, 88);
        public static Color HeroTrackRail { get; private set; } = Color.FromArgb(72, 89, 97);
        public static Color HeroTrackFuture { get; private set; } = Color.FromArgb(110, 123, 128);
        public static Color HeroButtonBg { get; private set; } = Color.FromArgb(46, 65, 73);
        public static Color HeroButtonHover { get; private set; } = Color.FromArgb(36, 82, 86);
        public static Color HeroButtonEdge { get; private set; } = Color.FromArgb(43, 100, 102);

        public static Color ClockDialBg { get; private set; } = Color.FromArgb(244, 247, 251);
        public static Color ToggleOffTrack { get; private set; } = Color.FromArgb(203, 213, 225);

        internal static Color CaptionColor { get; private set; } = Accents[0].Sidebar;
        internal static Color CaptionTextColor { get; private set; } = Color.FromArgb(244, 248, 252);
        internal static Color WindowBorderColor { get; private set; } = Color.FromArgb(44, 101, 101);

        static UI()
        {
            ApplyTheme(AppThemeMode.Light, 0);
        }

        public static void SetSurface(Control control, SurfaceRole role)
        {
            if (control == null)
                return;
            SurfaceBox box;
            if (!SurfaceRoles.TryGetValue(control, out box))
            {
                box = new SurfaceBox();
                SurfaceRoles.Add(control, box);
            }
            box.Role = role;
        }

        public static void SetTone(Control control, LabelTone tone)
        {
            if (control == null)
                return;
            ToneBox box;
            if (!LabelTones.TryGetValue(control, out box))
            {
                box = new ToneBox();
                LabelTones.Add(control, box);
            }
            box.Tone = tone;
        }

        public static int AccentIndexFor(int accentArgb)
        {
            int idx = Array.FindIndex(Accents, a => a.Primary.ToArgb() == accentArgb);
            return idx < 0 ? 0 : idx;
        }

        public static bool IsWindowsDarkMode()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key == null)
                        return false;
                    var value = key.GetValue("AppsUseLightTheme");
                    if (value is int i)
                        return i == 0;
                    if (value != null && Int32.TryParse(value.ToString(), out int parsed))
                        return parsed == 0;
                }
            }
            catch
            {
            }
            return false;
        }

        public static void ApplyTheme(AppThemeMode mode, int accentArgb)
        {
            CurrentMode = Enum.IsDefined(typeof(AppThemeMode), mode) ? mode : AppThemeMode.System;
            IsDark = CurrentMode == AppThemeMode.Dark || (CurrentMode == AppThemeMode.System && IsWindowsDarkMode());
            ActiveAccent = Accents[AccentIndexFor(accentArgb)];

            Teal = ActiveAccent.Primary;
            AccentHover = ActiveAccent.Hover;
            AccentPressed = ActiveAccent.Pressed;
            BrightAccent = ActiveAccent.BrightAccent;

            if (IsDark)
            {
                Paper = Color.FromArgb(17, 21, 28);
                CardBg = Color.FromArgb(26, 32, 43);
                CardAltBg = Color.FromArgb(31, 38, 51);
                CardShadow = Color.FromArgb(11, 14, 20);
                CardBorder = Color.FromArgb(43, 52, 69);
                Line = Color.FromArgb(41, 50, 66);
                Green = Color.FromArgb(237, 242, 248);
                Muted = Color.FromArgb(154, 167, 188);
                Danger = Color.FromArgb(248, 113, 113);

                ButtonBg = Color.FromArgb(36, 44, 59);
                ButtonBorder = Color.FromArgb(58, 70, 92);
                ButtonHover = Blend(ButtonBg, Teal, 26);
                ButtonDown = Blend(ButtonBg, Teal, 38);
                DisabledBg = Color.FromArgb(24, 30, 40);
                DisabledBorder = Color.FromArgb(37, 45, 60);
                DisabledText = Color.FromArgb(92, 105, 126);

                InputBg = Color.FromArgb(20, 25, 35);
                InputBorder = Color.FromArgb(58, 70, 92);

                GridHeaderBg = Color.FromArgb(31, 38, 51);
                GridHeaderFg = Color.FromArgb(176, 188, 208);
                SelectionBg = Blend(CardBg, Teal, 32);
                SelectionFg = EnsureMinContrast(Blend(BrightAccent, Color.White, 35), SelectionBg, 4.5, Color.White);
                StatusRunningFg = BrightAccent;

                Navy = Blend(ActiveAccent.Sidebar, Color.FromArgb(12, 15, 20), 35);
                NavSelectedBg = Blend(Navy, BrightAccent, 22);
                NavHoverBg = Blend(Navy, Color.White, 7);
                NavIconInactive = Color.FromArgb(139, 155, 180);
                NavTextInactive = Color.FromArgb(184, 197, 218);

                HeroSurface = ActiveAccent.HeroSurface;
                ClockDialBg = Color.FromArgb(20, 26, 36);
                ToggleOffTrack = Color.FromArgb(58, 70, 92);
            }
            else
            {
                Paper = Color.FromArgb(243, 245, 249);
                CardBg = Color.White;
                CardAltBg = Color.FromArgb(248, 250, 252);
                CardShadow = Color.FromArgb(221, 227, 237);
                CardBorder = Color.FromArgb(220, 227, 238);
                Line = Color.FromArgb(226, 232, 240);
                Green = Color.FromArgb(27, 38, 59);
                Muted = Color.FromArgb(90, 103, 125);
                Danger = Color.FromArgb(180, 35, 44);

                ButtonBg = Color.White;
                ButtonBorder = Color.FromArgb(203, 213, 225);
                ButtonHover = Blend(Color.White, Teal, 9);
                ButtonDown = Blend(Color.White, Teal, 16);
                DisabledBg = Color.FromArgb(237, 241, 246);
                DisabledBorder = Color.FromArgb(220, 227, 236);
                DisabledText = Color.FromArgb(148, 163, 184);

                InputBg = Color.White;
                InputBorder = Color.FromArgb(203, 213, 225);

                GridHeaderBg = Color.FromArgb(248, 250, 252);
                GridHeaderFg = Color.FromArgb(71, 85, 105);
                SelectionBg = Blend(Color.White, Teal, 14);
                SelectionFg = EnsureMinContrast(Blend(Teal, Color.Black, 24), SelectionBg, 4.5, Color.FromArgb(17, 21, 28));
                StatusRunningFg = Teal;

                Navy = ActiveAccent.Sidebar;
                NavSelectedBg = Blend(Navy, BrightAccent, 20);
                NavHoverBg = Blend(Navy, Color.White, 7);
                NavIconInactive = Color.FromArgb(148, 167, 194);
                NavTextInactive = Color.FromArgb(197, 210, 228);

                HeroSurface = ActiveAccent.HeroSurface;
                ClockDialBg = Color.FromArgb(244, 247, 251);
                ToggleOffTrack = Color.FromArgb(203, 213, 225);
            }

            HeroBrightText = Color.FromArgb(244, 248, 252);
            HeroCaption = Color.FromArgb(186, 204, 224);
            HeroBorder = Blend(HeroSurface, BrightAccent, 24);
            HeroDivider = Blend(HeroSurface, Color.White, 18);
            HeroTrackRail = Blend(HeroSurface, Color.White, 22);
            HeroTrackFuture = Blend(HeroSurface, Color.White, 38);
            HeroButtonBg = Blend(HeroSurface, Color.White, 11);
            HeroButtonHover = Blend(HeroSurface, BrightAccent, 22);
            HeroButtonEdge = Blend(HeroSurface, BrightAccent, 32);

            CaptionColor = Navy;
            CaptionTextColor = HeroBrightText;
            WindowBorderColor = Blend(Navy, BrightAccent, 35);
        }

        static Color Blend(Color from, Color to, int percent)
        {
            int rest = 100 - percent;
            return Color.FromArgb(
                (from.R * rest + to.R * percent) / 100,
                (from.G * rest + to.G * percent) / 100,
                (from.B * rest + to.B * percent) / 100);
        }

        static double Linearize(int channel)
        {
            double s = channel / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        public static double RelativeLuminance(Color c)
        {
            return 0.2126 * Linearize(c.R) + 0.7152 * Linearize(c.G) + 0.0722 * Linearize(c.B);
        }

        public static double ContrastRatio(Color a, Color b)
        {
            double la = RelativeLuminance(a);
            double lb = RelativeLuminance(b);
            double lighter = Math.Max(la, lb);
            double darker = Math.Min(la, lb);
            return (lighter + 0.05) / (darker + 0.05);
        }

        public static Color ContrastTextOn(Color bg)
        {
            var darkText = Color.FromArgb(17, 21, 28);
            return ContrastRatio(Color.White, bg) >= ContrastRatio(darkText, bg) ? Color.White : darkText;
        }

        static Color EnsureMinContrast(Color candidate, Color bg, double minRatio, Color fallback)
        {
            if (ContrastRatio(candidate, bg) >= minRatio)
                return candidate;
            for (int pct = 15; pct <= 100; pct += 15)
            {
                var mixed = Blend(candidate, fallback, pct);
                if (ContrastRatio(mixed, bg) >= minRatio)
                    return mixed;
            }
            return fallback;
        }

        public static Color EffectiveBackColor(Control control)
        {
            var current = control;
            while (current != null)
            {
                if (current.BackColor.A == 255)
                    return current.BackColor;
                current = current.Parent;
            }
            return Paper;
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string subIdList);

        internal static void MatchTitleBar(Form window)
        {
            if (window == null || !window.IsHandleCreated)
                return;
            try
            {
                int useDark = 1;
                if (DwmSetWindowAttribute(window.Handle, 20, ref useDark, 4) != 0)
                    DwmSetWindowAttribute(window.Handle, 19, ref useDark, 4);
                int caption = ColorTranslator.ToWin32(CaptionColor);
                int text = ColorTranslator.ToWin32(CaptionTextColor);
                int border = ColorTranslator.ToWin32(WindowBorderColor);
                DwmSetWindowAttribute(window.Handle, 35, ref caption, 4);
                DwmSetWindowAttribute(window.Handle, 36, ref text, 4);
                DwmSetWindowAttribute(window.Handle, 34, ref border, 4);
            }
            catch
            {
            }
        }

        internal static void ApplyScrollbarTheme(Control control)
        {
            if (control == null)
                return;
            ApplyThemeClass(control, "DarkMode_Explorer", "Explorer");
        }

        internal static void ApplyThemeClass(Control control, string darkTheme, string lightTheme)
        {
            if (control == null)
                return;
            object marker;
            if (!ScrollbarHooked.TryGetValue(control, out marker))
            {
                ScrollbarHooked.Add(control, new object());
                control.HandleCreated += (s, e) => ApplyThemeClassNow(control, IsDark ? darkTheme : lightTheme);
            }
            ApplyThemeClassNow(control, IsDark ? darkTheme : lightTheme);
        }

        static void ApplyThemeClassNow(Control control, string themeName)
        {
            if (control == null || !control.IsHandleCreated)
                return;
            try
            {
                SetWindowTheme(control.Handle, themeName, null);
            }
            catch
            {
            }
        }

        internal static void StyleComboBox(ComboBox combo)
        {
            if (combo == null)
                return;
            combo.BackColor = InputBg;
            combo.ForeColor = Green;
            combo.FlatStyle = FlatStyle.Standard;
            ApplyThemeClass(combo, "DarkMode_CFD", "Explorer");

            if (!(combo is AccentSwatchComboBox))
            {
                object marker;
                if (!StyledComboBoxes.TryGetValue(combo, out marker))
                {
                    StyledComboBoxes.Add(combo, new object());
                    combo.DrawMode = DrawMode.OwnerDrawFixed;
                    combo.ItemHeight = Math.Max(20, combo.Font.Height + 6);
                    combo.DrawItem += (s, e) =>
                    {
                        bool selected = (e.State & DrawItemState.Selected) != 0;
                        bool inDropDown = (e.State & DrawItemState.ComboBoxEdit) == 0;
                        Color bg = selected && inDropDown ? SelectionBg : InputBg;
                        Color fg = selected && inDropDown ? SelectionFg : Green;
                        using (var brush = new SolidBrush(bg))
                            e.Graphics.FillRectangle(brush, e.Bounds);
                        if (e.Index >= 0 && e.Index < combo.Items.Count)
                        {
                            string text = combo.GetItemText(combo.Items[e.Index]);
                            var textRect = new Rectangle(e.Bounds.Left + 6, e.Bounds.Top, Math.Max(1, e.Bounds.Width - 10), e.Bounds.Height);
                            TextRenderer.DrawText(e.Graphics, text, combo.Font, textRect, fg,
                                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                        }
                        if ((e.State & DrawItemState.Focus) != 0 && (e.State & DrawItemState.NoFocusRect) == 0)
                            e.DrawFocusRectangle();
                    };
                }
            }
            combo.Invalidate();
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.1f)
            {
                p.AddRectangle(r);
                return p;
            }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Button Button(string text, EventHandler click)
        {
            var b = new SoftButton { Text = text };
            b.Click += click;
            return b;
        }

        public static Button Primary(string text, EventHandler click)
        {
            var b = (SoftButton)Button(text, click);
            b.Primary = true;
            return b;
        }

        public static Label Label(string text, int size)
        {
            var tone = size <= 10 ? LabelTone.Muted : LabelTone.Primary;
            var label = new Label
            {
                Text = text,
                UseMnemonic = false,
                AutoSize = true,
                Font = new Font("Segoe UI", size, size >= 16 ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = tone == LabelTone.Muted ? Muted : Green,
                Margin = new Padding(0, 7, 0, 7)
            };
            SetTone(label, tone);
            return label;
        }

        public static FlowLayoutPanel Row(params Control[] cs)
        {
            var f = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Padding = new Padding(0), Margin = new Padding(0, 0, 0, 6) };
            f.Controls.AddRange(cs);
            return f;
        }

        public static void FitDialogToStack(Form dialog, FlowLayoutPanel stack)
        {
            if (!dialog.Visible)
                return;
            stack.PerformLayout();
            int content = 0;
            foreach (Control control in stack.Controls)
                if (control.Visible)
                    content = Math.Max(content, control.Bottom + control.Margin.Bottom);
            int visibleSpace = Screen.FromControl(dialog).WorkingArea.Height - (dialog.Height - dialog.ClientSize.Height) - 40;
            dialog.ClientSize = new Size(dialog.ClientSize.Width, Math.Min(visibleSpace, content + dialog.Padding.Vertical + 10));
        }

        public static FlowLayoutPanel Stack()
        {
            return new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = Padding.Empty };
        }

        public static NumericUpDown Number(decimal max, decimal value, int width)
        {
            return new NumericUpDown
            {
                Minimum = 0,
                Maximum = max,
                Value = value,
                Width = width,
                ThousandsSeparator = true,
                Font = new Font("Segoe UI", 12),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = InputBg,
                ForeColor = Green,
                Margin = new Padding(0, 4, 10, 0)
            };
        }

        public static Control Field(string caption, Control input, int width)
        {
            var p = new Panel { Width = width, Height = 69, Margin = new Padding(0, 0, 10, 8) };
            var l = Label(caption, 9);
            l.Location = new Point(0, 0);
            input.Location = new Point(0, 29);
            input.Width = width;
            input.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            p.Controls.Add(l);
            p.Controls.Add(input);
            input.AccessibleName = caption;
            return p;
        }

        public static Card Card()
        {
            return new Card();
        }

        public static DataGridView Grid(params string[] columns)
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                AutoGenerateColumns = false,
                EnableHeadersVisualStyles = false,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                ColumnHeadersHeight = 40,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            };
            g.RowTemplate.Height = 51;
            g.DefaultCellStyle.Font = new Font("Segoe UI", 10);
            g.DefaultCellStyle.Padding = new Padding(9, 3, 4, 3);
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(9, 0, 0, 0);
            foreach (string c in columns)
                g.Columns.Add(c, c);
            StyleGrid(g);
            return g;
        }

        public static void StyleGrid(DataGridView g)
        {
            if (g == null)
                return;
            g.BackgroundColor = CardBg;
            g.GridColor = Line;
            g.EnableHeadersVisualStyles = false;

            g.DefaultCellStyle.BackColor = CardBg;
            g.DefaultCellStyle.ForeColor = Green;
            g.DefaultCellStyle.SelectionBackColor = SelectionBg;
            g.DefaultCellStyle.SelectionForeColor = SelectionFg;

            g.AlternatingRowsDefaultCellStyle.BackColor = CardAltBg;
            g.AlternatingRowsDefaultCellStyle.ForeColor = Green;
            g.AlternatingRowsDefaultCellStyle.SelectionBackColor = SelectionBg;
            g.AlternatingRowsDefaultCellStyle.SelectionForeColor = SelectionFg;

            g.ColumnHeadersDefaultCellStyle.BackColor = GridHeaderBg;
            g.ColumnHeadersDefaultCellStyle.ForeColor = GridHeaderFg;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = GridHeaderBg;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = GridHeaderFg;

            foreach (DataGridViewColumn col in g.Columns)
            {
                if (col is DataGridViewButtonColumn btnCol)
                {
                    btnCol.FlatStyle = FlatStyle.Flat;
                    btnCol.DefaultCellStyle.BackColor = CardBg;
                    btnCol.DefaultCellStyle.ForeColor = StatusRunningFg;
                    btnCol.DefaultCellStyle.SelectionBackColor = SelectionBg;
                    btnCol.DefaultCellStyle.SelectionForeColor = SelectionFg;
                }
            }

            ApplyScrollbarTheme(g);
            foreach (Control child in g.Controls)
            {
                if (child is ScrollBar)
                    ApplyScrollbarTheme(child);
            }
            g.Invalidate();
        }

        public static void StyleListView(ListView lv)
        {
            if (lv == null)
                return;
            lv.BackColor = CardBg;
            lv.ForeColor = Green;
            lv.OwnerDraw = true;
            object marker;
            if (!StyledListViews.TryGetValue(lv, out marker))
            {
                StyledListViews.Add(lv, new object());
                lv.DrawColumnHeader += (s, e) =>
                {
                    using (var bg = new SolidBrush(GridHeaderBg))
                        e.Graphics.FillRectangle(bg, e.Bounds);
                    using (var border = new Pen(Line))
                        e.Graphics.DrawLine(border, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                    var textBounds = new Rectangle(e.Bounds.Left + 6, e.Bounds.Top, Math.Max(0, e.Bounds.Width - 10), e.Bounds.Height);
                    TextRenderer.DrawText(e.Graphics, e.Header.Text, lv.Font, textBounds, GridHeaderFg,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                };
                lv.DrawItem += (s, e) => { e.DrawDefault = true; };
                lv.DrawSubItem += (s, e) => { e.DrawDefault = true; };
            }
            ApplyScrollbarTheme(lv);
            lv.Invalidate();
        }

        public static void ApplyControlTree(Control root)
        {
            if (root == null || root.IsDisposed)
                return;

            ApplyControlCore(root);
            foreach (Control child in root.Controls)
                ApplyControlTree(child);
            root.Invalidate();
        }

        static void ApplyControlCore(Control control)
        {
            if (control is Form form)
            {
                SurfaceBox formRole;
                bool hasRole = SurfaceRoles.TryGetValue(form, out formRole);
                form.BackColor = hasRole ? ResolveSurface(formRole.Role) : (form.TopLevel ? Paper : CardBg);
                form.ForeColor = Green;
                MatchTitleBar(form);
                return;
            }

            if (control is TimerOverviewCard)
            {
                control.BackColor = HeroSurface;
                control.ForeColor = HeroBrightText;
                return;
            }

            if (control is Card)
            {
                control.BackColor = CardBg;
                control.ForeColor = Green;
                return;
            }

            if (control is TabPage page)
            {
                SurfaceBox role;
                if (SurfaceRoles.TryGetValue(page, out role) && role.Role != SurfaceRole.None)
                    page.BackColor = ResolveSurface(role.Role);
                else
                    page.BackColor = page.Parent is WorkspaceTabs ? Paper : CardBg;
                page.ForeColor = Green;
                return;
            }

            if (control is IntervalColumn interval)
            {
                interval.RefreshTheme();
                return;
            }

            if (control is CountdownTrack track)
            {
                track.BackColor = HeroSurface;
                return;
            }

            if (control is DataGridView grid)
            {
                StyleGrid(grid);
                return;
            }

            if (control is ListView listView)
            {
                StyleListView(listView);
                return;
            }

            if (control is ListBox listBox)
            {
                listBox.BackColor = CardBg;
                listBox.ForeColor = Green;
                ApplyScrollbarTheme(listBox);
                return;
            }

            if (control is TextBox textBox)
            {
                textBox.BackColor = InputBg;
                textBox.ForeColor = Green;
                return;
            }

            if (control is NumericUpDown numeric)
            {
                numeric.BackColor = InputBg;
                numeric.ForeColor = Green;
                return;
            }

            if (control is ComboBox combo)
            {
                StyleComboBox(combo);
                return;
            }

            if (control is ToggleCheck toggle)
            {
                toggle.BackColor = CardBg;
                toggle.ForeColor = Green;
                return;
            }

            if (control is CheckBox || control is RadioButton)
            {
                control.ForeColor = Green;
                control.BackColor = Color.Transparent;
                return;
            }

            if (control is ClockFace || control is TrackerChart)
            {
                control.BackColor = CardBg;
                control.ForeColor = Green;
                return;
            }

            if (control is DateTimePicker dtp)
            {
                dtp.CalendarMonthBackground = InputBg;
                dtp.CalendarForeColor = Green;
                return;
            }

            SurfaceBox surfaceBox;
            if (SurfaceRoles.TryGetValue(control, out surfaceBox) && surfaceBox.Role != SurfaceRole.None)
                control.BackColor = ResolveSurface(surfaceBox.Role);

            ToneBox toneBox;
            if (LabelTones.TryGetValue(control, out toneBox) && toneBox.Tone != LabelTone.None)
                control.ForeColor = ResolveTone(toneBox.Tone);
            else if (control is Label && control.ForeColor != Color.Transparent)
                control.ForeColor = Green;

            if (control is ScrollableControl scrollable && scrollable.AutoScroll)
                ApplyScrollbarTheme(scrollable);
        }

        static Color ResolveSurface(SurfaceRole role)
        {
            switch (role)
            {
                case SurfaceRole.Paper: return Paper;
                case SurfaceRole.Card: return CardBg;
                case SurfaceRole.CardAlt: return CardAltBg;
                case SurfaceRole.Sidebar: return Navy;
                case SurfaceRole.Hero: return HeroSurface;
                default: return CardBg;
            }
        }

        static Color ResolveTone(LabelTone tone)
        {
            switch (tone)
            {
                case LabelTone.Primary: return Green;
                case LabelTone.Muted: return Muted;
                case LabelTone.Accent: return StatusRunningFg;
                case LabelTone.BrightAccent: return BrightAccent;
                case LabelTone.HeroTitle: return HeroBrightText;
                case LabelTone.HeroCaption: return HeroCaption;
                case LabelTone.Danger: return Danger;
                default: return Green;
            }
        }

        public static void Icon(Graphics g, string kind, Rectangle r, Color color)
        {
            using (var pen = new Pen(color, 1.8f))
            {
                float x = r.X, y = r.Y, w = r.Width, h = r.Height;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (kind == "Timers" || kind == "Stopwatch" || kind == "Clock")
                {
                    g.DrawEllipse(pen, x + 2, y + 3, w - 4, h - 5);
                    g.DrawLine(pen, x + w / 2, y + h / 2, x + w / 2, y + 7);
                    g.DrawLine(pen, x + w / 2, y + h / 2, x + w - 6, y + h / 2 + 2);
                    if (kind == "Stopwatch")
                        g.DrawLine(pen, x + 8, y, x + w - 8, y);
                }
                else if (kind == "Reminders")
                {
                    g.DrawArc(pen, x + 5, y + 3, w - 10, h - 8, 180, 180);
                    g.DrawLine(pen, x + 5, y + h / 2, x + 3, y + h - 5);
                    g.DrawLine(pen, x + w - 5, y + h / 2, x + w - 3, y + h - 5);
                    g.DrawLine(pen, x + 3, y + h - 5, x + w - 3, y + h - 5);
                    g.DrawArc(pen, x + 9, y + h - 6, w - 18, 5, 0, 180);
                }
                else if (kind == "Trackers")
                {
                    g.DrawRectangle(pen, x + 3, y + 6, w - 6, h - 8);
                    g.DrawRectangle(pen, x + 8, y + 2, w - 16, 4);
                    g.DrawLine(pen, x + 3, y + h / 2, x + w - 3, y + h / 2);
                }
                else if (kind == "Activity")
                {
                    g.DrawLines(pen, new[] { new PointF(x + 1, y + h / 2), new PointF(x + 6, y + h / 2), new PointF(x + 10, y + 4), new PointF(x + 15, y + h - 3), new PointF(x + 19, y + h / 2), new PointF(x + w, y + h / 2) });
                }
                else
                {
                    g.DrawEllipse(pen, x + 4, y + 4, w - 8, h - 8);
                    g.DrawEllipse(pen, x + 9, y + 9, w - 18, h - 18);
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4;
                        g.DrawLine(pen, (float)(x + w / 2 + Math.Cos(a) * (w / 2 - 4)), (float)(y + h / 2 + Math.Sin(a) * (h / 2 - 4)), (float)(x + w / 2 + Math.Cos(a) * w / 2), (float)(y + h / 2 + Math.Sin(a) * h / 2));
                    }
                }
            }
        }
    }

    class SoftButton : Button
    {
        bool hover, down;
        public bool Primary, DropArrow, DarkSurface;

        public SoftButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoSize = true;
            MinimumSize = new Size(86, 38);
            Padding = new Padding(17, 7, 17, 7);
            Margin = new Padding(0, 0, 8, 5);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 10, FontStyle.Bold);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = down = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            down = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            down = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return (DropArrow && (keyData & Keys.KeyCode) == Keys.Down) || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (DropArrow && e.KeyCode == Keys.Down)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                PerformClick();
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = DarkSurface ? UI.HeroSurface : UI.EffectiveBackColor(Parent);
            g.Clear(parentBg);
            if (Width < 22 || Height < 22)
                return;

            Color bg, border, text;
            bool drawBorder;

            if (!Enabled)
            {
                if (DarkSurface)
                {
                    bg = UI.HeroSurface;
                    border = UI.HeroDivider;
                    text = UI.HeroCaption;
                    drawBorder = true;
                }
                else
                {
                    bg = UI.DisabledBg;
                    border = UI.DisabledBorder;
                    text = UI.DisabledText;
                    drawBorder = true;
                }
            }
            else if (Primary)
            {
                bg = down ? UI.AccentPressed : hover ? UI.AccentHover : UI.Teal;
                border = bg;
                text = UI.ContrastTextOn(bg);
                drawBorder = false;
            }
            else if (DarkSurface)
            {
                bg = down ? UI.AccentPressed : hover ? UI.HeroButtonHover : UI.HeroButtonBg;
                border = hover ? UI.BrightAccent : UI.HeroButtonEdge;
                text = UI.HeroBrightText;
                drawBorder = true;
            }
            else
            {
                bg = down ? UI.ButtonDown : hover ? UI.ButtonHover : (parentBg.ToArgb() == UI.CardBg.ToArgb() ? UI.CardAltBg : UI.ButtonBg);
                border = hover ? UI.Teal : UI.ButtonBorder;
                text = UI.Green;
                drawBorder = true;
            }

            using (var path = UI.Round(new RectangleF(1, 1, Width - 3, Height - 3), 9))
            using (var brush = new SolidBrush(bg))
            {
                g.FillPath(brush, path);
                if (drawBorder)
                {
                    using (var edge = new Pen(border, 1f))
                        g.DrawPath(edge, path);
                }
            }

            const TextFormatFlags format = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (DropArrow)
            {
                int inset = Math.Max(10, Font.Height / 2);
                int glyph = Math.Max(4, Font.Height / 4);
                var textBounds = new Rectangle(inset, 0, Math.Max(1, Width - inset * 2 - glyph * 3), Height);
                TextRenderer.DrawText(g, Text, Font, textBounds, text, format | TextFormatFlags.Left | TextFormatFlags.NoPadding);
                float x = Width - inset - glyph, y = Height / 2f;
                using (var stroke = new Pen(text, Math.Max(1.3f, glyph / 3f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(stroke, new[] { new PointF(x - glyph, y - glyph / 3f), new PointF(x, y + glyph / 2f), new PointF(x + glyph, y - glyph / 3f) });
            }
            else
            {
                TextRenderer.DrawText(g, Text, Font, ClientRectangle, text, format | TextFormatFlags.HorizontalCenter);
            }

            if (Focused)
            {
                using (var path = UI.Round(new RectangleF(4, 4, Width - 9, Height - 10), 6))
                using (var pen = new Pen(Primary || DarkSurface ? text : UI.StatusRunningFg))
                {
                    pen.DashStyle = DashStyle.Dot;
                    g.DrawPath(pen, path);
                }
            }
        }
    }

    class Card : Panel
    {
        public Card()
        {
            DoubleBuffered = true;
            BackColor = UI.CardBg;
            ForeColor = UI.Green;
            Padding = new Padding(20);
            Margin = new Padding(0, 0, 0, 14);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(UI.Paper);
            if (Width < 12 || Height < 12)
                return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var shadow = UI.Round(new RectangleF(1, 3, Width - 3, Height - 4), 15))
            using (var b = new SolidBrush(UI.CardShadow))
                e.Graphics.FillPath(b, shadow);
            using (var p = UI.Round(new RectangleF(0, 0, Width - 2, Height - 4), 15))
            {
                using (var b = new SolidBrush(UI.CardBg))
                    e.Graphics.FillPath(b, p);
                using (var pen = new Pen(UI.CardBorder))
                    e.Graphics.DrawPath(pen, p);
            }
        }
    }

    sealed class TimerOverviewCard : Card
    {
        public static Color Surface { get { return UI.HeroSurface; } }
        public static Color BrightText { get { return UI.HeroBrightText; } }
        public static Color Caption { get { return UI.HeroCaption; } }

        public TimerOverviewCard()
        {
            SetStyle(ControlStyles.ResizeRedraw, true);
            BackColor = UI.HeroSurface;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(UI.Paper);
            if (Width < 20 || Height < 20)
                return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = UI.Round(new RectangleF(0, 0, Width - 2, Height - 2), 15))
            {
                using (var fill = new SolidBrush(UI.HeroSurface))
                    e.Graphics.FillPath(fill, path);
                using (var border = new Pen(UI.HeroBorder, 1f))
                    e.Graphics.DrawPath(border, path);
            }
        }
    }

    sealed class FittedClockLabel : Label
    {
        public FittedClockLabel()
        {
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            UseMnemonic = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var bounds = ClientRectangle;
            if (bounds.Width < 12 || bounds.Height < 12 || String.IsNullOrEmpty(Text))
                return;
            const TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
            Size natural = TextRenderer.MeasureText(e.Graphics, Text, Font, new Size(int.MaxValue, int.MaxValue), flags);
            float factor = Math.Min(1, Math.Min((bounds.Width - 5) / (float)Math.Max(1, natural.Width), (bounds.Height - 4) / (float)Math.Max(1, natural.Height)));
            var align = TextAlign == ContentAlignment.MiddleCenter ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left;
            using (var sized = new Font(Font.FontFamily, Math.Max(10, Font.Size * factor), Font.Style))
                TextRenderer.DrawText(e.Graphics, Text, sized, bounds, ForeColor, flags | align);
        }
    }

    sealed class CountdownTrack : Control
    {
        CountdownMilestones milestones;
        double position;
        int next = -1;

        public CountdownTrack()
        {
            DoubleBuffered = true;
            BackColor = UI.HeroSurface;
            SetStyle(ControlStyles.ResizeRedraw, true);
            AccessibleRole = AccessibleRole.ProgressBar;
        }

        public string UpdateProgress(long durationTicks, TimeSpan remaining)
        {
            if (durationTicks <= 0)
                return "";
            if (milestones == null || milestones.Duration.Ticks != durationTicks)
            {
                milestones = new CountdownMilestones(TimeSpan.FromTicks(durationTicks));
                Invalidate();
            }
            double fraction = milestones.Position(remaining);
            int upcoming = milestones.NextIndex(remaining);
            if (position != fraction || next != upcoming)
            {
                position = fraction;
                next = upcoming;
                Invalidate();
            }
            string caption = next < 0 ? "Finish reached" : "Next milestone  ·  " + CountdownMilestones.Name(milestones.Checkpoints[next], false);
            AccessibleDescription = caption;
            return caption;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (milestones == null || Width < 40 || Height < 8)
                return;
            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Math.Max(1, graphics.DpiX / 96f), radius = 3 * scale;
            float start = radius + 2, end = Width - start, y = radius + 3 * scale;
            using (var rail = new Pen(UI.HeroTrackRail, 2 * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var fill = new Pen(UI.BrightAccent, 2 * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var filled = new SolidBrush(UI.BrightAccent))
            using (var future = new SolidBrush(UI.HeroTrackFuture))
            using (var background = new SolidBrush(UI.HeroSurface))
            {
                graphics.DrawLine(rail, start, y, end, y);
                if (position > 0)
                    graphics.DrawLine(fill, start, y, At(position, start, end), y);
                graphics.FillEllipse(filled, start - radius, y - radius, radius * 2, radius * 2);
                for (int i = 0; i < milestones.Checkpoints.Length; i++)
                {
                    float x = At(milestones.Position(milestones.Checkpoints[i]), start, end);
                    var dot = new RectangleF(x - radius, y - radius, radius * 2, radius * 2);
                    graphics.FillEllipse(i == next ? background : next < 0 || i < next ? filled : future, dot);
                    if (i == next)
                        graphics.DrawEllipse(fill, dot);
                }
            }
            DrawLabels(graphics, start, end, (int)Math.Ceiling(y + radius + 3 * scale));
        }

        float At(double fraction, float start, float end)
        {
            return start + (float)(fraction * (end - start));
        }

        void DrawLabels(Graphics graphics, float start, float end, int top)
        {
            const TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            int leftLimit = TextRenderer.MeasureText(graphics, "Start", Font, Size.Empty, flags).Width + 6;
            int finishWidth = TextRenderer.MeasureText(graphics, "Finish", Font, Size.Empty, flags).Width;
            int finishLeft = Width - finishWidth;
            TextRenderer.DrawText(graphics, "Start", Font, new Point(0, top), UI.HeroCaption, flags);
            TextRenderer.DrawText(graphics, "Finish", Font, new Point(finishLeft, top), next < 0 || next == milestones.Checkpoints.Length - 1 ? UI.BrightAccent : UI.HeroCaption, flags);
            for (int i = 0; i < milestones.Checkpoints.Length - 1; i++)
            {
                var checkpoint = milestones.Checkpoints[i];
                string label = CountdownMilestones.Name(checkpoint, true) + " left";
                int width = TextRenderer.MeasureText(graphics, label, Font, Size.Empty, flags).Width;
                int left = (int)Math.Round(At(milestones.Position(checkpoint), start, end)) - width / 2;
                if (left < leftLimit || left + width + 6 > finishLeft)
                    continue;
                TextRenderer.DrawText(graphics, label, Font, new Point(left, top), i == next ? UI.BrightAccent : UI.HeroCaption, flags);
                leftLimit = left + width + 6;
            }
        }
    }

    class SideNav : Button
    {
        public bool Selected;
        public string Kind;
        bool hover;

        public SideNav(string text, string kind)
        {
            Text = text;
            Kind = kind;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Height = 48;
            Dock = DockStyle.Top;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 11);
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(UI.Navy);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Selected || hover)
            {
                using (var p = UI.Round(new RectangleF(8, 3, Width - 16, Height - 6), 10))
                using (var b = new SolidBrush(Selected ? UI.NavSelectedBg : UI.NavHoverBg))
                    g.FillPath(b, p);
                if (Selected)
                {
                    using (var b = new SolidBrush(UI.BrightAccent))
                        g.FillRectangle(b, 8, 16, 3, 16);
                }
            }
            UI.Icon(g, Kind, new Rectangle(24, 13, 22, 22), Selected ? UI.BrightAccent : UI.NavIconInactive);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(58, 0, Width - 62, Height), Selected ? Color.White : UI.NavTextInactive, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            if (Focused)
                ControlPaint.DrawFocusRectangle(g, new Rectangle(10, 5, Width - 20, Height - 10), Color.White, UI.Navy);
        }
    }

    class WorkspaceTabs : TabControl
    {
        public WorkspaceTabs()
        {
            Appearance = TabAppearance.FlatButtons;
            ItemSize = new Size(0, 1);
            SizeMode = TabSizeMode.Fixed;
            Multiline = true;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x1328 && !DesignMode)
            {
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }
    }

    sealed class ThemedTabControl : TabControl
    {
        public ThemedTabControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Padding = new Point(12, 6);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(UI.CardBg);

            if (TabCount == 0)
                return;

            var disp = DisplayRectangle;
            int stripBottom = disp.Top;

            using (var border = new Pen(UI.CardBorder, 1f))
                g.DrawRectangle(border, disp.Left - 2, disp.Top - 2, disp.Width + 3, disp.Height + 3);

            using (var stripLine = new Pen(UI.CardBorder, 1f))
                g.DrawLine(stripLine, 0, stripBottom - 2, Width, stripBottom - 2);

            for (int i = 0; i < TabCount; i++)
            {
                var rect = GetTabRect(i);
                bool active = i == SelectedIndex;
                var tabBounds = new Rectangle(rect.Left, rect.Top + (active ? 0 : 2), rect.Width, Math.Max(1, stripBottom - rect.Top - (active ? 1 : 2)));

                using (var bg = new SolidBrush(active ? UI.CardBg : UI.Paper))
                    g.FillRectangle(bg, tabBounds);

                using (var edge = new Pen(UI.CardBorder, 1f))
                {
                    g.DrawLine(edge, tabBounds.Left, tabBounds.Top, tabBounds.Left, tabBounds.Bottom);
                    g.DrawLine(edge, tabBounds.Left, tabBounds.Top, tabBounds.Right, tabBounds.Top);
                    g.DrawLine(edge, tabBounds.Right, tabBounds.Top, tabBounds.Right, tabBounds.Bottom);
                }

                if (active)
                {
                    using (var accentBar = new SolidBrush(UI.StatusRunningFg))
                        g.FillRectangle(accentBar, tabBounds.Left, tabBounds.Top, tabBounds.Width + 1, 2);
                    using (var cover = new Pen(UI.CardBg, 2f))
                        g.DrawLine(cover, tabBounds.Left + 1, stripBottom - 2, tabBounds.Right - 1, stripBottom - 2);
                }

                using (var font = new Font(Font, active ? FontStyle.Bold : FontStyle.Regular))
                    TextRenderer.DrawText(g, TabPages[i].Text, font, tabBounds, active ? UI.Green : UI.Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }
    }

    sealed class AccentSwatchComboBox : ComboBox
    {
        public AccentSwatchComboBox()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = 24;
            Items.AddRange(UI.Accents);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            bool selected = (e.State & DrawItemState.Selected) != 0;
            bool inDropDown = (e.State & DrawItemState.ComboBoxEdit) == 0;
            Color bg = selected && inDropDown ? UI.SelectionBg : UI.InputBg;
            Color fg = selected && inDropDown ? UI.SelectionFg : UI.Green;
            using (var brush = new SolidBrush(bg))
                e.Graphics.FillRectangle(brush, e.Bounds);

            if (e.Index >= 0 && e.Index < Items.Count)
            {
                var preset = (AccentPreset)Items[e.Index];
                var oldMode = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int dotSize = Math.Max(10, Math.Min(14, e.Bounds.Height - 8));
                int dotY = e.Bounds.Top + (e.Bounds.Height - dotSize) / 2;
                var dotRect = new Rectangle(e.Bounds.Left + 7, dotY, dotSize, dotSize);
                using (var fill = new SolidBrush(preset.Primary))
                    e.Graphics.FillEllipse(fill, dotRect);
                using (var ring = new Pen(UI.IsDark ? Color.FromArgb(90, 255, 255, 255) : Color.FromArgb(50, 0, 0, 0), 1f))
                    e.Graphics.DrawEllipse(ring, dotRect);
                e.Graphics.SmoothingMode = oldMode;

                var textRect = new Rectangle(dotRect.Right + 8, e.Bounds.Top, Math.Max(1, e.Bounds.Right - dotRect.Right - 10), e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, preset.Name, Font, textRect, fg,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }

            if ((e.State & DrawItemState.Focus) != 0 && (e.State & DrawItemState.NoFocusRect) == 0)
                e.DrawFocusRectangle();
        }
    }

    class ToggleCheck : CheckBox
    {
        public ToggleCheck()
        {
            AutoSize = false;
            Size = new Size(680, 46);
            Font = new Font("Segoe UI", 10);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(UI.EffectiveBackColor(Parent));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color track = Checked ? (Enabled ? UI.Teal : UI.DisabledBorder) : UI.ToggleOffTrack;
            using (var p = UI.Round(new RectangleF(0, 13, 38, 21), 10))
            using (var b = new SolidBrush(track))
                g.FillPath(b, p);
            using (var b = new SolidBrush(Color.White))
                g.FillEllipse(b, Checked ? 20 : 3, 16, 15, 15);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(52, 0, Width - 54, Height), Enabled ? UI.Green : UI.DisabledText, TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            if (Focused)
                ControlPaint.DrawFocusRectangle(g, new Rectangle(46, 3, Width - 48, Height - 6));
        }
    }

    class ClockFace : Control
    {
        public ClockFace()
        {
            DoubleBuffered = true;
            Size = new Size(240, 240);
            BackColor = UI.CardBg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(UI.CardBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = Width / 2f, cy = Height / 2f, r = Math.Min(cx, cy) - 12;
            if (r < 10)
                return;
            using (var b = new SolidBrush(UI.ClockDialBg))
                g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);
            using (var ring = new Pen(UI.CardBorder, 1.5f))
                g.DrawEllipse(ring, cx - r, cy - r, r * 2, r * 2);
            for (int i = 0; i < 60; i++)
            {
                double a = i * Math.PI / 30 - Math.PI / 2;
                float inside = r - (i % 5 == 0 ? 15 : 7);
                using (var p = new Pen(i % 5 == 0 ? UI.Green : UI.Line, i % 5 == 0 ? 2 : 1))
                    g.DrawLine(p, (float)(cx + Math.Cos(a) * inside), (float)(cy + Math.Sin(a) * inside), (float)(cx + Math.Cos(a) * (r - 2)), (float)(cy + Math.Sin(a) * (r - 2)));
            }
            var now = DateTime.Now;
            Hand(g, cx, cy, r * .49, (now.Hour % 12 + now.Minute / 60.0) * Math.PI / 6, UI.Green, 6);
            Hand(g, cx, cy, r * .72, (now.Minute + now.Second / 60.0) * Math.PI / 30, UI.Green, 4);
            Hand(g, cx, cy, r * .8, now.Second * Math.PI / 30, UI.StatusRunningFg, 2);
            using (var b = new SolidBrush(UI.StatusRunningFg))
                g.FillEllipse(b, cx - 5, cy - 5, 10, 10);
        }

        void Hand(Graphics g, float x, float y, double length, double a, Color c, float width)
        {
            using (var p = new Pen(c, width))
            {
                p.EndCap = LineCap.Round;
                g.DrawLine(p, x, y, (float)(x + Math.Sin(a) * length), (float)(y - Math.Cos(a) * length));
            }
        }
    }
}
