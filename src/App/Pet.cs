using System;
using XiaoJiMaoDesktopPet.Combined;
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
            string mutexName=@"Local\XiaoJiMaoDesktopPet";
            using (System.Threading.Mutex mutex = new System.Threading.Mutex(true, mutexName, out firstInstance))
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
                try
                {
                    string logPath = PetStorage.CrashLogPath(PetStorage.ResolveStatePath());
                    string logDir = System.IO.Path.GetDirectoryName(logPath);
                    if (!string.IsNullOrEmpty(logDir)) Directory.CreateDirectory(logDir);
                    File.WriteAllText(logPath, ex.ToString());
                }
                catch { }
                System.Windows.MessageBox.Show(ex.ToString(), Lang.T("小鸡毛启动失败"));
            }
            }
        }
    }

    internal sealed partial class PetWindow : Window
    {
        private static string HungerNotice { get { return Lang.T("太饿了，想吃点东西～"); } }
        private const double TaskbarGap = 6;
        private const double ChromeGap = 6;
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);
        private readonly PetAttributes state;
        private readonly string stateFile;
        private readonly Canvas root = new Canvas();
        private readonly Canvas dog = new Canvas();
        private readonly Border actionBar = new Border();
        private readonly Border statusCard = new Border();
        private readonly Border speechBubble = new Border();
        private readonly TextBlock speech = new TextBlock();
        private readonly TextBlock modeText = new TextBlock();
        private readonly Border effectBubble = new Border();
        private readonly TextBlock effectText = new TextBlock();
        private SpriteRenderer sprite;
        private PetController controller;
        private readonly DispatcherTimer frameTimer = new DispatcherTimer();
        private readonly DispatcherTimer stateTimer = new DispatcherTimer();
        private readonly DispatcherTimer messageTimer = new DispatcherTimer();
        private readonly DispatcherTimer fullscreenTimer = new DispatcherTimer();
        private DesktopCall desktopCall;
        private bool callUnavailable,closing,userHidden,fullscreenHidden,audioReady;
        private bool renderingMotion;
        private TimeSpan lastMotionRender;
        private Forms.NotifyIcon tray;
        private bool statusOpen;
        private Window profileWindow;
        private readonly Random personalityRandom=new Random();
        private DateTime effectUntil = DateTime.MinValue;
        private double hoverUntil;
        public PetWindow() : this(PetStorage.ResolveStatePath())
        {
            audioReady = true;
            SyncAudioEngine();
            BuildTray();
            fullscreenTimer.Interval = TimeSpan.FromMilliseconds(1500);
            fullscreenTimer.Tick += delegate { CheckFullscreen(); };
            fullscreenTimer.Start();
        }

        private PetWindow(string saveFile)
        {
            stateFile = saveFile;
            state = PetAttributes.Load(stateFile);
            Lang.English=state.English;
            bool anniversary=state.Personality.Visit(DateTime.Now);
            if(state.Personality.NextRequestUtc==DateTime.MinValue)
                state.Personality.Schedule(DateTime.UtcNow,personalityRandom);
            Title = Lang.T("小鸡毛桌面宠物");
            Width = 250;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Focusable = false;
            UseLayoutRounding = true;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = double.IsNaN(state.Left) ? SystemParameters.WorkArea.Right - Width - 48 : state.Left;

            root.Width = Width;
            root.Background = null;
            Canvas host=new Canvas();
            var snapFrame = new Border {
                IsHitTestVisible = false,
                SnapsToDevicePixels = true, CornerRadius = new CornerRadius(9),
                BorderBrush = Color("#BE6C4114"),
                BorderThickness = new Thickness(1),
                Child = new Border {
                    CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(3),
                    BorderBrush = Color("#FFC23B")
                }
            };
            host.Children.Add(root);
            Content=host;
            BuildPixelDog();
            BuildChrome();
            ContextMenu = MakeMenu();
            dog.ContextMenu = ContextMenu;
            Vector spriteOffset = new Vector(Canvas.GetLeft(dog) + Canvas.GetLeft(sprite), Canvas.GetTop(dog));
            controller = new PetController(this, root, sprite, spriteOffset, state, TaskbarGap);
            controller.SnapPreviewChanged += delegate(Rect bounds) {
                if (bounds.IsEmpty)
                {
                    host.Children.Remove(snapFrame);
                    return;
                }
                Canvas.SetLeft(snapFrame, bounds.Left);
                Canvas.SetTop(snapFrame, bounds.Top);
                snapFrame.Width = bounds.Width;
                snapFrame.Height = bounds.Height;
                if (snapFrame.Parent == null) host.Children.Insert(0, snapFrame);
            };
            UpdateFestival(DateTime.Today);
            // Restore an existing outfit without replaying the welcome on restart.
            if(!state.Personality.GreetingDue)sprite.Dress(state.Personality.Today);
            Top = double.IsNaN(state.Top) ? SystemParameters.WorkArea.Bottom - Height : state.Top;
            controller.Mouse.DragEnded += SyncFrameSource;
            controller.MotionChanged += SyncFrameSource;
            controller.PlayAccepted+=Play;
            PreviewKeyDown+=PlayKeyDown;
            PreviewKeyUp+=PlayKeyUp;
            Deactivated+=PausePlay;
            ContextMenuOpening+=delegate(object sender,ContextMenuEventArgs e) { if(Playing)e.Handled=true; };
            controller.Reaction += delegate(string message) { Say(message); RefreshStatus(); };
            controller.SoundRequested += PlaySfx;
            sprite.MouseLeftButtonDown += DogDown;
            sprite.MouseMove += DogMove;
            sprite.MouseLeftButtonUp += DogUp;
            sprite.LostMouseCapture += delegate { controller.Mouse.Cancel(); };
            Loaded += delegate {
                controller.ToGround();
                PositionChrome();
                RestoreTrip();
                SyncDesktopCall();
                SyncFrameSource();
            };
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=DisplayChanged;
            SystemParameters.StaticPropertyChanged+=WorkAreaChanged;
            Closing += delegate {
                closing=true;
                EndPlay();
                StopDesktopCall();
                tripTimer.Stop();
                if(book!=null) book.Close();
                if(profileWindow!=null) profileWindow.Close();
                if(kitchenWindow!=null) kitchenWindow.Close();
                StopFrameSource();
                fullscreenTimer.Stop();
                if (audioReady) PetSound.Shutdown();
                stateTimer.Stop(); messageTimer.Stop();
                controller.Mouse.DragEnded -= SyncFrameSource;
                Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=DisplayChanged;
                SystemParameters.StaticPropertyChanged-=WorkAreaChanged;
                controller.Dispose(); state.ApplyElapsed(); state.Save(stateFile);
                if (tray != null) { tray.Visible = false; tray.Dispose(); }
            };
            frameTimer.Tick += delegate { Animate(null); };
            stateTimer.Interval = TimeSpan.FromMinutes(1);
            stateTimer.Tick += delegate {
                UpdateFestival(DateTime.Today);
                if(state.Personality.Visit(DateTime.Now) && IsVisible && !Travelling && !Playing && !state.Trip.HasGift &&
                    !state.Personality.Quiet && !messageTimer.IsEnabled && controller.Behavior.State==PetMode.Idle)
                    Say(Lang.T("我们已经相伴 ")+state.Personality.Days+Lang.T(" 天啦 ♡"));
                state.ApplyElapsed();
                // EndPlay refreshes the hidden toolbar when it becomes visible.
                if(!Playing)RefreshStatus();
                state.Save(stateFile);
            };
            stateTimer.Start();
            messageTimer.Interval = TimeSpan.FromSeconds(3);
            messageTimer.Tick += delegate { speech.Text = ""; speechBubble.Visibility = Visibility.Collapsed; messageTimer.Stop(); PositionChrome(); };
            RefreshStatus();
            if(!state.Trip.Away && !state.Trip.HasGift && !state.Personality.Quiet)
            {
                var p=state.Personality;
                if(controller.Behavior.TryHungerNotice(false)) Say(HungerNotice);
                else if(p.Upset(DateTime.UtcNow)) {controller.Act("Pout",0); Say(Lang.T("还要轻轻摸我一下哦……"));}
                else if(anniversary)
                {
                    controller.Act("Jump",0);
                    Say(Lang.T("我们已经相伴 ")+p.Days+Lang.T(" 天啦 ♡"));
                }
                else if(p.GreetingDue) return; // Wait until the pet is visible and free to greet.
                else if(state.Absence.TotalHours>=24)
                {
                    controller.Act("Jump",0);
                    Say(Lang.T("你终于回来啦！我等你好久了！"));
                }
                else if(state.Absence.TotalHours>=2)
                {
                    controller.Act("Wave",0);
                    Say(Lang.T("你回来啦！我在这儿～"));
                }
                else Say(IsNight()?Lang.T("晚安，陪你一会儿 ♡"):Lang.T("今天也一起玩吧 ♡"));
            }
        }

        private static Brush Color(string hex) { return (Brush)new BrushConverter().ConvertFromString(hex); }
        private void WorkAreaChanged(object sender,System.ComponentModel.PropertyChangedEventArgs args)
        {
            if(args.PropertyName=="WorkArea")DisplayChanged(sender,args);
        }
        private void DisplayChanged(object sender,EventArgs args)
        {
            Dispatcher.BeginInvoke(new Action(delegate {
                if(closing)return;
                EndPlay();
                controller.ToGround();
                PositionChrome();
            }));
        }

        private void BuildPixelDog()
        {
            dog.Width=215; dog.Height=202; dog.Cursor=Cursors.Hand;
            Canvas.SetLeft(dog,15); Canvas.SetTop(dog,164); root.Children.Add(dog);
            sprite = new SpriteRenderer(); Canvas.SetLeft(sprite,12); dog.Children.Add(sprite);
        }
        private ContextMenu MakeMenu()
        {
            ContextMenu menu = new ContextMenu();
            AddMenu(menu, Lang.T("性格档案"), ShowProfile);
            var call=new MenuItem {IsCheckable=true,ToolTip=Lang.T("在桌面空白处右键，点击菜单旁的「呼唤小鸡毛」")};
            menu.Items.Add(call);
            menu.Opened+=delegate {
                call.IsEnabled=state.CanCall;
                call.IsChecked=state.CanCall&&state.DesktopCalls&&!callUnavailable;
                call.Header=!state.CanCall?Lang.T("在桌面菜单旁显示呼唤（亲密 ")+PetAttributes.CallAffection+Lang.T("% 解锁）"):
                    callUnavailable?Lang.T("在桌面菜单旁显示呼唤（点击重试）"):Lang.T("在桌面菜单旁显示呼唤");
            };
            call.Click+=delegate {
                callUnavailable=false;
                state.DesktopCalls=call.IsChecked;
                RefreshStatus();
                if(!callUnavailable)Say(state.DesktopCalls?Lang.T("桌面菜单旁可以选「呼唤小鸡毛」啦！"):Lang.T("已关闭桌面呼唤按钮。"));
                if(!state.Save(stateFile))Say(Lang.T("这次设置未能保存。"));
            };
            menu.Items.Add(new Separator());
            MenuItem roaming = new MenuItem { Header=Lang.T("自主走动"), IsCheckable=true, IsChecked=state.Roaming };
            roaming.Click += delegate {state.Roaming=roaming.IsChecked;state.Save(stateFile);};menu.Items.Add(roaming);
            MenuItem autoLeap = new MenuItem { Header=Lang.T("自动跳窗"), IsCheckable=true, IsChecked=state.WindowPerching };
            autoLeap.Click += delegate {
                state.WindowPerching=autoLeap.IsChecked;
                if(!state.WindowPerching && !controller.ManuallyPerched) controller.DropToTaskbar(true);
                if(!state.Save(stateFile)) Say(Lang.T("这次设置未能保存。"));
                else Say(state.WindowPerching?Lang.T("已开启自动跳窗，空闲时会自己跳上窗口玩～"):Lang.T("已关闭自动跳窗。"));
            };
            menu.Items.Add(autoLeap);
            MenuItem sound = new MenuItem { Header=Lang.T("互动音效"), IsCheckable=true, IsChecked=state.SoundEnabled };
            sound.Click += delegate {
                state.SoundEnabled=sound.IsChecked;
                SyncAudioEngine();
                if(!state.Save(stateFile)) Say(Lang.T("这次设置未能保存。"));
                else
                {
                    if(state.SoundEnabled) PlaySfx(SoundKind.Pat);
                    Say(state.SoundEnabled?Lang.T("开启轻柔互动音效啦～"):Lang.T("已静音，安静陪着你～"));
                }
            };
            menu.Items.Add(sound);
            MenuItem autoHide = new MenuItem { Header=Lang.T("全屏时自动隐藏"), IsCheckable=true, IsChecked=state.AutoHideFullscreen };
            autoHide.Click += delegate {
                state.AutoHideFullscreen=autoHide.IsChecked;
                if(!state.AutoHideFullscreen) ApplyFullscreenState(false);
                if(!state.Save(stateFile)) Say(Lang.T("这次设置未能保存。"));
                else Say(state.AutoHideFullscreen?Lang.T("全屏时会自动躲起来，不打扰你～"):Lang.T("已关闭全屏自动隐藏。"));
            };
            menu.Items.Add(autoHide);
            MenuItem autoStart = new MenuItem { Header=Lang.T("开机自启"), IsCheckable=true };
            menu.Opened += delegate {
                roaming.IsChecked=state.Roaming;
                autoLeap.IsChecked=state.WindowPerching;
                sound.IsChecked=state.SoundEnabled;
                autoHide.IsChecked=state.AutoHideFullscreen;
                autoStart.IsChecked=AutoStart.IsEnabled();
            };
            autoStart.Click += delegate { ToggleAutoStart(autoStart.IsChecked); };
            menu.Items.Add(autoStart);
            menu.Items.Add(new Separator());
            AddMenu(menu,Lang.SwitchLabel,SwitchLanguage);
            AddMenu(menu,Lang.T("暂时隐藏"),delegate { HidePet(); });
            AddMenu(menu, Lang.T("退出小鸡毛"), delegate { Close(); });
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
            tray.Text = Lang.T("小鸡毛桌面宠物");
            string iconPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "XiaoJiMao.ico");
            if (File.Exists(iconPath))
            {
                try { tray.Icon = new Drawing.Icon(iconPath, 32, 32); }
                catch { tray.Icon = null; }
            }
            if (tray.Icon == null)
            {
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
                IntPtr handle=bitmap.GetHicon();
                using(Drawing.Icon borrowed=Drawing.Icon.FromHandle(handle))tray.Icon=(Drawing.Icon)borrowed.Clone();
                DestroyIcon(handle);bitmap.Dispose();
            }
            BuildTrayMenu();
            tray.DoubleClick += delegate { Dispatcher.BeginInvoke(new Action(ShowPet)); };
            tray.Visible = true;
        }

        private void SyncAudioEngine()
        {
            if (audioReady) PetSound.SetActive(state.SoundEnabled && !state.Personality.Quiet);
        }

        private void PlaySfx(SoundKind kind)
        {
            if (audioReady) PetSound.Play(kind, state.SoundEnabled, state.Personality.Quiet);
        }

        private void ToggleAutoStart(bool enable)
        {
            if (AutoStart.SetEnabled(enable))
                Say(enable ? Lang.T("已开启开机自启，下次开机见～") : Lang.T("已关闭开机自启。"));
            else
                Say(Lang.T("开机自启设置失败。"));
        }

        private void OpenSaveFolder()
        {
            if (!PetStorage.OpenFolder(stateFile))
                Say(Lang.T("无法打开存档文件夹。"));
        }

        private void SwitchLanguage()
        {
            Lang.English=state.English=!state.English;
            bool saved=state.Save(stateFile);
            Title=Lang.T("小鸡毛桌面宠物");
            dog.ContextMenu=ContextMenu=MakeMenu();
            StopDesktopCall();
            messageTimer.Stop();
            speech.Text="";
            speechBubble.Visibility=Visibility.Collapsed;
            ClearEffect();
            if(tray!=null){
                BuildTrayMenu();
                RefreshTrayText();
            }
            if(state.Trip.HasGift)reward.ToolTip=Lang.T("点击收下「")+Expedition.Names[state.Trip.Last]+Lang.T("」");
            if(profileWindow!=null)profileWindow.Title=Lang.T("小鸡毛的性格档案");
            if(kitchenWindow!=null){
                kitchenWindow.Title=Lang.T("小鸡毛 · 食物篮与小厨房");
                kitchenPanel.RefreshLanguage();
            }
            if(book!=null){
                book.Title=Lang.T("小鸡毛的旅行手帐");
                book.RefreshBenefit();
            }
            RefreshStatus();
            if(!saved)Say(Lang.T("这次设置未能保存。"));
        }

        private void BuildTrayMenu()
        {
            var previous=tray.ContextMenuStrip;
            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
            var showItem=menu.Items.Add(Lang.T("显示小鸡毛"), null, delegate { Dispatcher.BeginInvoke(new Action(ShowPet)); });
            var hideItem=menu.Items.Add(Lang.T("暂时隐藏"), null, delegate { Dispatcher.BeginInvoke(new Action(HidePet)); });
            var feedItem=menu.Items.Add(Lang.T("喂食"), null, delegate { Dispatcher.BeginInvoke(new Action(delegate { if(!Travelling) ShowPet(); Feed(); })); });
            var cookItem=menu.Items.Add(Lang.T("小厨房"),null,delegate { Dispatcher.BeginInvoke(new Action(delegate { if(!Travelling){ShowPet();OpenKitchen();} })); });
            var statusItem=menu.Items.Add(Lang.T("查看状态"), null, delegate { Dispatcher.BeginInvoke(new Action(ShowStatus)); });
            menu.Items.Add(Lang.T("性格档案"),null,delegate { Dispatcher.BeginInvoke(new Action(ShowProfile)); });
            var tripItem=menu.Items.Add(Lang.T("探险 · 旅行手帐"), null, delegate { Dispatcher.BeginInvoke(new Action(OpenBook)); });
            menu.Items.Add(new Forms.ToolStripSeparator());
            var perchItem=new Forms.ToolStripMenuItem(Lang.T("自动跳窗")) { CheckOnClick=true };
            perchItem.Click+=delegate {
                bool on=perchItem.Checked;
                Dispatcher.BeginInvoke(new Action(delegate {
                    state.WindowPerching=on;
                    if(!on && !controller.ManuallyPerched) controller.DropToTaskbar(true);
                    state.Save(stateFile);
                }));
            };
            menu.Items.Add(perchItem);
            var soundItem=new Forms.ToolStripMenuItem(Lang.T("互动音效")) { CheckOnClick=true };
            soundItem.Click+=delegate {
                bool on=soundItem.Checked;
                Dispatcher.BeginInvoke(new Action(delegate {
                    state.SoundEnabled=on;
                    SyncAudioEngine();
                    if(on) PlaySfx(SoundKind.Pat);
                    state.Save(stateFile);
                }));
            };
            menu.Items.Add(soundItem);
            var fullscreenItem=new Forms.ToolStripMenuItem(Lang.T("全屏时自动隐藏")) { CheckOnClick=true };
            fullscreenItem.Click+=delegate {
                Dispatcher.BeginInvoke(new Action(delegate {
                    state.AutoHideFullscreen=fullscreenItem.Checked;
                    if(!state.AutoHideFullscreen) ApplyFullscreenState(false);
                    state.Save(stateFile);
                }));
            };
            menu.Items.Add(fullscreenItem);
            var startupItem=new Forms.ToolStripMenuItem(Lang.T("开机自启")) { CheckOnClick=true };
            startupItem.Click+=delegate {
                bool enable=startupItem.Checked;
                Dispatcher.BeginInvoke(new Action(delegate { ToggleAutoStart(enable); }));
            };
            menu.Items.Add(startupItem);
            menu.Items.Add(Lang.T("打开存档文件夹"), null, delegate { Dispatcher.BeginInvoke(new Action(OpenSaveFolder)); });
            var language=menu.Items.Add(Lang.SwitchLabel,null,delegate { Dispatcher.BeginInvoke(new Action(SwitchLanguage)); });
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Opening+=delegate {
                language.Enabled=!Playing;
                feedItem.Enabled=!crossing&&!Playing;
                cookItem.Enabled=!Travelling&&!Playing;
                statusItem.Enabled=tripItem.Enabled=!Playing;
                perchItem.Checked=state.WindowPerching;
                soundItem.Checked=state.SoundEnabled;
                fullscreenItem.Checked=state.AutoHideFullscreen;
                startupItem.Checked=AutoStart.IsEnabled();
                feedItem.Text=state.Trip.Away?Lang.T("食物篮 · 每日补给"):Lang.T("喂食");
                tripItem.Text=state.Trip.Away?Lang.T("查看行程 · 旅行手帐"):Lang.T("探险 · 旅行手帐");
                showItem.Text=state.Trip.Away?Lang.T("查看小鸡毛的行程"):Lang.T("显示小鸡毛");
                hideItem.Enabled=!Travelling;
            };
            menu.Items.Add(Lang.T("退出"), null, delegate { Dispatcher.BeginInvoke(new Action(Close)); });
            tray.ContextMenuStrip = menu;
            if(previous!=null)previous.Dispose();
        }

        private void ShowProfile()
        {
            if(profileWindow==null)
            {
                profileWindow=new Window {
                    Title=Lang.T("小鸡毛的性格档案"),SizeToContent=SizeToContent.WidthAndHeight,
                    WindowStartupLocation=WindowStartupLocation.CenterScreen,ResizeMode=ResizeMode.CanMinimize,
                    MaxHeight=Math.Max(300,SystemParameters.WorkArea.Height-40),UseLayoutRounding=true
                };
                profileWindow.Closed+=delegate {profileWindow=null;};
                profileWindow.Content=new ScrollViewer {
                    VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled };
                RefreshProfile();
                profileWindow.Show();
            }
            if(profileWindow.WindowState==WindowState.Minimized) profileWindow.WindowState=WindowState.Normal;
            profileWindow.Activate();
        }

        private void RefreshProfile()
        {
            if(profileWindow!=null)
                ((ScrollViewer)profileWindow.Content).Content=PersonalityCard.Build(state);
        }

        private void HidePet()
        {
            if(Travelling) return;
            userHidden=true;
            fullscreenHidden=false;
            EndPlay();
            StopMeal();ClearEffect();
            if(kitchenWindow!=null) kitchenWindow.Close();
            controller.Behavior.CancelRequest();
            statusOpen=false;statusCard.Visibility=Visibility.Collapsed;
            hoverUntil = 0;
            SetActionBarVisible(false);
            StopDesktopCall();StopFrameSource();Hide();
        }
        private void ShowPet()
        {
            userHidden=false;
            fullscreenHidden=false;
            if(Travelling) {OpenBook();return;}
            if(Playing) {Activate();playSession.Host.Focus();return;}
            Show();
            controller.RestorePosition();
            controller.ResetFrameClock();
            RefreshStatus();
            SyncFrameSource();
            Activate();
        }
        private void CheckFullscreen()
        {
            if(closing || !IsLoaded) return;
            ApplyFullscreenState(state.AutoHideFullscreen && FullscreenMonitor.IsFullscreenOnMonitor(this));
        }
        internal void ApplyFullscreenState(bool fullscreenActive)
        {
            if(fullscreenActive)
            {
                if(fullscreenHidden || userHidden || Travelling || !IsVisible) return;
                EndPlay();
                StopMeal();ClearEffect();
                controller.Behavior.CancelRequest();
                statusOpen=false;statusCard.Visibility=Visibility.Collapsed;
                hoverUntil=0;
                SetActionBarVisible(false);
                StopDesktopCall();StopFrameSource();
                fullscreenHidden=true;
                Hide();
                return;
            }
            if(!fullscreenHidden) return;
            fullscreenHidden=false;
            if(userHidden || Travelling || closing) return;
            Show();
            controller.RestorePosition();
            controller.ResetFrameClock();
            RefreshStatus();
            SyncFrameSource();
        }
        private void ShowStatus()
        {
            if(Travelling) {OpenBook();return;}
            ShowPet();
            if(!statusOpen)ToggleStatus();
            else RefreshStatus();
        }

        private Point CursorPoint(MouseEventArgs e)
        {
            Point screenPoint = PointToScreen(e.GetPosition(this));
            return PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(screenPoint);
        }
        private void DogDown(object sender, MouseButtonEventArgs e)
        {
            StopMeal();
            Point p=e.GetPosition(sprite);
            controller.Mouse.Down(CursorPoint(e),sprite.IsHead(p),controller.Time);
            sprite.CaptureMouse(); e.Handled=true;
        }
        private void DogMove(object sender, MouseEventArgs e)
        {
            if(sprite.IsMouseCaptured) {controller.Mouse.Move(CursorPoint(e),controller.Time);e.Handled=true;}
        }
        private void DogUp(object sender, MouseButtonEventArgs e)
        {
            controller.Mouse.Up(controller.Time);
            if(sprite.IsMouseCaptured)sprite.ReleaseMouseCapture();
            state.Save(stateFile);RefreshStatus();e.Handled=true;
        }

        private bool ReadyForCall()
        {
            return !closing&&IsVisible&&state.CanCall&&state.DesktopCalls&&!Travelling&&!Playing&&!Serving&&
                !controller.IsFalling&&controller.Mouse.Current==Gesture.None&&!ContextMenu.IsOpen&&Mouse.Captured==null;
        }

        private void StopDesktopCall()
        {
            if(desktopCall!=null)desktopCall.Dispose();
            desktopCall=null;
        }
        private void SyncDesktopCall()
        {
            if(closing||!IsLoaded||!IsVisible||!state.CanCall||!state.DesktopCalls||Travelling||Playing||callUnavailable){
                StopDesktopCall();return;
            }
            if(desktopCall!=null)return;
            try {
                desktopCall=new DesktopCall(this,ReadyForCall,delegate(Point click){
                    if(!ReadyForCall()){Say(Lang.T("等我站稳再叫我吧～"));return;}
                    if(!controller.Call(click)){Say(Lang.T("请在我所在的屏幕上叫我～"));return;}
                    SyncFrameSource();
                    PlaySfx(SoundKind.Jump);
                    Say(controller.Behavior.Animation=="Wave"?Lang.T("我就在这里呀～"):Lang.T("我来啦 ♡"));
                });
            }
            catch(Exception ex){
                callUnavailable=true;
                System.Diagnostics.Trace.WriteLine(ex);
                Say(Lang.T("呼唤按钮启用失败，右键点我可以重试。"),5);
            }
        }

        private void ToggleStatus()
        {
            statusOpen = !statusOpen;
            statusCard.Visibility = statusOpen ? Visibility.Visible : Visibility.Collapsed;
            if(statusOpen&&!Serving&&!effectBubble.IsVisible)SetActionBarVisible(true);
            RefreshStatus();
        }

        private void SetActionBarVisible(bool visible)
        {
            if (actionBar.IsHitTestVisible == visible) return;
            actionBar.IsHitTestVisible = visible;
            actionBar.Opacity = visible ? 1 : 0;
            PositionChrome();
        }

        private void Say(string message,int seconds=3)
        {
            speech.Text = message;
            speechBubble.Visibility = Visibility.Visible;
            PositionChrome();
            messageTimer.Stop(); messageTimer.Interval=TimeSpan.FromSeconds(seconds); messageTimer.Start();
        }

        private bool IsNight() {int hour=DateTime.Now.Hour;return hour>=22||hour<7;}

        private string BondLabel()
        {
            switch (state.Bond)
            {
                case BondStage.Trusted: return Lang.T("默契");
                case BondStage.Close: return Lang.T("亲近");
                case BondStage.Familiar: return Lang.T("熟悉");
                default: return Lang.T("怕生");
            }
        }

        // Falls and explicit calls share the compositor clock. Idle animations use the
        // slower timer, so a stationary pet never keeps a permanent render subscription.
        private void SyncFrameSource()
        {
            if(closing||Playing||!IsVisible||(state.Trip.Away&&!crossing)){StopFrameSource();return;}
            bool sync=!crossing&&controller.NeedsSmoothRender;
            if(sync)
            {
                if(renderingMotion)return;
                frameTimer.Stop();
                controller.ResetFrameClock();
                lastMotionRender=TimeSpan.MinValue;
                renderingMotion=true;
                CompositionTarget.Rendering+=RenderMotion;
            }
            else
            {
                if(renderingMotion)StopFrameSource();
                if(!frameTimer.IsEnabled)controller.ResetFrameClock();
                RefreshTimerInterval();
                frameTimer.Start();
            }
        }

        private void StopFrameSource()
        {
            frameTimer.Stop();
            if(!renderingMotion)return;
            CompositionTarget.Rendering-=RenderMotion;
            renderingMotion=false;
        }

        private void RefreshTimerInterval()
        {
            double interval=crossing||controller.NeedsFastTick||reward.Fast||Serving?33:66;
            if(frameTimer.Interval.TotalMilliseconds!=interval)frameTimer.Interval=TimeSpan.FromMilliseconds(interval);
        }

        private void RenderMotion(object sender,EventArgs args)
        {
            TimeSpan frame=((RenderingEventArgs)args).RenderingTime;
            if(!renderingMotion||frame==lastMotionRender)return;
            double seconds=lastMotionRender==TimeSpan.MinValue?0:Math.Max(0,(frame-lastMotionRender).TotalSeconds);
            lastMotionRender=frame;
            if(controller.IsLeaping)
            {
                controller.TickLeap(seconds);
                FollowChrome();
                if(!controller.IsLeaping)PositionChrome();
            }
            else if(controller.IsFalling)
            {
                controller.TickFall(seconds);
                FollowChrome();
                if(!controller.IsFalling)PositionChrome();
            }
            else if(controller.NeedsSmoothRender)
            {
                Animate(seconds);
            }
            if(!controller.NeedsSmoothRender)SyncFrameSource();
        }

        private void UpdateFestival(DateTime local)
        {
            if(!state.Personality.UpdateFestival(local)) return;
            if(IsLoaded && !Playing) RefreshStatus();
        }

        private void CheckIdleEvents()
        {
            if(Playing || Travelling || state.Trip.HasGift || sprite.ChangingHat || effectBubble.IsVisible ||
                controller.UiEngaged || messageTimer.IsEnabled || controller.SpeechBusy ||
                controller.Behavior.Request!=Invitation.None || controller.Behavior.State!=PetMode.Idle ||
                controller.Mouse.Current!=Gesture.None)return;

            // The date may change during a nap or trip. Wait for the pet to be free,
            // then finish the change before consuming the day's one greeting.
            var festival=state.Personality.Today;
            if(sprite.Worn!=festival)
            {
                sprite.ChangeHat(festival);
                PositionChrome();
            }
            else if(state.Personality.TryGreet())
            {
                controller.Act(festival.Action,0);
                Say(festival.Greeting,6);
                state.Save(stateFile);
            }
            else if(controller.Time>45 && !IsNight() && state.Trip.Invite(state,DateTime.UtcNow))
            {
                controller.Act("Expect",0);
                Say(Lang.T("想出去寻宝啦！点头顶的「探险」陪我准备吧～"));
                state.Save(stateFile);
            }
            else if(audioReady)
            {
                controller.TryAutoLeap(!Serving);
            }
        }

        private void Animate(double? frameSeconds)
        {
            if(Playing)return;
            UpdateFestival(DateTime.Today);
            if(crossing) {AnimateTrip();return;}
            if(state.Trip.Away) return;
            if(reward.Active) TickGift();
            bool browsing=kitchenWindow!=null && kitchenWindow.WindowState!=WindowState.Minimized;
            bool changing=sprite.ChangingHat;
            controller.UiEngaged=changing || browsing || statusOpen || ContextMenu.IsOpen || actionBar.IsMouseOver || reward.IsMouseOver || Serving;
            controller.SpeechBusy=messageTimer.IsEnabled || book!=null || profileWindow!=null || reward.Active || browsing;
            controller.Tick(frameSeconds);
            if(changing && !sprite.ChangingHat)PositionChrome();
            TickMeal();
            CheckHomecoming();
            if(controller.Behavior.TryHungerNotice(messageTimer.IsEnabled || browsing || changing)) Say(HungerNotice);
            if(IsVisible)CheckIdleEvents();
            if(!renderingMotion)RefreshTimerInterval();
            if(controller.CursorNearPet || statusOpen || ContextMenu.IsOpen || actionBar.IsMouseOver || Serving)hoverUntil=controller.Time+1.2;
            if(effectBubble.IsVisible&&DateTime.Now>=effectUntil)ClearEffect();
            SetActionBarVisible(!sprite.ChangingHat&&!Serving&&!effectBubble.IsVisible&&controller.Time<hoverUntil);
            if(statusOpen&&lastHint!=StatusHint())RefreshStatus();
            FollowChrome();
        }
    }
}
