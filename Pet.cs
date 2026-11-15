using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace XiaoJiMaoDesktopPet
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool firstInstance;
            using (System.Threading.Mutex mutex = new System.Threading.Mutex(true, @"Local\XiaoJiMaoDesktopPet", out firstInstance))
            {
                if (!firstInstance) return;
            try
            {
                System.Windows.Application app = new System.Windows.Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                PetWindow window = new PetWindow();
                app.Run(window);
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log"), ex.ToString()); } catch { }
                System.Windows.MessageBox.Show(ex.ToString(), "小鸡毛启动失败");
            }
            }
        }
    }

    internal sealed class PetState
    {
        public double Hunger = 76;
        public double Affection = 28;
        public DateTime LastUpdated = DateTime.Now;
        public DateTime LastFed = DateTime.MinValue;
        public double Left = double.NaN;
        public double Top = double.NaN;

        public void ApplyElapsed()
        {
            DateTime now = DateTime.Now;
            double hours = Math.Max(0, Math.Min(24 * 30, (now - LastUpdated).TotalHours));
            Hunger = Math.Max(0, Hunger - hours * 2.3);
            if (Hunger < 20) Affection = Math.Max(0, Affection - hours * 0.32);
            LastUpdated = now;
        }

        public static PetState Load(string file)
        {
            PetState value = new PetState();
            if (!File.Exists(file)) return value;
            try
            {
                foreach (string line in File.ReadAllLines(file, Encoding.UTF8))
                {
                    string[] pair = line.Split(new char[] { '=' }, 2);
                    if (pair.Length != 2) continue;
                    double number;
                    DateTime date;
                    if (pair[0] == "Hunger" && double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out number)) value.Hunger = Clamp(number);
                    if (pair[0] == "Affection" && double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out number)) value.Affection = Clamp(number);
                    if (pair[0] == "Left" && double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out number)) value.Left = number;
                    if (pair[0] == "Top" && double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out number)) value.Top = number;
                    if (pair[0] == "LastUpdated" && DateTime.TryParse(pair[1], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out date)) value.LastUpdated = date;
                    if (pair[0] == "LastFed" && DateTime.TryParse(pair[1], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out date)) value.LastFed = date;
                }
            }
            catch { }
            value.ApplyElapsed();
            return value;
        }

        public void Save(string file)
        {
            LastUpdated = DateTime.Now;
            string[] lines = new string[] {
                "Hunger=" + Clamp(Hunger).ToString("F2", CultureInfo.InvariantCulture),
                "Affection=" + Clamp(Affection).ToString("F2", CultureInfo.InvariantCulture),
                "LastUpdated=" + LastUpdated.ToString("o", CultureInfo.InvariantCulture),
                "LastFed=" + LastFed.ToString("o", CultureInfo.InvariantCulture),
                "Left=" + Left.ToString("F1", CultureInfo.InvariantCulture),
                "Top=" + Top.ToString("F1", CultureInfo.InvariantCulture)
            };
            try { File.WriteAllLines(file, lines, Encoding.UTF8); } catch { }
        }

        private static double Clamp(double n) { return Math.Max(0, Math.Min(100, n)); }
    }

    internal sealed class PetWindow : Window
    {
        private readonly PetState state;
        private readonly string stateFile;
        private readonly Random random = new Random();
        private readonly Canvas root = new Canvas();
        private readonly Canvas dog = new Canvas();
        private readonly Border actionBar = new Border();
        private readonly Border statusCard = new Border();
        private readonly Border speechBubble = new Border();
        private readonly TextBlock speech = new TextBlock();
        private readonly TextBlock modeText = new TextBlock();
        private readonly TextBlock statusText = new TextBlock();
        private readonly TextBlock hintText = new TextBlock();
        private readonly TextBlock effectText = new TextBlock();
        private Image spriteView;
        private Image previousSpriteView;
        private SpriteLibrary sprites;
        private readonly TranslateTransform dogMove = new TranslateTransform();
        private readonly RotateTransform dogRotate = new RotateTransform();
        private readonly ScaleTransform dogScale = new ScaleTransform();
        private readonly DispatcherTimer frameTimer = new DispatcherTimer();
        private readonly DispatcherTimer stateTimer = new DispatcherTimer();
        private readonly DispatcherTimer messageTimer = new DispatcherTimer();
        private readonly DispatcherTimer hoverHideTimer = new DispatcherTimer();
        private Forms.NotifyIcon tray;
        private bool statusOpen;
        private bool dragging;
        private Point downPoint;
        private DateTime lastPet = DateTime.MinValue;
        private DateTime lastPlay = DateTime.MinValue;
        private DateTime lastHover = DateTime.MinValue;
        private DateTime nextIdle = DateTime.Now.AddSeconds(5);
        private DateTime actionUntil = DateTime.MinValue;
        private DateTime actionStarted = DateTime.Now;
        private DateTime transitionStarted = DateTime.MinValue;
        private double transitionFromX;
        private double transitionFromY;
        private DateTime effectUntil = DateTime.MinValue;
        private string action = "idle";

        public PetWindow()
        {
            stateFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pet-state.txt");
            state = PetState.Load(stateFile);
            Title = "小鸡毛桌面宠物";
            Width = 250;
            Height = 273;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Focusable = false;
            if (!double.IsNaN(state.Left) && !double.IsNaN(state.Top))
            {
                Left = state.Left; Top = state.Top;
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = SystemParameters.WorkArea.Right - Width - 48;
                Top = SystemParameters.WorkArea.Bottom - Height - 30;
            }

            root.Width = 250;
            root.Height = 365;
            root.Background = Brushes.Transparent;
            Content = root;
            BuildPixelDog();
            BuildChrome();
            BuildTray();
            ContextMenu = MakeMenu();
            dog.ContextMenu = ContextMenu;
            dog.MouseLeftButtonDown += DogDown;
            dog.MouseMove += DogMove;
            dog.MouseLeftButtonUp += DogUp;
            dog.MouseEnter += delegate {
                if (action == "idle" && (DateTime.Now - lastHover).TotalSeconds > 18)
                {
                    lastHover = DateTime.Now;
                    Trigger("greet", 1.8, "♡");
                }
            };
            root.MouseEnter += delegate { hoverHideTimer.Stop(); actionBar.Opacity = 1; };
            root.MouseLeave += delegate { if (!statusOpen) hoverHideTimer.Start(); };
            actionBar.MouseEnter += delegate { hoverHideTimer.Stop(); actionBar.Opacity = 1; };
            hoverHideTimer.Interval = TimeSpan.FromMilliseconds(1200);
            hoverHideTimer.Tick += delegate {
                hoverHideTimer.Stop();
                if (!statusOpen && !root.IsMouseOver && !actionBar.IsMouseOver) actionBar.Opacity = 0;
            };
            LocationChanged += delegate { state.Left = Left; state.Top = Top; };
            Closing += delegate { state.Save(stateFile); if (tray != null) { tray.Visible = false; tray.Dispose(); } };

            frameTimer.Interval = TimeSpan.FromMilliseconds(40);
            frameTimer.Tick += Animate;
            frameTimer.Start();
            stateTimer.Interval = TimeSpan.FromMinutes(1);
            stateTimer.Tick += delegate { state.ApplyElapsed(); RefreshStatus(); state.Save(stateFile); };
            stateTimer.Start();
            messageTimer.Interval = TimeSpan.FromSeconds(3);
            messageTimer.Tick += delegate { speech.Text = ""; speechBubble.Visibility = Visibility.Collapsed; messageTimer.Stop(); };
            RefreshStatus();
            Say(IsNight() ? "晚安，陪你一会儿 ♡" : "今天也一起玩吧 ♡");
        }

        private static Brush Color(string hex) { return (Brush)new BrushConverter().ConvertFromString(hex); }

        private void BuildPixelDog()
        {
            sprites = new SpriteLibrary(AppDomain.CurrentDomain.BaseDirectory);
            Border hoverBridge = new Border();
            hoverBridge.Width = 230; hoverBridge.Height = 90;
            // A nearly invisible hit-test surface connects the paws to the buttons.
            // A fully transparent gap in a layered window lets mouse hover escape.
            hoverBridge.Background = Color("#04FFFFFF");
            Canvas.SetLeft(hoverBridge, 10); Canvas.SetTop(hoverBridge, 168);
            root.Children.Add(hoverBridge);
            dog.Width = 215; dog.Height = 202;
            dog.Cursor = Cursors.Hand;
            Canvas.SetLeft(dog, 15); Canvas.SetTop(dog, 20);
            root.Children.Add(dog);
            TransformGroup group = new TransformGroup();
            group.Children.Add(dogScale);
            group.Children.Add(dogRotate);
            group.Children.Add(dogMove);
            dog.RenderTransform = group;
            dog.RenderTransformOrigin = new Point(0.5, 0.85);

            previousSpriteView = new Image();
            previousSpriteView.Width = 192; previousSpriteView.Height = 192;
            previousSpriteView.Stretch = Stretch.Fill;
            previousSpriteView.Opacity = 0;
            Canvas.SetLeft(previousSpriteView, 11.5);
            dog.Children.Add(previousSpriteView);

            spriteView = new Image();
            spriteView.Width = 192; spriteView.Height = 192;
            spriteView.Stretch = Stretch.Fill;
            spriteView.Source = sprites.Frame("idle", 0, 0);
            RenderOptions.SetBitmapScalingMode(spriteView, BitmapScalingMode.NearestNeighbor);
            RenderOptions.SetBitmapScalingMode(previousSpriteView, BitmapScalingMode.NearestNeighbor);
            Canvas.SetLeft(spriteView, 11.5);
            dog.Children.Add(spriteView);
        }

        private Border Pill(string caption, RoutedEventHandler click, string background)
        {
            Border border = new Border();
            border.Background = Color(background);
            border.CornerRadius = new CornerRadius(17);
            border.BorderBrush = Color("#C9A777");
            border.BorderThickness = new Thickness(1.2);
            border.Padding = new Thickness(10, 4, 10, 4);
            border.Cursor = Cursors.Hand;
            TextBlock label = new TextBlock();
            label.Text = caption; label.Foreground = Color("#4C382C");
            label.FontSize = 12; label.FontWeight = FontWeights.SemiBold;
            border.Child = label;
            border.MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e) { click(sender, e); e.Handled = true; };
            border.MouseEnter += delegate { border.Background = Color("#FFF3D8"); };
            border.MouseLeave += delegate { border.Background = Color(background); };
            return border;
        }

        private void BuildChrome()
        {
            speechBubble.Background = Color("#FFF9ED"); speechBubble.BorderBrush = Color("#D4AE77");
            speechBubble.BorderThickness = new Thickness(1); speechBubble.CornerRadius = new CornerRadius(12);
            speechBubble.Padding = new Thickness(8, 4, 8, 4);
            speechBubble.Child = speech;
            speech.Foreground = Color("#5B402F"); speech.FontSize = 12;
            Canvas.SetLeft(speechBubble, 14); Canvas.SetTop(speechBubble, 2); root.Children.Add(speechBubble);
            modeText.Foreground = Color("#9A7658"); modeText.FontSize = 11;
            Canvas.SetLeft(modeText, 167); Canvas.SetTop(modeText, 26); root.Children.Add(modeText);
            effectText.FontSize = 20; effectText.Foreground = Color("#EA8D8E");
            effectText.FontWeight = FontWeights.Bold;
            Canvas.SetLeft(effectText, 105); Canvas.SetTop(effectText, 32); root.Children.Add(effectText);

            actionBar.Background = Color("#FCF6E9");
            actionBar.BorderBrush = Color("#DDC9A6");
            actionBar.BorderThickness = new Thickness(1);
            actionBar.CornerRadius = new CornerRadius(21);
            actionBar.Padding = new Thickness(5);
            actionBar.Opacity = 0;
            StackPanel buttons = new StackPanel(); buttons.Orientation = Orientation.Horizontal;
            buttons.Children.Add(Pill("🍖 喂食", delegate { Feed(); }, "#FFE9BC"));
            buttons.Children.Add(Pill("♥ 玩耍", delegate { Play(); }, "#FCE5DC"));
            buttons.Children.Add(Pill("☰ 状态", delegate { ToggleStatus(); }, "#F5EAD3"));
            actionBar.Child = buttons;
            Canvas.SetLeft(actionBar, 4); Canvas.SetTop(actionBar, 218); root.Children.Add(actionBar);

            statusCard.Background = Color("#FFF9EC");
            statusCard.BorderBrush = Color("#D7BA8C");
            statusCard.BorderThickness = new Thickness(1.3);
            statusCard.CornerRadius = new CornerRadius(14);
            statusCard.Padding = new Thickness(12, 9, 12, 9);
            statusCard.Width = 222;
            StackPanel stack = new StackPanel();
            TextBlock title = new TextBlock(); title.Text = "小鸡毛的今天"; title.FontSize = 14;
            title.FontWeight = FontWeights.Bold; title.Foreground = Color("#614832");
            stack.Children.Add(title);
            statusText.Margin = new Thickness(0, 6, 0, 0);
            statusText.FontSize = 12; statusText.Foreground = Color("#604932");
            stack.Children.Add(statusText);
            hintText.Margin = new Thickness(0, 5, 0, 0);
            hintText.FontSize = 11; hintText.Foreground = Color("#90745A");
            hintText.TextWrapping = TextWrapping.Wrap;
            stack.Children.Add(hintText);
            statusCard.Child = stack;
            statusCard.Visibility = Visibility.Collapsed;
            Canvas.SetLeft(statusCard, 12); Canvas.SetTop(statusCard, 264); root.Children.Add(statusCard);
        }

        private ContextMenu MakeMenu()
        {
            ContextMenu menu = new ContextMenu();
            AddMenu(menu, "🍖 喂食", delegate { Feed(); });
            AddMenu(menu, "♥ 玩耍", delegate { Play(); });
            menu.Items.Add(new Separator());
            AddMenu(menu, "↺ 打滚", delegate { ShowAction("roll", 2.3, "看我打滚！"); });
            AddMenu(menu, "♫ 跳舞", delegate { ShowAction("dance", 2.8, "一起跳舞吧！"); });
            AddMenu(menu, "☁ 小情绪", delegate { ShowAction("cry", 2.2, "抱抱我嘛～"); });
            AddMenu(menu, "☰ 查看状态", delegate { ToggleStatus(); });
            menu.Items.Add(new Separator());
            AddMenu(menu, "退出小鸡毛", delegate { Close(); });
            return menu;
        }

        private static void AddMenu(ContextMenu menu, string name, Action action)
        {
            MenuItem item = new MenuItem(); item.Header = name;
            item.Click += delegate { action(); };
            menu.Items.Add(item);
        }

        private void BuildTray()
        {
            tray = new Forms.NotifyIcon();
            tray.Text = "小鸡毛桌面宠物";
            Drawing.Bitmap bitmap = new Drawing.Bitmap(32, 32);
            using (Drawing.Graphics g = Drawing.Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Drawing.Color.Transparent);
                using (Drawing.Brush fur = new Drawing.SolidBrush(Drawing.Color.FromArgb(232, 182, 113)))
                using (Drawing.Pen line = new Drawing.Pen(Drawing.Color.FromArgb(76, 56, 44), 2.2f))
                {
                    g.FillEllipse(fur, 2, 2, 28, 27); g.DrawEllipse(line, 2, 2, 28, 27);
                    g.FillEllipse(Drawing.Brushes.Black, 10, 14, 2, 2); g.FillEllipse(Drawing.Brushes.Black, 20, 14, 2, 2);
                    g.FillEllipse(Drawing.Brushes.Black, 15, 19, 3, 2);
                }
            }
            tray.Icon = Drawing.Icon.FromHandle(bitmap.GetHicon());
            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
            menu.Items.Add("显示小鸡毛", null, delegate { Dispatcher.BeginInvoke(new Action(delegate { Show(); Activate(); })); });
            menu.Items.Add("喂食", null, delegate { Dispatcher.BeginInvoke(new Action(Feed)); });
            menu.Items.Add("查看状态", null, delegate { Dispatcher.BeginInvoke(new Action(ToggleStatus)); });
            menu.Items.Add("退出", null, delegate { Dispatcher.BeginInvoke(new Action(Close)); });
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { Dispatcher.BeginInvoke(new Action(delegate { Show(); Activate(); })); };
            tray.Visible = true;
        }

        private void DogDown(object sender, MouseButtonEventArgs e)
        {
            downPoint = e.GetPosition(this); dragging = false;
            dog.CaptureMouse();
        }

        private void DogMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed || !dog.IsMouseCaptured) return;
            Point p = e.GetPosition(this);
            if (!dragging && (Math.Abs(p.X - downPoint.X) > 6 || Math.Abs(p.Y - downPoint.Y) > 6))
            {
                dragging = true;
                dog.ReleaseMouseCapture();
                try { DragMove(); } catch { }
                state.Left = Left; state.Top = Top; state.Save(stateFile);
            }
        }

        private void DogUp(object sender, MouseButtonEventArgs e)
        {
            if (dog.IsMouseCaptured) dog.ReleaseMouseCapture();
            if (!dragging)
            {
                if (e.ClickCount >= 2) Play();
                else Pet();
            }
            dragging = false;
        }

        private void Feed()
        {
            state.ApplyElapsed();
            if ((DateTime.Now - state.LastFed).TotalSeconds < 20)
            {
                Say("先让我慢慢吃完呀～"); return;
            }
            state.Hunger = Math.Min(100, state.Hunger + 22);
            state.Affection = Math.Min(100, state.Affection + 3);
            state.LastFed = DateTime.Now;
            Trigger("feed", 2.3, "+22 🍖");
            Say("好吃！谢谢你 ♡");
            RefreshStatus(); state.Save(stateFile);
        }

        private void Pet()
        {
            if ((DateTime.Now - lastPet).TotalSeconds < 2) return;
            lastPet = DateTime.Now;
            state.ApplyElapsed();
            state.Affection = Math.Min(100, state.Affection + (state.Hunger < 20 ? 1 : 2));
            Trigger("happy", 1.7, state.Hunger < 20 ? "♥ +1" : "♥ +2");
            Say(state.Hunger < 20 ? "摸摸我，也给我点吃的吧～" : "喜欢你摸摸我 ♡");
            RefreshStatus(); state.Save(stateFile);
        }

        private void Play()
        {
            state.ApplyElapsed();
            if ((DateTime.Now - lastPlay).TotalSeconds < 15) { Say("歇一小会儿，再一起玩～"); return; }
            if (state.Hunger < 12) { Say("有点饿了，先吃点东西吧～"); return; }
            lastPlay = DateTime.Now;
            state.Hunger = Math.Max(0, state.Hunger - 4);
            state.Affection = Math.Min(100, state.Affection + 4);
            string[] choices = new string[] { "roll", "dance", "run" };
            string choice = choices[random.Next(choices.Length)];
            Trigger(choice, choice == "roll" ? 2.3 : choice == "dance" ? 2.8 : 2.4, "♥ +4");
            Say("再玩一次！");
            RefreshStatus(); state.Save(stateFile);
        }

        private void ShowAction(string name, double seconds, string message)
        {
            Trigger(name, seconds, "♪");
            Say(message);
        }

        private void ToggleStatus()
        {
            statusOpen = !statusOpen;
            statusCard.Visibility = statusOpen ? Visibility.Visible : Visibility.Collapsed;
            Height = statusOpen ? 365 : 273;
            actionBar.Opacity = statusOpen ? 1 : (IsMouseOver ? 1 : 0);
            RefreshStatus();
        }

        private void Say(string message)
        {
            speech.Text = message;
            speechBubble.Visibility = Visibility.Visible;
            messageTimer.Stop(); messageTimer.Start();
        }

        private void Trigger(string name, double seconds, string effect)
        {
            BeginTransition();
            action = name; actionStarted = DateTime.Now; actionUntil = actionStarted.AddSeconds(seconds);
            effectText.Text = effect; effectUntil = DateTime.Now.AddSeconds(1.2);
        }

        private void BeginTransition()
        {
            if (spriteView == null || previousSpriteView == null) return;
            transitionFromX = dogMove.X;
            transitionFromY = dogMove.Y;
            previousSpriteView.Source = spriteView.Source;
            previousSpriteView.Opacity = 1;
            spriteView.Opacity = 0;
            transitionStarted = DateTime.Now;
        }

        private static double Ease(double value)
        {
            double t = Math.Max(0, Math.Min(1, value));
            return t * t * (3 - 2 * t);
        }

        private bool IsNight() { int hour = DateTime.Now.Hour; return hour >= 22 || hour < 7; }

        private void RefreshStatus()
        {
            modeText.Text = IsNight() ? "☾ 夜晚" : "☀ 白天";
            statusText.Text = "饱腹  " + Bar(state.Hunger) + "  " + (int)state.Hunger + "%\n" +
                              "亲密  " + Bar(state.Affection) + "  " + (int)state.Affection + "%";
            hintText.Text = state.Hunger < 20 ? "饿了会少一点活力，喂食后就能恢复。" :
                            state.Affection >= 80 ? "已经非常亲近啦！它会更愿意陪你玩。" :
                            IsNight() ? "夜里更容易打盹，明早会精神起来。" : "喂食、抚摸和玩耍都能增进感情。";
        }

        private string Bar(double value)
        {
            int filled = Math.Max(0, Math.Min(8, (int)Math.Round(value / 12.5)));
            return new string('●', filled) + new string('○', 8 - filled);
        }

        private void Animate(object sender, EventArgs args)
        {
            DateTime now = DateTime.Now;
            if (action != "idle" && now >= actionUntil)
            {
                BeginTransition();
                action = "idle";
                actionStarted = now;
                nextIdle = now.AddSeconds(IsNight() ? 15 + random.Next(12) : 9 + random.Next(12));
            }
            if (action == "idle" && now >= nextIdle)
            {
                int choice = random.Next(100);
                if (state.Hunger < 20 && choice < 42) Trigger("cry", 2.5, "呜…");
                else if (state.Affection < 12 && choice < 20) Trigger("angry", 2.1, "哼");
                else if (IsNight())
                {
                    if (choice < 75) Trigger("sleep", 5.2, "Zzz");
                    else Trigger("greet", 1.8, "");
                }
                else if (choice < 45) Trigger("greet", 1.8, "");
                else if (choice < 75) Trigger("happy", 1.8, "♡");
                else if (choice < 89) Trigger("roll", 2.3, "");
                else Trigger("run", 2.4, "");
            }
            if (now >= effectUntil) effectText.Text = "";

            double seconds = Math.Max(0, (now - actionStarted).TotalSeconds);
            double duration = action == "idle" ? 0 : Math.Max(0.1, (actionUntil - actionStarted).TotalSeconds);
            spriteView.Source = sprites.Frame(action, seconds, duration);
            double fade = Ease((now - transitionStarted).TotalSeconds / 0.32);
            spriteView.Opacity = fade;
            previousSpriteView.Opacity = 1 - fade;
            if (fade >= 1) previousSpriteView.Source = null;

            double envelope = action == "idle" ? 0 : Ease(seconds / 0.35) * Ease((duration - seconds) / 0.5);
            double x = 0, y = 0;
            if (action == "run")
            {
                x = -10 * Math.Sin(Math.PI * seconds / duration) * envelope;
                y = -Math.Abs(Math.Sin(seconds * 10)) * 3 * envelope;
            }
            else if (action == "dance")
            {
                x = Math.Sin(seconds * 6.2) * 5 * envelope;
                y = -Math.Abs(Math.Sin(seconds * 7.5)) * 3 * envelope;
            }
            else if (action == "happy" || action == "greet") y = -Math.Abs(Math.Sin(seconds * 5)) * 2 * envelope;
            else if (action == "sleep") y = Math.Sin(seconds * 1.3) * 0.8 * envelope;
            else if (action == "idle") y = Math.Sin(seconds * 1.5) * 0.5;
            dogMove.X = x + transitionFromX * (1 - fade);
            dogMove.Y = y + transitionFromY * (1 - fade);
            dogRotate.Angle = 0;
            dogScale.ScaleX = 1;
            dogScale.ScaleY = 1;
        }


    }
}

