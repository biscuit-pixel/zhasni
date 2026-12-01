using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Zhasni
{
    /// <summary>Tokeny a kreslenie podľa design systému møušn.</summary>
    static class Ms
    {
        public static readonly Color SignalColor = Hex("#E80700"), TextColor = Hex("#EDECE6"), OrbitColor = Hex("#34343A");
        public static readonly Brush Bg = B("#060607"), Surface = B("#0D0D0F"), KeyFill = B("#1C1C1F"),
            Line = B("#1F1F23"), LineStrong = B("#2A2A2E"), Orbit = B("#34343A"),
            Text = B("#EDECE6"), Muted = B("#B5B4AE"), Subtle = B("#8A8A86"),
            Signal = B("#E80700"), SignalHot = B("#FF5A4A"), SignalTint = B("#1FE80700"),
            Amber = B("#FB9600"), White = B("#FFFFFF");

        // Názvy rodín tak, ako ich vidí WPF (Fonts.GetFontFamilies), nie ako ich volá Google.
        // Pri preklepe WPF potichu použije Segoe.
        // Vložený font WPF nájde len cez základnú URI + relatívnu cestu, celá pack cesta v jednom reťazci nestačí.
        static FontFamily Font(string name)
        {
            return new FontFamily(new Uri("pack://application:,,,/zhasni;component/"), "./fonts/#" + name);
        }

        public static readonly FontFamily Display = Font("Bitcount Prop Single Open Default");
        public static readonly FontFamily Sans = Font("Bricolage Grotesque 14pt");
        public static readonly FontFamily Mono = Font("Martian Mono Condensed");

        public static bool Motion { get { return SystemParameters.ClientAreaAnimation; } }

        static Color Hex(string s) { return (Color)ColorConverter.ConvertFromString(s); }
        static Brush B(string s) { Brush b = new SolidColorBrush(Hex(s)); b.Freeze(); return b; }

        /// <summary>Popisok: veľké písmená, riedko. WPF nemá letter-spacing, preto vlasové medzery.</summary>
        public static string Caps(string s)
        {
            return string.Join(" ", s.ToUpperInvariant().ToCharArray());
        }

        public static Pen Stroke(Brush brush, double width)
        {
            Pen p = new Pen(brush, width);
            p.Freeze();
            return p;
        }

        public static FormattedText Type(Visual v, string text, FontFamily font, double size, int weight, Brush brush)
        {
            FontStretch stretch = font == Mono ? FontStretches.Condensed : FontStretches.Normal;
            return new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                new Typeface(font, FontStyles.Normal, FontWeight.FromOpenTypeWeight(weight), stretch),
                size, brush, VisualTreeHelper.GetDpi(v).PixelsPerDip);
        }

        /// <summary>Obdĺžnik so zrezaným pravým horným a ľavým dolným rohom.</summary>
        public static Geometry Cut(double w, double h, double c, double inset)
        {
            StreamGeometry g = new StreamGeometry();
            using (StreamGeometryContext x = g.Open())
            {
                x.BeginFigure(new Point(inset, inset), true, true);
                x.PolyLineTo(new[]
                {
                    new Point(w - c - inset, inset), new Point(w - inset, c + inset),
                    new Point(w - inset, h - inset), new Point(c + inset, h - inset),
                    new Point(inset, h - c - inset)
                }, true, false);
            }
            g.Freeze();
            return g;
        }

        public static void Slash(DrawingContext dc, Point center, double length, double width)
        {
            double d = length / 2 * Math.Sqrt(0.5);
            Point a = new Point(center.X - d, center.Y + d), b = new Point(center.X + d, center.Y - d);
            dc.PushOpacity(0.16);
            dc.DrawLine(Stroke(Signal, width + 8), a, b);
            dc.DrawLine(Stroke(Signal, width + 4), a, b);
            dc.Pop();
            dc.DrawLine(Stroke(Signal, width), a, b);
        }

        public static void Animate(UIElement e, DependencyProperty p, double to, double seconds, bool spring)
        {
            if (!Motion) { e.BeginAnimation(p, null); e.SetValue(p, to); return; }
            DoubleAnimation a = new DoubleAnimation(to, TimeSpan.FromSeconds(seconds));
            if (spring) a.EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.6 };
            else a.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut };
            e.BeginAnimation(p, a);
        }

        public static DependencyProperty Level(string name, Type owner)
        {
            return DependencyProperty.Register(name, typeof(double), owner,
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        }

        /// <summary>Viditeľný fokus len pri ovládaní klávesnicou.</summary>
        public static Style FocusRing()
        {
            FrameworkElementFactory r = new FrameworkElementFactory(typeof(System.Windows.Shapes.Rectangle));
            r.SetValue(System.Windows.Shapes.Shape.StrokeProperty, Signal);
            r.SetValue(System.Windows.Shapes.Shape.StrokeThicknessProperty, 2.0);
            r.SetValue(FrameworkElement.MarginProperty, new Thickness(-4));
            Style s = new Style();
            s.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate { VisualTree = r }));
            return s;
        }
    }

    sealed class Key : Button
    {
        static readonly DependencyProperty BeamProperty = Ms.Level("Beam", typeof(Key));
        const double C = 14;

        public string Legend = "";
        public bool Primary;

        public Key()
        {
            Template = null;
            FocusVisualStyle = null; // fokus ukazuje lúč
            Cursor = Cursors.Hand;
            Height = 72;
            IsEnabledChanged += delegate { InvalidateVisual(); };
        }

        void UpdateBeam()
        {
            bool keyboard = IsKeyboardFocused && InputManager.Current.MostRecentInputDevice is KeyboardDevice;
            Ms.Animate(this, BeamProperty, IsMouseOver || keyboard ? 1 : 0, 0.7, false);
            InvalidateVisual();
        }

        protected override void OnMouseEnter(MouseEventArgs e) { base.OnMouseEnter(e); UpdateBeam(); }
        protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); UpdateBeam(); }
        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) { base.OnGotKeyboardFocus(e); UpdateBeam(); }
        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) { base.OnLostKeyboardFocus(e); UpdateBeam(); }
        protected override void OnIsPressedChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnIsPressedChanged(e);
            RenderTransform = new TranslateTransform(0, IsPressed ? 2 : 0);
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w < 40) return;
            Geometry shape = Ms.Cut(w, h, C, 1);
            dc.PushOpacity(IsEnabled ? 1 : 0.35);

            Pen edge = new Pen(Primary ? Ms.Signal : Ms.LineStrong, 1.5);
            if (!IsEnabled) edge.DashStyle = new DashStyle(new double[] { 3, 3 }, 0);
            dc.DrawGeometry(Primary ? Ms.SignalTint : Brushes.Transparent, edge, shape);

            double beam = (double)GetValue(BeamProperty);
            if (beam > 0.001 && IsEnabled)
            {
                double length = 2 * (w + h - 4) - 2 * C * (2 - Math.Sqrt(2));
                Pen p = new Pen(Primary ? Ms.Text : Ms.SignalHot, 2) { DashCap = PenLineCap.Flat };
                p.DashStyle = new DashStyle(new double[] { length * beam / 2, length }, 0);
                dc.DrawGeometry(null, p, shape);
            }

            FormattedText legend = Ms.Type(this, Ms.Caps(Legend), Ms.Mono, 10, 400, Primary ? Ms.Muted : Ms.Subtle);
            FormattedText label = Ms.Type(this, (string)Content, Ms.Display, 24,
                IsMouseOver && IsEnabled ? 500 : 300, Primary ? Ms.White : Ms.Text);
            dc.DrawText(legend, new Point(18, 12));
            dc.DrawText(label, new Point(18, h - label.Height - 8));
            dc.Pop();
        }
    }

    /// <summary>Štítok; v skupine sa správa ako rádio, samostatne ako tlačidlo.</summary>
    sealed class Tag : RadioButton
    {
        public bool Large;

        public Tag()
        {
            Template = null;
            FocusVisualStyle = Ms.FocusRing();
            Cursor = Cursors.Hand;
            Margin = new Thickness(0, 0, 8, 0);
            IsEnabledChanged += delegate { InvalidateVisual(); };
            Checked += delegate { InvalidateVisual(); };
            Unchecked += delegate { InvalidateVisual(); };
        }

        FormattedText Label(Brush b)
        {
            return Ms.Type(this, (string)Content, Ms.Display, Large ? 22 : 18, 400, b);
        }

        protected override Size MeasureOverride(Size available)
        {
            return new Size(Math.Ceiling(Label(Ms.Text).WidthIncludingTrailingWhitespace) + (Large ? 32 : 24), Large ? 40 : 30);
        }

        protected override void OnMouseEnter(MouseEventArgs e) { base.OnMouseEnter(e); InvalidateVisual(); }
        protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); InvalidateVisual(); }

        protected override void OnRender(DrawingContext dc)
        {
            bool on = IsChecked == true;
            dc.PushOpacity(IsEnabled ? 1 : 0.35);
            Brush ink = on ? Ms.White : IsMouseOver ? Ms.Text : Ms.Muted;
            dc.DrawGeometry(on ? Ms.Signal : Brushes.Transparent, Ms.Stroke(on ? Ms.Signal : ink, 1),
                Ms.Cut(ActualWidth, ActualHeight, 7, 0.5));
            FormattedText t = Label(ink);
            dc.DrawText(t, new Point((ActualWidth - t.Width) / 2, (ActualHeight - t.Height) / 2));
            dc.Pop();
        }
    }

    /// <summary>Záložka: pred aktívnou sa rozvinie malá lomka.</summary>
    sealed class Tab : RadioButton
    {
        static readonly DependencyProperty OpenProperty = Ms.Level("Open", typeof(Tab));

        public Tab()
        {
            Template = null;
            FocusVisualStyle = Ms.FocusRing();
            Cursor = Cursors.Hand;
            Margin = new Thickness(0, 0, 20, 0);
            IsEnabledChanged += delegate { InvalidateVisual(); };
            Checked += delegate { Ms.Animate(this, OpenProperty, 1, 0.45, true); };
            Unchecked += delegate { Ms.Animate(this, OpenProperty, 0, 0.3, false); };
        }

        FormattedText Label(Brush b) { return Ms.Type(this, (string)Content, Ms.Sans, 15, 600, b); }

        protected override Size MeasureOverride(Size available)
        {
            return new Size(Math.Ceiling(Label(Ms.Text).Width) + 20, 28);
        }

        protected override void OnMouseEnter(MouseEventArgs e) { base.OnMouseEnter(e); InvalidateVisual(); }
        protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); InvalidateVisual(); }

        protected override void OnRender(DrawingContext dc)
        {
            dc.PushOpacity(IsEnabled ? 1 : 0.35);
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            double open = Math.Max(0, (double)GetValue(OpenProperty));
            if (open > 0.01) Ms.Slash(dc, new Point(8, ActualHeight / 2), 16 * open, 2);
            FormattedText t = Label(IsChecked == true || IsMouseOver ? Ms.Text : Ms.Subtle);
            dc.DrawText(t, new Point(20, (ActualHeight - t.Height) / 2));
            dc.Pop();
        }
    }

    /// <summary>Checkbox: zaškrtnutá planéta dostane prstenec, teda ø.</summary>
    sealed class Saturn : CheckBox
    {
        static readonly DependencyProperty RingProperty = Ms.Level("Ring", typeof(Saturn));

        public Saturn()
        {
            Template = null;
            FocusVisualStyle = Ms.FocusRing();
            Cursor = Cursors.Hand;
            Checked += delegate { Ms.Animate(this, RingProperty, 1, 0.55, true); };
            Unchecked += delegate { Ms.Animate(this, RingProperty, 0, 0.3, false); };
            IsEnabledChanged += delegate { InvalidateVisual(); };
        }

        FormattedText Label() { return Ms.Type(this, (string)Content, Ms.Sans, 15, 400, Ms.Muted); }

        protected override Size MeasureOverride(Size available)
        {
            return new Size(Math.Ceiling(Label().Width) + 54, 44);
        }

        protected override void OnRender(DrawingContext dc)
        {
            bool on = IsChecked == true;
            double ring = Math.Max(0, (double)GetValue(RingProperty));
            Point c = new Point(20, ActualHeight / 2);
            dc.PushOpacity(IsEnabled ? 1 : 0.35);
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            dc.DrawEllipse(on ? Ms.KeyFill : null, Ms.Stroke(on ? Ms.Text : Ms.Subtle, 2), c, 9, 9);
            if (ring > 0.01)
            {
                dc.PushTransform(new RotateTransform(-45, c.X, c.Y));
                dc.DrawEllipse(null, Ms.Stroke(Ms.Signal, 2), c, 20 * ring, 5.5 * ring);
                dc.Pop();
            }
            FormattedText t = Label();
            dc.DrawText(t, new Point(50, (ActualHeight - t.Height) / 2));
            dc.Pop();
        }
    }

    /// <summary>
    /// Polkruhová dráha z 31 bodiek. Value sú minúty. Počas odpočtu ukazuje zvyšok a nedá sa ťahať.
    /// </summary>
    sealed class Arc : Slider
    {
        const int N = 31;
        const double Cx = 190, Cy = 190, R = 160;

        readonly double[] lit = new double[N], red = new double[N];
        bool animating;
        TimeSpan lastFrame;
        double? progress;
        string text = "";

        public Arc()
        {
            Template = null;
            FocusVisualStyle = Ms.FocusRing();
            Width = 380;
            Height = 224;
            Minimum = Scale.Min;
            Maximum = Scale.Max;
            SmallChange = 1;
            LargeChange = 15;
            Cursor = Cursors.Hand;
            ValueChanged += delegate { Refresh(); };
            Loaded += delegate { Refresh(); };
            Unloaded += delegate { StopAnimating(); };
        }

        /// <summary>null = nastavovanie, 0..1 = zostávajúci podiel odpočtu.</summary>
        public void Show(string centerText, double? remaining)
        {
            if (text == centerText && progress == remaining) return;
            text = centerText;
            progress = remaining;
            Refresh();
        }

        double Pos { get { return progress.HasValue ? progress.Value : Scale.ToPosition(Value); } }

        static Point At(double pos)
        {
            double a = Math.PI * (1 - pos);
            return new Point(Cx + R * Math.Cos(a), Cy - R * Math.Sin(a));
        }

        void Refresh()
        {
            InvalidateVisual();
            if (!Ms.Motion) { Step(1); return; }
            if (animating || !IsLoaded) return;
            animating = true;
            lastFrame = TimeSpan.Zero;
            CompositionTarget.Rendering += Frame;
        }

        void StopAnimating()
        {
            if (!animating) return;
            animating = false;
            CompositionTarget.Rendering -= Frame;
        }

        void Frame(object sender, EventArgs e)
        {
            TimeSpan now = ((RenderingEventArgs)e).RenderingTime;
            double dt = lastFrame == TimeSpan.Zero ? 0.016 : (now - lastFrame).TotalSeconds;
            lastFrame = now;
            if (dt <= 0) return;
            // Svetlo plynie: doznie približne za pol sekundy.
            if (!Step(1 - Math.Exp(-dt / 0.12))) StopAnimating();
            InvalidateVisual();
        }

        bool Step(double k)
        {
            int cur = (int)Math.Round(Pos * (N - 1));
            bool moving = false;
            for (int i = 0; i < N; i++)
            {
                double a = (i <= cur ? 1 : 0) - lit[i], b = (i == cur ? 1 : 0) - red[i];
                if (Math.Abs(a) > 0.005 || Math.Abs(b) > 0.005) { moving = true; lit[i] += a * k; red[i] += b * k; }
                else { lit[i] += a; red[i] += b; }
            }
            return moving;
        }

        void SetFromMouse(MouseEventArgs e)
        {
            Point p = e.GetPosition(this);
            double angle = Math.Atan2(Math.Max(0, Cy - p.Y), p.X - Cx);
            Value = Scale.FromPosition(1 - angle / Math.PI);
        }

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            e.Handled = true;
            if (progress.HasValue) return;
            Focus();
            CaptureMouse();
            SetFromMouse(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (IsMouseCaptured && !progress.HasValue) SetFromMouse(e);
        }

        protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (IsMouseCaptured) ReleaseMouseCapture();
            e.Handled = true;
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            e.Handled = true;
            if (!progress.HasValue) Value += e.Delta > 0 ? 1 : -1;
        }

        protected override Size MeasureOverride(Size available) { return new Size(380, 224); }

        static Color Mix(Color a, Color b, double t)
        {
            return Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }

        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            for (int i = 0; i < N; i++)
            {
                Color c = Mix(Mix(Ms.OrbitColor, Ms.TextColor, lit[i]), Ms.SignalColor, red[i]);
                double r = 3.5 * (1 + 0.3 * red[i]);
                dc.DrawEllipse(new SolidColorBrush(c), null, At((double)i / (N - 1)), r, r);
            }

            Point thumb = At(Pos);
            dc.DrawEllipse(Ms.Surface, Ms.Stroke(Ms.Text, 2.5), thumb, 16, 16);
            Ms.Slash(dc, thumb, 46, 3);

            bool counting = progress.HasValue;
            FormattedText value = Ms.Type(this, text, Ms.Display, counting ? 54 : 76, 200, Ms.Text);
            dc.DrawText(value, new Point(Cx - value.Width / 2, 162 - value.Height / 2));
            FormattedText cap = Ms.Type(this, Ms.Caps(counting
                ? L.T("zostáva", "remaining")
                : L.T("hodiny : minúty", "hours : minutes")), Ms.Mono, 11, 400, Ms.Subtle);
            dc.DrawText(cap, new Point(Cx - cap.Width / 2, 206));
        }
    }

    /// <summary>Pole na čas: zrezaný box, HUD rohy pri fokuse a bodka za každý znak.</summary>
    sealed class TimeField : Grid
    {
        static readonly DependencyProperty FocusLevelProperty = Ms.Level("FocusLevel", typeof(TimeField));
        public readonly TextBox Box;

        public TimeField()
        {
            Width = 260;
            Height = 130;
            Box = new TextBox
            {
                MaxLength = 5, FontFamily = Ms.Display, FontSize = 76, FontWeight = FontWeights.ExtraLight,
                Foreground = Ms.Text, CaretBrush = Ms.Signal, SelectionBrush = Ms.Signal,
                Background = Brushes.Transparent, BorderThickness = new Thickness(0), FocusVisualStyle = null,
                TextAlignment = TextAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 4, 8, 22)
            };
            // Bez predvolenej šablóny, tá pri hoveri kreslí modrý rám.
            FrameworkElementFactory host = new FrameworkElementFactory(typeof(ScrollViewer), "PART_ContentHost");
            host.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            host.SetValue(Control.FocusableProperty, false);
            Box.Template = new ControlTemplate(typeof(TextBox)) { VisualTree = host };
            Children.Add(Box);

            Box.TextChanged += delegate { InvalidateVisual(); };
            Box.GotKeyboardFocus += delegate { Ms.Animate(this, FocusLevelProperty, 1, 0.3, true); };
            Box.LostKeyboardFocus += delegate { Ms.Animate(this, FocusLevelProperty, 0, 0.3, false); };
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight - 18;
            dc.DrawGeometry(Ms.Bg, Ms.Stroke(Ms.LineStrong, 1), Ms.Cut(w, h, 12, 0.5));

            double f = Math.Max(0, (double)GetValue(FocusLevelProperty));
            if (f > 0.01)
            {
                Pen p = Ms.Stroke(Ms.Signal, 2);
                double o = 6 * f, l = 10;
                dc.PushOpacity(Math.Min(1, f));
                foreach (int sx in new[] { 0, 1 })
                    foreach (int sy in new[] { 0, 1 })
                    {
                        double x = sx == 0 ? -o : w + o, y = sy == 0 ? -o : h + o;
                        dc.DrawLine(p, new Point(x, y), new Point(x + (sx == 0 ? l : -l), y));
                        dc.DrawLine(p, new Point(x, y), new Point(x, y + (sy == 0 ? l : -l)));
                    }
                dc.Pop();
            }

            int n = Box.Text.Length;
            for (int i = 0; i < Box.MaxLength; i++)
            {
                bool last = i == n - 1;
                double r = last ? 3.75 : 2.5;
                dc.DrawEllipse(last ? Ms.Signal : i < n ? Ms.Text : Ms.LineStrong, null,
                    new Point(w / 2 + (i - (Box.MaxLength - 1) / 2.0) * 11, h + 13), r, r);
            }
        }
    }

    /// <summary>SK / EN v titulke, svieti aktívny jazyk.</summary>
    sealed class LangSwitch : Button
    {
        public LangSwitch()
        {
            Template = null;
            FocusVisualStyle = Ms.FocusRing();
            Cursor = Cursors.Hand;
            Width = 58;
            Height = 28;
        }

        protected override void OnMouseEnter(MouseEventArgs e) { base.OnMouseEnter(e); InvalidateVisual(); }
        protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); InvalidateVisual(); }

        void Draw(DrawingContext dc, string code, bool on, double center)
        {
            FormattedText t = Ms.Type(this, Ms.Caps(code), Ms.Mono, 11, 400,
                on ? Ms.Text : IsMouseOver ? Ms.Muted : Ms.Subtle);
            dc.DrawText(t, new Point(center - t.Width / 2, (ActualHeight - t.Height) / 2));
        }

        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            double cx = ActualWidth / 2, cy = ActualHeight / 2;
            Draw(dc, "sk", !L.English, cx - 17);
            Draw(dc, "en", L.English, cx + 17);
            dc.DrawLine(Ms.Stroke(Ms.Subtle, 1), new Point(cx - 4, cy + 4), new Point(cx + 4, cy - 4));
        }
    }

    /// <summary>Bodka v titulke okna.</summary>
    sealed class WindowDot : Button
    {
        public Brush Fill;

        public WindowDot()
        {
            Template = null;
            FocusVisualStyle = Ms.FocusRing();
            Cursor = Cursors.Hand;
            Width = 24;
            Height = 24;
        }

        protected override void OnMouseEnter(MouseEventArgs e) { base.OnMouseEnter(e); InvalidateVisual(); }
        protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); InvalidateVisual(); }

        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            double r = IsMouseOver ? 7 : 5.5;
            dc.DrawEllipse(Fill, null, new Point(ActualWidth / 2, ActualHeight / 2), r, r);
        }
    }
}
