using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LoliPet
{
    internal sealed class PetArt : FrameworkElement
    {
        public const double ArtWidth = 156;
        public const double ArtHeight = 162;
        private const int FrameWidth = 256;
        private const int FrameHeight = 288;
        private const int AtlasColumns = 5;
        private const int ClosedFrameRowOffset = 2;
        private static readonly string[] SpriteOrder =
        {
            "ai", "satone", "cocoa", "syaro", "tamako",
            "kanon", "hana", "shiroha", "rikka", "chino"
        };
        private static readonly Lazy<Dictionary<string, BitmapSource[]>> BuiltIn =
            new Lazy<Dictionary<string, BitmapSource[]>>(ReadFrames);
        private static readonly Dictionary<string, Brush> BrushesByHex = new Dictionary<string, Brush>();
        private BitmapSource[] frames;
        private BitmapSource custom;
        private bool eyesClosed, showPlaceholder;

        public static bool HasBuiltIn(PetProfile profile)
        {
            return BuiltIn.Value.ContainsKey(profile.Id);
        }

        public void SetLook(PetProfile profile, BitmapSource image, bool showPlaceholder = false)
        {
            BuiltIn.Value.TryGetValue(profile.Id, out frames);
            custom = image;
            this.showPlaceholder = showPlaceholder;
            eyesClosed = false;
            InvalidateVisual();
        }

        public void SetBlink(bool value)
        {
            if (frames == null || custom != null || value == eyesClosed) return;
            eyesClosed = value;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawing)
        {
            base.OnRender(drawing);
            var image = custom;
            if (image == null && frames != null) image = frames[eyesClosed ? 1 : 0];
            if (image == null && !showPlaceholder) return;
            bool placeholder = image == null;
            if (placeholder) image = AppIdentity.WindowIcon;

            double scale = Math.Min(ActualWidth / ArtWidth, ActualHeight / ArtHeight);
            drawing.PushTransform(new TranslateTransform(
                (ActualWidth - ArtWidth * scale) / 2, (ActualHeight - ArtHeight * scale) / 2));
            drawing.PushTransform(new ScaleTransform(scale, scale));

            drawing.DrawEllipse(Brush("#30674B70"), null, new Point(78, 151), 49, 6);
            double maxWidth = placeholder ? 96 : 146;
            double fit = Math.Min(maxWidth / image.PixelWidth, 150.0 / image.PixelHeight);
            double width = image.PixelWidth * fit;
            double height = image.PixelHeight * fit;
            drawing.DrawImage(image, new Rect(78 - width / 2, 153 - height, width, height));

            drawing.Pop();
            drawing.Pop();
        }

        private static Dictionary<string, BitmapSource[]> ReadFrames()
        {
            BitmapSource atlas;
            using (var stream = typeof(PetArt).Assembly.GetManifestResourceStream("LoliPet.Portraits"))
            {
                if (stream == null) throw new InvalidOperationException("缺少内置角色素材。");
                atlas = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            }
            atlas.Freeze();
            var result = new Dictionary<string, BitmapSource[]>();
            for (int i = 0; i < SpriteOrder.Length; i++)
            {
                int x = (i % AtlasColumns) * FrameWidth;
                int y = (i / AtlasColumns) * FrameHeight;
                var open = new CroppedBitmap(atlas, new Int32Rect(x, y, FrameWidth, FrameHeight));
                var closed = new CroppedBitmap(atlas,
                    new Int32Rect(x, y + ClosedFrameRowOffset * FrameHeight, FrameWidth, FrameHeight));
                open.Freeze();
                closed.Freeze();
                result.Add(SpriteOrder[i], new BitmapSource[] { open, closed });
            }
            return result;
        }

        internal static Brush Brush(string hex)
        {
            Brush brush;
            if (!BrushesByHex.TryGetValue(hex, out brush))
            {
                brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
                brush.Freeze();
                BrushesByHex[hex] = brush;
            }
            return brush;
        }
    }
}
