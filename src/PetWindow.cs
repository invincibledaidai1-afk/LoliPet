using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace LoliPet
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool first;
            using (var reveal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\LoliPet.Reveal"))
            using (var instance = new Mutex(true, @"Local\LoliPet.Desktop", out first))
            {
                if (!first) { reveal.Set(); return; }
                var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                var window = new PetWindow();
                var registration = ThreadPool.RegisterWaitForSingleObject(reveal,
                    (state, timedOut) => window.Dispatcher.BeginInvoke(new Action(window.ShowPet)),
                    null, Timeout.Infinite, false);
                try { app.Run(window); }
                finally { registration.Unregister(null); }
            }
        }
    }

    internal sealed class PetWindow : Window
    {
        private const double WindowWidth = 210;
        private const double BubbleHeight = 184;
        private const double PetHeight = PetArt.ArtHeight;
        private const double WindowHeight = BubbleHeight + PetHeight;
        private static readonly PetProfile IconProfile = Array.Find(PetProfile.All, profile => profile.Id == "chino");
        private readonly Canvas root = new Canvas();
        private readonly PetArt pet = new PetArt { Width = PetArt.ArtWidth, Height = PetHeight };
        private readonly ScaleTransform squash = new ScaleTransform(1, 1);
        private readonly PetBubble bubble = new PetBubble();
        private readonly PetStore store = new PetStore(AppDomain.CurrentDomain.BaseDirectory);
        private readonly Conversations conversations = new Conversations();
        private readonly HourlyReminder reminder = new HourlyReminder();
        private readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private readonly DispatcherTimer bubbleTimer = new DispatcherTimer();
        private readonly DispatcherTimer idleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        private readonly DispatcherTimer blinkTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(145) };
        private readonly Random blinkTiming = new Random();
        private readonly Forms.NotifyIcon tray;
        private System.Drawing.Icon trayArtwork;
        private BitmapSource iconSource;
        private Wardrobe wardrobe;
        private Point anchor, dragOrigin, cursorOrigin;
        private bool dragging, pressed;

        public PetWindow()
        {
            Title = AppIdentity.Name;
            iconSource = store.Skin(IconProfile);
            Icon = AppIdentity.PortraitIcon(iconSource);
            trayArtwork = AppIdentity.CreateTrayIcon(iconSource == null ? null : (BitmapSource)Icon);
            Width = WindowWidth;
            Height = WindowHeight;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            FontFamily = new FontFamily("Microsoft YaHei UI");
            Content = root;

            root.Children.Add(bubble);
            root.Children.Add(pet);
            Canvas.SetLeft(pet, (WindowWidth - PetArt.ArtWidth) / 2);
            pet.RenderTransform = squash;
            pet.RenderTransformOrigin = new Point(0.5, 0.92);
            pet.Cursor = Cursors.Hand;
            pet.MouseLeftButtonDown += PressPet;
            pet.MouseMove += MovePet;
            pet.MouseLeftButtonUp += ReleasePet;
            pet.LostMouseCapture += (sender, args) => { pressed = false; dragging = false; };
            pet.ContextMenu = MakeContextMenu();
            bubble.MouseLeftButtonUp += (sender, args) => HideBubble();
            UpdateLook();

            tray = MakeTray();
            SourceInitialized += (sender, args) => Place(store.Position ?? InitialPosition());
            Loaded += (sender, args) => { clock.Start(); idleTimer.Start(); CheckTime(); };
            clock.Tick += (sender, args) => CheckTime();
            bubbleTimer.Tick += (sender, args) => HideBubble();
            idleTimer.Tick += (sender, args) =>
            {
                idleTimer.Interval = TimeSpan.FromMilliseconds(blinkTiming.Next(2700, 5201));
                if (!IsVisible || pressed) return;
                pet.SetBlink(true);
                blinkTimer.Start();
            };
            blinkTimer.Tick += (sender, args) => { pet.SetBlink(false); blinkTimer.Stop(); };
        }

        private PetProfile Current { get { return PetProfile.All[store.SelectedIndex]; } }

        private void UpdateLook()
        {
            pet.SetLook(Current, store.Skin(Current), true);
            AutomationProperties.SetName(pet, Current.Name + "，左键聊天，右键打开菜单");
        }

        private ContextMenu MakeContextMenu()
        {
            var menu = new ContextMenu { FontFamily = FontFamily };
            menu.Items.Add(MenuAction("衣橱", OpenWardrobe));
            menu.Items.Add(MenuAction("隐藏桌宠", ToggleVisibility));
            menu.Items.Add(new Separator());
            menu.Items.Add(MenuAction("退出", Close));
            return menu;
        }

        private static MenuItem MenuAction(string title, Action action)
        {
            var item = new MenuItem { Header = title };
            item.Click += (sender, args) => action();
            return item;
        }

        private Forms.NotifyIcon MakeTray()
        {
            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("衣橱", null, (sender, args) => OpenWardrobe());
            var visibility = menu.Items.Add("隐藏桌宠", null, (sender, args) => ToggleVisibility());
            menu.Opening += (sender, args) => visibility.Text = IsVisible ? "隐藏桌宠" : "显示桌宠";
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("退出", null, (sender, args) => Close());
            var icon = new Forms.NotifyIcon
            {
                Icon = trayArtwork,
                Text = AppIdentity.Name,
                ContextMenuStrip = menu,
                Visible = true
            };
            icon.MouseClick += (sender, args) => { if (args.Button == Forms.MouseButtons.Left) ShowPet(); };
            icon.DoubleClick += (sender, args) => { if (!IsVisible) ShowPet(); else OpenWardrobe(); };
            return icon;
        }

        private void ToggleVisibility()
        {
            if (!IsVisible) { ShowPet(); return; }
            HideBubble();
            Hide();
        }

        internal void ShowPet()
        {
            if (IsVisible || !IsLoaded) return;
            Show();
            Place(anchor);
        }

        private void OpenWardrobe()
        {
            if (wardrobe != null) { wardrobe.Activate(); return; }
            wardrobe = new Wardrobe(store, SelectProfile, RefreshArtwork) { Icon = Icon };
            wardrobe.Closed += (sender, args) => wardrobe = null;
            wardrobe.Show();
            wardrobe.Activate();
        }

        private void RefreshArtwork()
        {
            UpdateLook();
            var importedPortrait = store.Skin(IconProfile);
            if (importedPortrait == iconSource) return;

            var newIcon = AppIdentity.PortraitIcon(importedPortrait);
            var newTrayIcon = AppIdentity.CreateTrayIcon(importedPortrait == null ? null : newIcon);
            tray.Icon = newTrayIcon;
            trayArtwork.Dispose();
            trayArtwork = newTrayIcon;
            iconSource = importedPortrait;
            Icon = newIcon;
            wardrobe.Icon = newIcon;
        }

        private void SelectProfile(int index)
        {
            if (index != store.SelectedIndex)
            {
                store.SelectedIndex = index;
                UpdateLook();
                HideBubble();
                SaveSettings();
            }
            if (!IsVisible) ShowPet();
            Bounce();
        }

        private void SaveSettings()
        {
            try { store.Save(); }
            catch (IOException) { ShowBubble("保存失败", "请检查程序所在目录是否可写。", false); }
            catch (UnauthorizedAccessException) { ShowBubble("保存失败", "请检查程序所在目录是否可写。", false); }
        }

        private void CheckTime()
        {
            var now = DateTimeOffset.Now;
            var message = reminder.TakeMessage(now);
            if (message != null) Remind(now.ToString("HH:mm") + "  喝水时间", message);
        }

        private void Remind(string heading, string message)
        {
            if (IsVisible) ShowBubble(heading, message, true);
            else tray.ShowBalloonTip(5000, heading, message, Forms.ToolTipIcon.None);
        }

        private void ShowBubble(string heading, string message, bool isReminder)
        {
            bubble.ShowMessage(heading, message, isReminder);
            bubbleTimer.Stop();
            bubbleTimer.Interval = TimeSpan.FromSeconds(isReminder ? 14 : 7);
            bubbleTimer.Start();
        }

        private void HideBubble()
        {
            bubbleTimer.Stop();
            bubble.Visibility = Visibility.Collapsed;
        }

        private Point InitialPosition()
        {
            var area = WorkArea(Forms.Screen.PrimaryScreen);
            return new Point(area.Right - WindowWidth / 2 - 18, area.Bottom - PetHeight / 2 - 14);
        }

        private Matrix FromDevice
        {
            get { return PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice; }
        }

        private Rect WorkArea(Forms.Screen screen)
        {
            var bounds = screen.WorkingArea;
            var convert = FromDevice;
            return new Rect(convert.Transform(new Point(bounds.Left, bounds.Top)),
                convert.Transform(new Point(bounds.Right, bounds.Bottom)));
        }

        private void Place(Point center)
        {
            var toDevice = FromDevice;
            toDevice.Invert();
            var deviceCenter = toDevice.Transform(center);
            var area = WorkArea(Forms.Screen.FromPoint(
                new System.Drawing.Point((int)deviceCenter.X, (int)deviceCenter.Y)));
            center.X = Math.Max(area.Left + WindowWidth / 2, Math.Min(area.Right - WindowWidth / 2, center.X));
            center.Y = Math.Max(area.Top + PetHeight / 2, Math.Min(area.Bottom - PetHeight / 2, center.Y));
            anchor = center;
            double petTop = center.Y - PetHeight / 2;
            bool bubbleBelow = petTop - BubbleHeight < area.Top;
            Canvas.SetTop(pet, bubbleBelow ? 0 : BubbleHeight);
            Canvas.SetTop(bubble, bubbleBelow ? PetHeight : 0);
            bubble.SetDirection(bubbleBelow);
            Left = center.X - WindowWidth / 2;
            Top = bubbleBelow ? petTop : petTop - BubbleHeight;
        }

        private Point CursorPosition(MouseEventArgs args)
        {
            return FromDevice.Transform(PointToScreen(args.GetPosition(this)));
        }

        private void PressPet(object sender, MouseButtonEventArgs args)
        {
            if (!pet.CaptureMouse()) return;
            pressed = true;
            dragging = false;
            dragOrigin = anchor;
            cursorOrigin = CursorPosition(args);
            args.Handled = true;
        }

        private void MovePet(object sender, MouseEventArgs args)
        {
            if (!pressed || args.LeftButton != MouseButtonState.Pressed) return;
            var offset = CursorPosition(args) - cursorOrigin;
            if (!dragging && !IsDrag(offset)) return;
            dragging = true;
            HideBubble();
            Place(dragOrigin + offset);
        }

        private static bool IsDrag(Vector offset)
        {
            return Math.Abs(offset.X) >= SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(offset.Y) >= SystemParameters.MinimumVerticalDragDistance;
        }

        private void ReleasePet(object sender, MouseButtonEventArgs args)
        {
            if (!pressed) return;
            var offset = CursorPosition(args) - cursorOrigin;
            bool moved = dragging || IsDrag(offset);
            pet.ReleaseMouseCapture();
            args.Handled = true;
            if (moved)
            {
                HideBubble();
                Place(dragOrigin + offset);
                store.Position = anchor;
                SaveSettings();
                return;
            }
            Bounce();
            ShowBubble(Current.Name, conversations.Pick(Current), false);
        }

        private void Bounce()
        {
            squash.BeginAnimation(ScaleTransform.ScaleXProperty, BounceFrames(1.15, 0.93, 1.025));
            squash.BeginAnimation(ScaleTransform.ScaleYProperty, BounceFrames(0.78, 1.12, 0.965));
        }

        private static DoubleAnimationUsingKeyFrames BounceFrames(double compressed, double rebound, double settle)
        {
            var frames = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
            frames.KeyFrames.Add(new EasingDoubleKeyFrame(compressed, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(95))));
            frames.KeyFrames.Add(new EasingDoubleKeyFrame(rebound, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(220)),
                new QuadraticEase { EasingMode = EasingMode.EaseOut }));
            frames.KeyFrames.Add(new EasingDoubleKeyFrame(settle, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(333)),
                new QuadraticEase { EasingMode = EasingMode.EaseOut }));
            frames.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(440)),
                new QuadraticEase { EasingMode = EasingMode.EaseOut }));
            return frames;
        }

        protected override void OnClosed(EventArgs args)
        {
            clock.Stop();
            bubbleTimer.Stop();
            idleTimer.Stop();
            blinkTimer.Stop();
            if (wardrobe != null) wardrobe.Close();
            tray.Visible = false;
            tray.ContextMenuStrip.Dispose();
            tray.Dispose();
            trayArtwork.Dispose();
            base.OnClosed(args);
        }
    }

    internal sealed class PetBubble : Canvas
    {
        private readonly Polygon tail = new Polygon();
        private readonly StackPanel copy = new StackPanel { Width = 128 };
        private readonly TextBlock title;
        private readonly TextBlock body;
        private readonly Ellipse circle;

        public PetBubble()
        {
            Width = 210;
            Height = 184;
            Visibility = Visibility.Collapsed;
            Cursor = Cursors.Hand;
            tail.Fill = PetArt.Brush("#FFFAF8");
            tail.StrokeLineJoin = PenLineJoin.Round;
            Children.Add(tail);
            circle = new Ellipse
            {
                Width = 164,
                Height = 164,
                Fill = PetArt.Brush("#FFFAF8"),
                StrokeThickness = 1.4,
                Effect = new DropShadowEffect { Color = Color.FromRgb(80, 51, 74), Opacity = 0.25,
                    BlurRadius = 13, ShadowDepth = 3, Direction = 270 }
            };
            SetLeft(circle, 23);
            SetTop(circle, 10);
            Children.Add(circle);
            title = new TextBlock { FontSize = 12, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center };
            body = new TextBlock { FontSize = 16, Foreground = PetArt.Brush("#3E2E43"),
                Margin = new Thickness(0, 11, 0, 0), TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap, LineHeight = 24 };
            copy.Children.Add(title);
            copy.Children.Add(body);
            SetLeft(copy, 41);
            Children.Add(copy);
        }

        public void SetDirection(bool belowPet)
        {
            tail.Points = belowPet
                ? new PointCollection { new Point(93, 17), new Point(105, 2), new Point(113, 17) }
                : new PointCollection { new Point(93, 166), new Point(105, 182), new Point(113, 166) };
        }

        public void ShowMessage(string heading, string message, bool reminder)
        {
            title.Text = heading;
            title.Foreground = PetArt.Brush(reminder ? "#336E90" : "#835072");
            circle.Stroke = PetArt.Brush(reminder ? "#A5CBDD" : "#DEC0D1");
            body.Text = message;
            copy.Measure(new Size(copy.Width, 164));
            SetTop(copy, 92 - copy.DesiredSize.Height / 2);
            Visibility = Visibility.Visible;
            BeginAnimation(OpacityProperty, new DoubleAnimation(0.15, 1, TimeSpan.FromMilliseconds(155)));
        }
    }
}
