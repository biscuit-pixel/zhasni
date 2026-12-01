using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("zhasni")]
[assembly: AssemblyProduct("møušn zhasni")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace Zhasni
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // --dry-run: všetko beží naozaj, len sa nakoniec nič neuspí ani nevypne.
            bool dryRun = args.Contains("--dry-run");
            // --lang sk|en: jazyk len pre toto spustenie, má prednosť pred uloženým.
            int at = Array.IndexOf(args, "--lang");
            string lang = at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
            string id = dryRun ? "mousn.zhasni.dry" : "mousn.zhasni";

            bool first;
            using (Mutex mutex = new Mutex(true, "Local\\" + id, out first))
            using (EventWaitHandle wake = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\" + id + ".show"))
            {
                // Druhé spustenie len ukáže to prvé, dva odpočty naraz nechceš.
                if (!first) { wake.Set(); return; }

                Application app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                MainWindow window = new MainWindow(dryRun, lang);
                app.SessionEnding += delegate { window.AllowExit(); };
                RegisteredWaitHandle wait = ThreadPool.RegisterWaitForSingleObject(wake,
                    delegate { window.Dispatcher.BeginInvoke(new Action(window.Reveal)); }, null, -1, false);
                app.Run(window);
                wait.Unregister(null);
                GC.KeepAlive(mutex);
            }
        }
    }

    sealed class MainWindow : Window
    {
        readonly bool dryRun;
        readonly Countdown countdown = new Countdown();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        readonly Dictionary<PowerAction, Tag> actions = new Dictionary<PowerAction, Tag>();
        readonly List<Tag> presets = new List<Tag>();
        readonly Tab inTab = new Tab { GroupName = "mode" };
        readonly Tab atTab = new Tab { GroupName = "mode" };
        readonly Arc arc = new Arc();
        readonly TimeField field = new TimeField();
        readonly TextBlock status = new TextBlock(), note = new TextBlock();
        readonly Saturn force = new Saturn();
        readonly Key startKey = new Key { Legend = "enter", Primary = true, IsDefault = true };
        readonly Key addKey = new Key();
        readonly Key cancelKey = new Key { Legend = "esc", Primary = true, IsCancel = true };
        readonly Grid armedKeys = new Grid();
        readonly Forms.NotifyIcon tray = new Forms.NotifyIcon();
        readonly LangSwitch langSwitch = new LangSwitch();
        readonly List<Action> texts = new List<Action>(); // prepíšu sa pri zmene jazyka

        PowerAction armedAction;
        bool armedForce, exiting, trayHintShown;
        Func<string> message; // jednorazová správa, zmizne pri ďalšej zmene; funkcia kvôli prepnutiu jazyka
        bool messageIsError;

        static string SettingsPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "zhasni", "nastavenia.txt");
            }
        }

        public MainWindow(bool dryRun, string lang)
        {
            this.dryRun = dryRun;
            Title = "zhasni";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.CanMinimize;
            SizeToContent = SizeToContent.WidthAndHeight;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            UseLayoutRounding = true;
            FontFamily = Ms.Sans;
            Icon = BitmapFrame.Create(new Uri("pack://application:,,,/zhasni;component/assets/icon.png"));

            BuildLayout();
            BuildTray();
            WireEvents();
            LoadSettings();
            L.Set(lang);
            ApplyLanguage();

            timer.Tick += delegate { OnTick(); };
            timer.Start();
            UpdateUi();
        }

        // ---------- skladanie okna ----------

        /// <summary>Text, ktorý sa nastaví pri štarte aj pri každej zmene jazyka.</summary>
        void Say(Func<string> text, Action<string> apply)
        {
            texts.Add(delegate { apply(text()); });
        }

        void Label(ContentControl control, Func<string> text)
        {
            control.Content = text();
            Say(text, delegate(string s)
            {
                control.Content = s;
                AutomationProperties.SetName(control, s);
                control.InvalidateMeasure();
                control.InvalidateVisual();
            });
        }

        void ApplyLanguage()
        {
            foreach (Action a in texts) a();
            arc.InvalidateVisual();
            langSwitch.InvalidateVisual();
            UpdateUi();
        }

        TextBlock Caption(Func<string> text, Brush brush)
        {
            TextBlock block = new TextBlock
            {
                FontFamily = Ms.Mono, FontStretch = FontStretches.Condensed,
                FontSize = 11, Foreground = brush, VerticalAlignment = VerticalAlignment.Center
            };
            Say(text, delegate(string s) { block.Text = Ms.Caps(s); });
            return block;
        }

        static StackPanel Row(double top, params UIElement[] items)
        {
            StackPanel p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, top, 0, 0) };
            foreach (UIElement i in items) p.Children.Add(i);
            return p;
        }

        void BuildLayout()
        {
            StackPanel body = new StackPanel { Margin = new Thickness(28, 22, 28, 26), Width = 404 };

            body.Children.Add(Caption(() => L.T("01 · čo spraviť", "01 · what to do"), Ms.Subtle));
            StackPanel actionRow = Row(12);
            AddAction(actionRow, PowerAction.Sleep, () => L.T("uspať", "sleep"));
            AddAction(actionRow, PowerAction.Hibernate, () => L.T("hibernovať", "hibernate"));
            AddAction(actionRow, PowerAction.Shutdown, () => L.T("vypnúť", "shut down"));
            body.Children.Add(actionRow);

            body.Children.Add(new FrameworkElement { Height = 24 });
            body.Children.Add(Caption(() => L.T("02 · kedy", "02 · when"), Ms.Subtle));
            Label(inTab, () => L.T("o chvíľu", "in a while"));
            Label(atTab, () => L.T("presne o", "at exactly"));
            body.Children.Add(Row(8, inTab, atTab));

            Grid dial = new Grid { Height = 236, Margin = new Thickness(0, 8, 0, 0) };
            AutomationProperties.SetAutomationId(arc, "minutes");
            AutomationProperties.SetAutomationId(field.Box, "time");
            Say(() => L.T("Minúty do akcie", "Minutes until it happens"),
                delegate(string s) { AutomationProperties.SetName(arc, s); });
            Say(() => L.T("Čas v tvare hodiny a minúty", "Time in hours and minutes, 24-hour clock"),
                delegate(string s) { AutomationProperties.SetName(field.Box, s); });
            dial.Children.Add(arc);
            dial.Children.Add(field);
            body.Children.Add(dial);

            StackPanel presetRow = Row(8);
            presetRow.HorizontalAlignment = HorizontalAlignment.Center;
            foreach (int m in new[] { 15, 30, 60, 90, 120 })
            {
                int minutes = m;
                Tag t = new Tag { Content = minutes.ToString("000"), GroupName = "preset", ToolTip = minutes + " min" };
                Say(() => minutes + L.T(" minút", " minutes"), delegate(string s) { AutomationProperties.SetName(t, s); });
                t.Click += delegate { inTab.IsChecked = true; arc.Value = minutes; };
                presets.Add(t);
                presetRow.Children.Add(t);
            }
            presets[presets.Count - 1].Margin = new Thickness(0);
            body.Children.Add(presetRow);

            status.FontSize = 17;
            status.FontWeight = FontWeights.SemiBold;
            status.Foreground = Ms.Text;
            status.TextWrapping = TextWrapping.Wrap;
            status.MinHeight = 24;
            status.Margin = new Thickness(0, 20, 0, 0);
            AutomationProperties.SetAutomationId(status, "status");
            AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
            body.Children.Add(status);

            Grid noteRow = new Grid { Height = 44 };
            note.FontSize = 15;
            note.Foreground = Ms.Muted;
            note.VerticalAlignment = VerticalAlignment.Center;
            force.HorizontalAlignment = HorizontalAlignment.Left;
            noteRow.Children.Add(note);
            noteRow.Children.Add(force);
            body.Children.Add(noteRow);

            Label(force, () => L.T("Zavrieť aj neuložené.", "Close unsaved work too."));
            Label(startKey, () => L.T("Spustiť", "Start"));
            Label(cancelKey, () => L.T("Zrušiť", "Cancel"));
            Say(() => L.T("pridať", "add"), delegate(string s) { addKey.Legend = s; });
            Label(addKey, () => "+10 min");
            armedKeys.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            armedKeys.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            armedKeys.ColumnDefinitions.Add(new ColumnDefinition());
            Grid.SetColumn(cancelKey, 2);
            armedKeys.Children.Add(addKey);
            armedKeys.Children.Add(cancelKey);
            Grid keys = new Grid { Margin = new Thickness(0, 12, 0, 0) };
            keys.Children.Add(startKey);
            keys.Children.Add(armedKeys);
            body.Children.Add(keys);

            DockPanel root = new DockPanel();
            UIElement title = BuildTitleBar();
            DockPanel.SetDock(title, Dock.Top);
            root.Children.Add(title);
            root.Children.Add(body);

            // Tieň má vlastný podklad, aby sa neprekresľoval s obsahom.
            Grid shell = new Grid { Margin = new Thickness(28, 20, 28, 36) };
            shell.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(14), Background = Ms.Surface,
                Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 8, Direction = 270, Opacity = 0.6 }
            });
            shell.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(14), Background = Ms.Surface,
                BorderBrush = Ms.LineStrong, BorderThickness = new Thickness(1), Child = root
            });
            Content = shell;
        }

        void AddAction(Panel row, PowerAction action, Func<string> label)
        {
            Tag t = new Tag { Large = true, GroupName = "action" };
            Label(t, label);
            t.IsEnabled = Power.IsAvailable(action);
            if (!t.IsEnabled)
            {
                Say(() => L.T("Toto tvoj Windows nemá zapnuté.", "Your Windows doesn't have this turned on."),
                    delegate(string s) { t.ToolTip = s; });
                ToolTipService.SetShowOnDisabled(t, true);
            }
            t.Checked += delegate { if (action != PowerAction.Shutdown) force.IsChecked = false; Changed(); };
            actions[action] = t;
            row.Children.Add(t);
        }

        UIElement BuildTitleBar()
        {
            WindowDot close = new WindowDot { Fill = Ms.Signal };
            WindowDot minimize = new WindowDot { Fill = Ms.Subtle };
            AutomationProperties.SetAutomationId(close, "close");
            AutomationProperties.SetAutomationId(langSwitch, "lang");
            Say(() => L.T("Zavrieť", "Close"),
                delegate(string s) { close.ToolTip = s; AutomationProperties.SetName(close, s); });
            Say(() => L.T("Minimalizovať", "Minimize"),
                delegate(string s) { minimize.ToolTip = s; AutomationProperties.SetName(minimize, s); });
            Say(() => L.T("Switch to English", "Prepnúť do slovenčiny"), // ponúka druhý jazyk
                delegate(string s) { langSwitch.ToolTip = s; AutomationProperties.SetName(langSwitch, s); });
            langSwitch.Margin = new Thickness(0, 0, 12, 0);
            DockPanel.SetDock(langSwitch, Dock.Right);
            close.Click += delegate { Close(); };
            minimize.Click += delegate { WindowState = WindowState.Minimized; };

            Image logo = new Image
            {
                Source = new BitmapImage(new Uri("pack://application:,,,/zhasni;component/assets/mo.png")),
                Height = 18, Margin = new Thickness(14, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center
            };
            RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
            AutomationProperties.SetName(logo, "mø");

            StackPanel left = Row(0, close, minimize,
                new WindowDot { Fill = Ms.Orbit, IsHitTestVisible = false, Focusable = false },
                logo, Caption(() => "zhasni", Ms.Muted));
            left.Margin = new Thickness(12, 0, 0, 0);

            DockPanel bar = new DockPanel { LastChildFill = false };
            bar.Children.Add(left);
            bar.Children.Add(langSwitch);
            if (dryRun)
            {
                TextBlock dry = Caption(() => L.T("nasucho", "dry run"), Ms.Amber);
                dry.Margin = new Thickness(0, 0, 10, 0);
                DockPanel.SetDock(dry, Dock.Right);
                bar.Children.Add(dry);
            }
            Border border = new Border
            {
                Height = 44, Background = Brushes.Transparent, Child = bar,
                BorderBrush = Ms.Line, BorderThickness = new Thickness(0, 0, 0, 1)
            };
            border.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) DragMove();
            };
            return border;
        }

        void BuildTray()
        {
            using (Stream s = Application.GetResourceStream(
                new Uri("pack://application:,,,/zhasni;component/assets/icon.ico")).Stream)
                tray.Icon = new System.Drawing.Icon(s, Forms.SystemInformation.SmallIconSize);

            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
            AddMenu(menu, () => L.T("Otvoriť", "Open"), delegate { Reveal(); });
            AddMenu(menu, () => "+10 min", delegate { AddTime(); });
            AddMenu(menu, () => L.T("Zrušiť odpočet", "Cancel countdown"), delegate { CancelCountdown(); Reveal(); });
            menu.Items.Add(new Forms.ToolStripSeparator());
            AddMenu(menu, () => L.T("Ukončiť", "Quit"), delegate { AllowExit(); Close(); });
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object s, Forms.MouseEventArgs e)
            {
                if (e.Button == Forms.MouseButtons.Left) Reveal();
            };
        }

        void AddMenu(Forms.ContextMenuStrip menu, Func<string> text, EventHandler click)
        {
            Forms.ToolStripItem item = menu.Items.Add(text(), null, click);
            Say(text, delegate(string s) { item.Text = s; });
        }

        void WireEvents()
        {
            langSwitch.Click += delegate
            {
                L.English = !L.English;
                ApplyLanguage();
                SaveSettings();
            };
            inTab.Checked += delegate { Changed(); };
            atTab.Checked += delegate
            {
                if (field.Box.Text == "") field.Box.Text = DateTime.Now.AddMinutes(arc.Value).ToString("HH:mm", CultureInfo.InvariantCulture);
                Changed();
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate
                {
                    field.Box.Focus();
                    field.Box.SelectAll();
                }));
            };
            arc.ValueChanged += delegate { Changed(); };
            field.Box.TextChanged += delegate { Changed(); };
            startKey.Click += delegate { Start(); };
            addKey.Click += delegate { AddTime(); };
            cancelKey.Click += delegate { CancelCountdown(); };

            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                // Dvojitý Enter nesmie odpočet spustiť a hneď zrušiť.
                if (countdown.Armed && e.Key == System.Windows.Input.Key.Enter) e.Handled = true;
            };
        }

        // ---------- odpočet ----------

        PowerAction Selected
        {
            get { return actions.First(delegate(KeyValuePair<PowerAction, Tag> a) { return a.Value.IsChecked == true; }).Key; }
        }

        bool TryGetTarget(out DateTime local)
        {
            local = DateTime.Now;
            if (inTab.IsChecked == true) { local = local.AddMinutes(arc.Value); return true; }
            TimeSpan t;
            if (!Clock.TryParse(field.Box.Text, out t)) return false;
            local = Clock.Next(local, t);
            return true;
        }

        void Start()
        {
            DateTime target;
            if (countdown.Armed || !TryGetTarget(out target)) return;
            armedAction = Selected;
            armedForce = armedAction == PowerAction.Shutdown && force.IsChecked == true;
            countdown.Arm(DateTime.UtcNow, Power.AwakeTime(), target.ToUniversalTime());
            Power.KeepAwake(true);
            message = null;
            SaveSettings();
            UpdateUi();
            cancelKey.Focus();
        }

        void AddTime()
        {
            if (!countdown.Armed) return;
            countdown.Add(DateTime.UtcNow, TimeSpan.FromMinutes(10));
            Topmost = false;
            UpdateUi();
        }

        void CancelCountdown()
        {
            if (!countdown.Armed) return;
            countdown.Cancel();
            Finish(() => L.T("Zrušené. Nič sa nedeje.", "Cancelled. Nothing will happen."), false);
        }

        void Finish(Func<string> text, bool error)
        {
            Power.KeepAwake(false);
            Topmost = false;
            message = text;
            messageIsError = error;
            UpdateUi();
            if (IsActive) startKey.Focus();
        }

        void OnTick()
        {
            switch (countdown.Tick(DateTime.UtcNow, Power.AwakeTime()))
            {
                case TickResult.Warn: Warn(); break;
                case TickResult.Missed:
                    Finish(() => L.T("Čas ubehol, kým počítač spal. Nechávam ho bežať.",
                        "Time ran out while the PC slept. Leaving it on."), false);
                    Surface(false);
                    break;
                case TickResult.Fire: Fire(); return;
            }
            UpdateUi();
        }

        void Warn()
        {
            Topmost = true;
            Surface(false); // bez kradnutia fokusu, aby rozpísaný text nič nezrušil
            SystemSounds.Exclamation.Play();
        }

        void Fire()
        {
            PowerAction action = armedAction;
            bool withForce = armedForce;
            if (dryRun)
            {
                Finish(() => L.T(
                    "Nasucho: teraz by sa počítač " + Past(action) + (withForce ? " nasilu." : "."),
                    "Dry run: the PC would " + Future(action) + " now" + (withForce ? ", by force." : ".")), false);
                return;
            }

            Finish(() => (action == PowerAction.Shutdown ? L.T("Vypínam. ", "Shutting down. ") : "")
                + L.T("Dobrú noc.", "Good night."), false);
            // Najprv nech sa okno prekreslí: spánok vráti riadenie až po zobudení.
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate
            {
                try
                {
                    Power.Execute(action, withForce);
                    if (action != PowerAction.Shutdown) Finish(() => L.T("Vitaj späť.", "Welcome back."), false);
                }
                catch (Win32Exception ex)
                {
                    string reason = ex.Message;
                    Finish(() => L.T("Nepodarilo sa. Windows hovorí: ", "That didn't work. Windows says: ") + reason, true);
                    Surface(false);
                }
            }));
        }

        // ---------- okno ----------

        void Surface(bool activate)
        {
            ShowActivated = activate;
            if (!IsVisible) Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            if (activate) Activate();
        }

        public void Reveal() { Surface(true); }

        public void AllowExit() { exiting = true; }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            if (!countdown.Armed || exiting) return;
            e.Cancel = true;
            Hide();
            if (trayHintShown) return;
            trayHintShown = true;
            tray.ShowBalloonTip(4000, L.T("Odpočet beží ďalej.", "Still counting down."),
                L.T("Nájdeš ma dole pri hodinách.", "Find me down by the clock."), Forms.ToolTipIcon.None);
        }

        protected override void OnClosed(EventArgs e)
        {
            timer.Stop();
            Power.KeepAwake(false);
            tray.Visible = false;
            tray.Dispose();
            base.OnClosed(e);
        }

        // ---------- stav na obrazovke ----------

        void Changed()
        {
            message = null;
            UpdateUi();
        }

        static string Future(PowerAction a)
        {
            return a == PowerAction.Sleep ? L.T("zaspí", "sleep")
                : a == PowerAction.Hibernate ? L.T("sa hibernuje", "hibernate")
                : L.T("sa vypne", "shut down");
        }

        static string Past(PowerAction a)
        {
            return a == PowerAction.Sleep ? "uspal" : a == PowerAction.Hibernate ? "hibernoval" : "vypol";
        }

        static string When(DateTime local)
        {
            string day = local.Date == DateTime.Today ? "" : L.T("zajtra ", "tomorrow ");
            return day + L.T("o ", "at ") + local.ToString("HH:mm", CultureInfo.InvariantCulture);
        }

        static Visibility Vis(bool on) { return on ? Visibility.Visible : Visibility.Hidden; }

        void UpdateUi()
        {
            if (!actions.Values.Any(delegate(Tag t) { return t.IsChecked == true; })) return; // ešte sa skladá

            bool armed = countdown.Armed, byClock = atTab.IsChecked == true;
            PowerAction action = armed ? armedAction : Selected;

            foreach (KeyValuePair<PowerAction, Tag> a in actions)
                a.Value.IsEnabled = !armed && Power.IsAvailable(a.Key);
            foreach (Tag t in presets)
            {
                t.IsEnabled = !armed;
                t.IsChecked = !byClock && t.Content.Equals(((int)arc.Value).ToString("000"));
            }
            inTab.IsEnabled = atTab.IsEnabled = force.IsEnabled = !armed;
            arc.Visibility = Vis(armed || !byClock);
            field.Visibility = Vis(!armed && byClock);
            startKey.Visibility = Vis(!armed);
            armedKeys.Visibility = Vis(armed);

            DateTime target = DateTime.Now;
            bool valid = true;
            if (armed)
            {
                DateTime now = DateTime.UtcNow;
                TimeSpan left = countdown.Remaining(now);
                // Zaokrúhlené nahor, aby nula znamenala naozaj nulu.
                TimeSpan shown = TimeSpan.FromSeconds(Math.Ceiling(left.TotalSeconds));
                string clock = string.Format("{0:00}:{1:00}:{2:00}", (int)shown.TotalHours, shown.Minutes, shown.Seconds);
                arc.Show(clock, Math.Min(1, left.TotalSeconds / countdown.Total.TotalSeconds));
                target = countdown.DeadlineUtc.ToLocalTime();
                tray.Text = "zhasni: " + Future(action) + L.T(" o ", " in ") + clock;
            }
            else
            {
                int m = (int)arc.Value;
                arc.Show(string.Format("{0:00}:{1:00}", m / 60, m % 60), null);
                valid = TryGetTarget(out target);
            }
            if (tray.Visible != armed) tray.Visible = armed;

            startKey.IsEnabled = valid;
            bool error = message != null ? messageIsError : !valid;
            status.Foreground = error ? Ms.SignalHot : Ms.Text;
            string line = message != null ? message() : valid
                ? L.T("Počítač ", "The PC will ") + Future(action) + " " + When(target) + "."
                : L.T("Taký čas nepoznám. Skús napríklad 23:30.", "That's not a time I know. Try 23:30.");
            if (status.Text != line) status.Text = line;

            bool askForce = !armed && action == PowerAction.Shutdown;
            force.Visibility = Vis(askForce);
            note.Visibility = Vis(!askForce);
            note.Text = !armed ? L.T("Všetko ostane otvorené tak, ako je.", "Everything stays open, just as it is.")
                : armedForce ? L.T("Zavrie aj neuložené. Dovtedy ho držím hore.", "Closes unsaved work too. Awake until then.")
                : action == PowerAction.Shutdown ? L.T("Neuložená práca ho môže zastaviť.", "Unsaved work can stop it.")
                : L.T("Dovtedy ho držím hore.", "I'll keep it awake until then.");
        }

        // ---------- pamäť ----------

        void LoadSettings()
        {
            PowerAction action = PowerAction.Sleep;
            double minutes = 60;
            try
            {
                string[] lines = File.ReadAllLines(SettingsPath);
                PowerAction a;
                int m;
                if (lines.Length > 0 && Enum.TryParse(lines[0], out a) && actions.ContainsKey(a)) action = a;
                if (lines.Length > 1 && int.TryParse(lines[1], out m)) minutes = m;
                if (lines.Length > 2) L.Set(lines[2]);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            if (!Power.IsAvailable(action)) action = PowerAction.Shutdown;
            arc.Value = minutes; // Slider si rozsah postráži sám
            inTab.IsChecked = true;
            actions[action].IsChecked = true;
        }

        void SaveSettings()
        {
            // „Zavrieť aj neuložené“ sa schválne nepamätá.
            if (dryRun) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                File.WriteAllLines(SettingsPath, new[] { Selected.ToString(), ((int)arc.Value).ToString(), L.Code });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
