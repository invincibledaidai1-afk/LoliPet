using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using Microsoft.Win32;

namespace LoliPet
{
    internal sealed class Wardrobe : Window
    {
        private static readonly Brush Ink = PetArt.Brush("#392D43");
        private static readonly Brush Muted = PetArt.Brush("#705E74");
        private static readonly Brush Accent = PetArt.Brush("#75558B");
        private static readonly Brush Line = PetArt.Brush("#E7DDEA");
        private static readonly Style RoundedButtonStyle = CreateButtonStyle();

        private readonly PetStore store;
        private readonly Action<int> select;
        private readonly Action updatePet;
        private readonly PetArt[] previews = new PetArt[PetProfile.All.Length];
        private readonly Button[] cards = new Button[PetProfile.All.Length];
        private readonly TextBlock[] captions = new TextBlock[PetProfile.All.Length];
        private readonly TextBlock currentName = Label("", 12, Accent);
        private readonly TextBlock status = Label("", 12, Muted);
        private readonly Button restore;

        public Wardrobe(PetStore store, Action<int> select, Action updatePet)
        {
            this.store = store;
            this.select = select;
            this.updatePet = updatePet;
            Title = "衣橱";
            Width = 494;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = PetArt.Brush("#FAF6FA");
            FontFamily = new FontFamily("Microsoft YaHei UI");
            UseLayoutRounding = true;

            var content = new StackPanel { Margin = new Thickness(22, 19, 22, 20) };
            var header = new DockPanel { Margin = new Thickness(0, 0, 0, 15) };
            var current = new Border
            {
                Background = PetArt.Brush("#EEE5F5"),
                Padding = new Thickness(11, 5, 11, 5),
                CornerRadius = new CornerRadius(12),
                VerticalAlignment = VerticalAlignment.Center,
                Child = currentName
            };
            DockPanel.SetDock(current, Dock.Right);
            header.Children.Add(current);
            var heading = Label("衣橱", 25, Ink);
            heading.FontWeight = FontWeights.Bold;
            header.Children.Add(heading);
            content.Children.Add(header);

            var grid = new UniformGrid { Columns = 2, Margin = new Thickness(-4, 0, -4, 0) };
            for (int i = 0; i < PetProfile.All.Length; i++) grid.Children.Add(CreateCard(i));
            content.Children.Add(grid);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 13, 0, 0) };
            var import = MakeButton("导入透明 PNG…");
            import.Background = Accent;
            import.BorderBrush = Accent;
            import.Foreground = Brushes.White;
            import.Click += (sender, args) => Import();
            actions.Children.Add(import);
            restore = MakeButton("恢复内置外观");
            restore.Margin = new Thickness(8, 0, 0, 0);
            restore.Click += (sender, args) => Restore();
            actions.Children.Add(restore);
            content.Children.Add(actions);
            status.Margin = new Thickness(1, 8, 0, 0);
            status.MinHeight = 18;
            status.TextWrapping = TextWrapping.Wrap;
            content.Children.Add(status);

