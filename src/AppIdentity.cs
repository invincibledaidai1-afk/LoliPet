using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Gdi = System.Drawing;
using Forms = System.Windows.Forms;

namespace LoliPet
{
    internal static class AppIdentity
    {
        public const string Name = "萝莉桌宠";
        private static readonly Lazy<BitmapSource> Artwork = new Lazy<BitmapSource>(LoadWindowIcon);

        public static BitmapSource WindowIcon { get { return Artwork.Value; } }

        public static BitmapSource PortraitIcon(BitmapSource portrait)
        {
            if (portrait == null) return WindowIcon;
            int edge = Math.Min(portrait.PixelWidth, portrait.PixelHeight);
            var crop = new CroppedBitmap(portrait, new Int32Rect((portrait.PixelWidth - edge) / 2, 0, edge, edge));
            crop.Freeze();
            return crop;
        }

        public static Gdi.Icon CreateTrayIcon(BitmapSource portrait)
        {
            if (portrait != null) return RasterIcon(portrait);
            using (var stream = OpenIcon())
            using (var icon = new Gdi.Icon(stream, Forms.SystemInformation.SmallIconSize))
                return (Gdi.Icon)icon.Clone();
        }

        private static Gdi.Icon RasterIcon(BitmapSource image)
        {
            var size = Forms.SystemInformation.SmallIconSize;
            var visual = new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
            using (var drawing = visual.RenderOpen())
                drawing.DrawImage(image, new Rect(0, 0, size.Width, size.Height));
            var pixels = new RenderTargetBitmap(size.Width, size.Height, 96, 96, PixelFormats.Pbgra32);
            pixels.Render(visual);

            using (var bitmap = new Gdi.Bitmap(size.Width, size.Height, Gdi.Imaging.PixelFormat.Format32bppPArgb))
            {
                var data = bitmap.LockBits(new Gdi.Rectangle(0, 0, size.Width, size.Height),
                    Gdi.Imaging.ImageLockMode.WriteOnly, Gdi.Imaging.PixelFormat.Format32bppPArgb);
                try { pixels.CopyPixels(Int32Rect.Empty, data.Scan0, data.Stride * size.Height, data.Stride); }
                finally { bitmap.UnlockBits(data); }

                IntPtr handle = bitmap.GetHicon();
                try
                {
                    using (var icon = Gdi.Icon.FromHandle(handle)) return (Gdi.Icon)icon.Clone();
                }
                finally { DestroyIcon(handle); }
            }
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr icon);

        private static BitmapSource LoadWindowIcon()
        {
            using (var stream = OpenIcon())
            {
                var decoder = new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat,
                    BitmapCacheOption.OnLoad);
                var icon = decoder.Frames.OrderByDescending(frame => frame.PixelWidth).First();
                icon.Freeze();
                return icon;
            }
        }

        private static Stream OpenIcon()
        {
            var stream = typeof(AppIdentity).Assembly.GetManifestResourceStream("LoliPet.Icon");
            if (stream == null) throw new InvalidOperationException("缺少应用图标。");
            return stream;
        }
    }
}