            Content = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            MaxHeight = SystemParameters.WorkArea.Height;
            KeyDown += (sender, args) => { if (args.Key == System.Windows.Input.Key.Escape) Close(); };
            Refresh();
        }

        private Button CreateCard(int index)
        {
            var profile = PetProfile.All[index];
            var art = new PetArt { Width = 56, Height = 51 };
            previews[index] = art;
            var previewTile = new Border
            {
                Width = 56,
                Height = 51,
                Margin = new Thickness(1, 0, 6, 0),
                Background = PetArt.Brush("#F4EDF6"),
                CornerRadius = new CornerRadius(8),
                Child = art
            };
            var name = Label(profile.Name, 14, Ink);
            name.FontWeight = FontWeights.SemiBold;
            var caption = Label("", 10, Muted);
            caption.Margin = new Thickness(0, 4, 0, 0);
            captions[index] = caption;

            var labels = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            labels.Children.Add(name);
            labels.Children.Add(caption);
            var layout = new DockPanel();
            layout.Children.Add(previewTile);
            layout.Children.Add(labels);

            var button = MakeButton(layout);
            button.Height = 63;
            button.Margin = new Thickness(4, 0, 4, 7);
            button.Padding = new Thickness(5, 0, 6, 0);
            button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            button.Click += (sender, args) =>
            {
                select(index);
                Refresh();
            };
            cards[index] = button;
            return button;
        }

        private void Refresh(string message = null)
        {
            var selected = PetProfile.All[store.SelectedIndex];
            currentName.Text = "当前  ·  " + selected.Name;
            bool custom = store.Skin(selected) != null;
            bool hasBuiltIn = PetArt.HasBuiltIn(selected);
            restore.IsEnabled = custom;
            restore.Content = hasBuiltIn ? "恢复内置外观" : "移除自定义外观";
            status.Foreground = Muted;
            status.Text = message ?? (custom ? "当前角色使用自定义外观。" :
                hasBuiltIn ? "当前角色使用内置外观。" : "请导入此角色的透明 PNG 外观。");

            for (int i = 0; i < cards.Length; i++)
            {
                var profile = PetProfile.All[i];
                var skin = store.Skin(profile);
                bool active = i == store.SelectedIndex;
                previews[i].SetLook(profile, skin);
                captions[i].Text = profile.Series + (skin != null ? " · 自定义" :
                    PetArt.HasBuiltIn(profile) ? "" : " · 待导入");
                cards[i].Background = active ? PetArt.Brush("#F0E7F6") : Brushes.White;
                cards[i].BorderBrush = active ? PetArt.Brush("#AC8CBD") : Line;
                AutomationProperties.SetName(cards[i], profile.Name + (active ? "，已选中，" : "，") + captions[i].Text);
            }
        }

        private void Import()
        {
            var picker = new OpenFileDialog
            {
                Title = "给 " + PetProfile.All[store.SelectedIndex].Name + " 选择 PNG 外观",
                DefaultExt = ".png",
                Filter = "PNG 图片 (*.png)|*.png",
                CheckFileExists = true
            };
            if (picker.ShowDialog(this) != true) return;

            try
            {
                store.Import(PetProfile.All[store.SelectedIndex], picker.FileName);
                updatePet();
                Refresh("外观已导入。");
            }
            catch (InvalidDataException error) { ShowError(error.Message); }
            catch (IOException) { ShowError("无法读取图片或写入程序目录。"); }
            catch (UnauthorizedAccessException) { ShowError("无法读取图片或写入程序目录。"); }
            catch (FormatException) { ShowError("PNG 图片无法打开，请换一张。"); }
            catch (NotSupportedException) { ShowError("PNG 图片无法打开，请换一张。"); }
        }

        private void Restore()
        {
            try
            {
                store.Restore(PetProfile.All[store.SelectedIndex]);
                updatePet();
                Refresh(PetArt.HasBuiltIn(PetProfile.All[store.SelectedIndex]) ? "已恢复内置外观。" : "已移除自定义外观。");
            }
            catch (IOException) { ShowError("无法更新外观，请检查程序目录是否可写。"); }
            catch (UnauthorizedAccessException) { ShowError("无法更新外观，请检查程序目录是否可写。"); }
        }

        private void ShowError(string message)
        {
            status.Foreground = PetArt.Brush("#A1375E");
            status.Text = message;
        }

        private static TextBlock Label(string text, double size, Brush brush)
        {
            return new TextBlock { Text = text, FontSize = size, Foreground = brush };
        }

        private static Button MakeButton(object content)
        {
            return new Button
            {
                Content = content,
                Style = RoundedButtonStyle,
                Background = Brushes.White,
                Foreground = Ink,
                BorderBrush = Line,
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(12, 7, 12, 7),
                Cursor = System.Windows.Input.Cursors.Hand
            };
        }

        private static Style CreateButtonStyle()
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(11));
            border.SetBinding(Border.BackgroundProperty, TemplateBinding("Background"));
            border.SetBinding(Border.BorderBrushProperty, TemplateBinding("BorderBrush"));
            border.SetBinding(Border.BorderThicknessProperty, TemplateBinding("BorderThickness"));
            border.SetBinding(Border.PaddingProperty, TemplateBinding("Padding"));
            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetBinding(HorizontalAlignmentProperty, TemplateBinding("HorizontalContentAlignment"));
            presenter.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);

            var template = new ControlTemplate(typeof(Button)) { VisualTree = border };
            var style = new Style(typeof(Button));
            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            var hover = new Trigger { Property = IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(OpacityProperty, 0.83));
            style.Triggers.Add(hover);
            var disabled = new Trigger { Property = IsEnabledProperty, Value = false };
            disabled.Setters.Add(new Setter(OpacityProperty, 0.48));
            style.Triggers.Add(disabled);
            return style;
        }

        private static Binding TemplateBinding(string property)
        {
            return new Binding(property) { RelativeSource = RelativeSource.TemplatedParent };
        }
    }
}
