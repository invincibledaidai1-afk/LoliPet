using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LoliPet
{
    internal sealed class PetProfile
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Series;
        public readonly string[] Messages;

        private PetProfile(string id, string name, string series, params string[] messages)
        {
            Id = id;
            Name = name;
            Series = series;
            Messages = messages;
        }

        public static readonly PetProfile[] All =
        {
            // Each profile has seven character lines followed by three everyday care lines.
            new PetProfile("ai", "雏鹤爱", "龙王的工作！",
                "这步棋让我再想一想。", "师父，我把昨天的棋谱摆好了！", "我找到了一手新的走法。",
                "棋子放下去的声音，真好听。", "这盘我想执先手，可以吗？", "再给我一道诘将题吧！", "棋盘收好啦，明天还想再下一局。",
                "先喝口水再继续吧，棋盘又不会跑。", "眼睛累了就看看窗外。", "今天早点睡，明天再来琢磨这一手。"),
            new PetProfile("satone", "七宫智音", "中二病也要谈恋爱！",
                "魔法魔王少女，今天也准时登场！", "今天可以把这条围巾当作信号。", "我在天台留了一处秘密据点。",
                "这枚小徽章，是我们今天的通行证。", "把暗号说小声点，风也会偷听。", "别急着揭开封印，先看我演示。", "下一次碰面，我们换一个新的暗号吧。",
                "累了就暂停冒险，歇够了再回来。", "肩膀放松一点，围巾都快被你绷直啦。", "把烦心事写一写，也可以和信任的人说说。"),
            new PetProfile("cocoa", "保登心爱", "请问您今天要来点兔子吗？",
                "欢迎来兔子之家！给你留了窗边的位置。", "面包刚出炉，第一块给你。", "智乃，今天的菜单也画上兔子吧！",
                "让我看看，这杯奶泡像不像小兔子。", "这次我学会把面团揉得更圆了！", "下雨天也很适合在店里坐一会儿。", "我把新烤的面包分成了两袋。",
                "累了就坐一会儿，我帮你倒杯温水。", "到饭点啦，记得给自己留点吃饭的时间。", "今天辛苦了，睡前就把烦心事放在门口吧。"),
            new PetProfile("syaro", "桐间纱路", "请问您今天要来点兔子吗？",
                "欢迎光临，今天的花草茶是洋甘菊。", "杯垫都摆好了，还差一只小茶壶。", "今天我带了自己装的茶包。",
                "这批杯子要轻轻放，别碰到杯口。", "预算算清楚了，今天也能买到喜欢的茶。", "店里今天插的是小雏菊。", "还好及时收了伞，外面下雨了。",
                "总盯着屏幕会累，站起来走走吧。", "晚饭可以简单一点，记得吃饱。", "没做完的事可以先记下来，今晚安心休息。"),
            new PetProfile("tamako", "北白川玉子", "玉子市场",
                "年糕刚出锅，要稍微放凉一点哦。", "市场今天真热闹，我听到大家在叫卖。", "这批年糕给你留了一个圆圆的。",
                "要把纸盒折好，年糕就不会挤坏。", "路过花店的时候，闻到一股好香的味道。", "要不要猜一猜今天的年糕馅？", "收了店我想去唱片店坐坐。",
                "慢慢来，做累了就把手边的东西放下。", "晚饭想吃点热乎的吗？先去盛一碗吧。", "今天走了好多路，回家记得歇歇脚。"),
            new PetProfile("kanon", "小之森夏音", "天使降临到了我身边！",
                "小依，我把今天的东西都放进书包啦。", "我们一起带上这本图画书吧。", "走慢一点，我想看看路边的小花。",
                "铅笔忘带了吗？我有一支备用的。", "教室的窗户打开一点，就能听到鸟叫。", "一起走的话，回家的路也没那么远。", "我把借来的橡皮放回原处啦。",
                "书包太重的话，可以先放在椅子上。", "要是有件事让你为难，找个你信任的人一起想吧。", "已经很晚了，明早再做也可以。"),
            new PetProfile("hana", "白咲花", "天使降临到了我身边！",
                "今天想吃外皮酥酥的菠萝包。", "点心的香味从厨房飘过来了。", "做饼干的时候，我想挑花朵模具。",
                "这个发夹很牢，跑起来不会掉。", "橱窗里有一个长得像小猫的面包。", "剩下的饼干装起来，明天还能吃。", "我想先尝一小口，看看烤得怎么样。",
                "饿了就先吃点东西，回来再做。", "累的时候可以闭眼休息一小会儿。", "椅子靠背很舒服，别一直往前探。"),
            new PetProfile("shiroha", "鸣濑白羽", "Summer Pockets",
                "这个时候，海边的风最轻。", "西瓜冰要快点吃，等会儿就化了。", "如果走到堤岸尽头，能听见浪拍在石头上。",
                "傍晚去海边的话，记得避开湿滑的石头。", "今天的云，像是刚洗过一样。", "回去之前，我想再看一会儿海。", "你有空的话，可以来这儿坐坐。",
                "忙了一整天，记得吃晚饭。", "天气热就喝口水，找个凉快的位置歇一下。", "如果睡不着，先放下屏幕，听一会儿周围的声音。"),
            new PetProfile("rikka", "小鸟游六花", "中二病也要谈恋爱！",
                "爆裂吧，现实！粉碎吧，精神！", "告诉我，今晚的月亮在第几重结界？", "我的眼罩感应到了桌角的波动。",
                "把这枚普通的回形针收好，它是契约信物。", "注意，窗外的鸽子可能是侦察员。", "结界还差一步，把窗帘拉上。", "今晚的暗号藏在月亮右边。",
                "魔力用得差不多了，先把肩膀松一松。", "今晚暂停探索，早些睡，明天再调查。", "遇到不好过的一天，记得和信任的人说说。"),
            new PetProfile("chino", "香风智乃", "请问您今天要来点兔子吗？",
                "欢迎光临。", "今天用的豆子，闻起来有一点巧克力味。", "提比，那里是客人的椅子。",
                "杯子请小心拿，我刚温过。", "心爱小姐，你又把兔子画在菜单上了。", "如果坐在窗边，能看见街角的花。", "请稍等，我先把柜台擦干净。",
                "累了的话，可以抱一下，也可以在这里坐一会儿。", "手凉的话，先捧一杯温水吧。", "关门时间到了。您今天也早点休息。")
        };
    }

    internal sealed class Conversations
    {
        private readonly Random random = new Random();
        private readonly Dictionary<string, int> lastByProfile = new Dictionary<string, int>();

        public string Pick(PetProfile profile)
        {
            int last;
            int next;
            if (lastByProfile.TryGetValue(profile.Id, out last))
            {
                next = random.Next(profile.Messages.Length - 1);
                if (next >= last) next++;
            }
            else
            {
                next = random.Next(profile.Messages.Length);
            }
            lastByProfile[profile.Id] = next;
            return profile.Messages[next];
        }
    }

    internal sealed class HourlyReminder
    {
        private static readonly string[] Messages =
        {
            "别忘了喝点水！", "该喝水啦！", "来喝口水吧！", "喝几口水，休息一下吧！"
        };
        private DateTimeOffset? lastReminder;

        public string TakeMessage(DateTimeOffset localNow)
        {
            if (localNow.Minute != 0) return null;

            var hour = new DateTimeOffset(localNow.Date.AddHours(localNow.Hour), localNow.Offset);
            if (lastReminder == hour) return null;
            lastReminder = hour;
            return Messages[localNow.Hour % Messages.Length];
        }
    }

    internal sealed class PetStore
    {
        private readonly string folder;
        private readonly Dictionary<string, BitmapSource> skins = new Dictionary<string, BitmapSource>();
        public int SelectedIndex;
        public Point? Position;

        public PetStore(string root)
        {
            folder = Path.Combine(root, "pet-data");
            try
            {
                var lines = File.ReadAllLines(Path.Combine(folder, "settings.txt"));
                if (lines.Length > 0)
                {
                    int index = Array.FindIndex(PetProfile.All, profile => profile.Id == lines[0]);
                    if (index >= 0) SelectedIndex = index;
                }
                double x, y;
                if (lines.Length == 3 &&
                    double.TryParse(lines[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) &&
                    double.TryParse(lines[2], NumberStyles.Float, CultureInfo.InvariantCulture, out y) &&
                    Math.Abs(x) < 1000000 && Math.Abs(y) < 1000000)
                {
                    Position = new Point(x, y);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public void Save()
        {
            Directory.CreateDirectory(folder);
            var lines = new List<string> { PetProfile.All[SelectedIndex].Id };
            if (Position.HasValue)
            {
                lines.Add(Position.Value.X.ToString("R", CultureInfo.InvariantCulture));
                lines.Add(Position.Value.Y.ToString("R", CultureInfo.InvariantCulture));
            }
            WriteAtomically(Path.Combine(folder, "settings.txt"), path => File.WriteAllLines(path, lines));
        }

        public BitmapSource Skin(PetProfile profile)
        {
            BitmapSource skin;
            if (skins.TryGetValue(profile.Id, out skin)) return skin;
            try { skin = ReadSkin(SkinPath(profile)); }
            catch (InvalidDataException) { }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (NotSupportedException) { }
            catch (FormatException) { }
            skins[profile.Id] = skin;
            return skin;
        }

        public void Import(PetProfile profile, string source)
        {
            var file = new FileInfo(source);
            if (file.Length > 12 * 1024 * 1024)
                throw new InvalidDataException("PNG 文件须小于或等于 12 MB。");

            Directory.CreateDirectory(folder);
            BitmapSource skin = null;
            WriteAtomically(SkinPath(profile), path =>
            {
                File.Copy(source, path, true);
                skin = ReadSkin(path);
            });
            skins[profile.Id] = skin;
        }

        public void Restore(PetProfile profile)
        {
            File.Delete(SkinPath(profile));
            skins.Remove(profile.Id);
        }

        private string SkinPath(PetProfile profile)
        {
            return Path.Combine(folder, profile.Id + ".png");
        }

        private static void WriteAtomically(string target, Action<string> write)
        {
            string temporary = target + ".tmp";
            try
            {
                write(temporary);
                if (File.Exists(target)) File.Replace(temporary, target, null);
                else File.Move(temporary, target);
            }
            finally { File.Delete(temporary); }
        }

        private static BitmapSource ReadSkin(string path)
        {
            using (var stream = File.OpenRead(path))
            {
                byte[] header = new byte[24];
                byte[] signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
                if (stream.Read(header, 0, header.Length) != header.Length)
                    throw new InvalidDataException("请选择有效的 PNG 图片。");
                for (int i = 0; i < signature.Length; i++)
                {
                    if (header[i] != signature[i])
                        throw new InvalidDataException("请选择有效的 PNG 图片。");
                }
                if (PngDimension(header, 16) > 4096 || PngDimension(header, 20) > 4096)
                    throw new InvalidDataException("PNG 的宽和高都须小于或等于 4096 像素。");

                stream.Position = 0;
                BitmapSource image = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat,
                    BitmapCacheOption.OnLoad).Frames[0];
                var rgba = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
                int stride = rgba.PixelWidth * 4;
                byte[] pixels = new byte[stride * rgba.PixelHeight];
                rgba.CopyPixels(pixels, stride, 0);

                int left = rgba.PixelWidth, top = rgba.PixelHeight, right = -1, bottom = -1;
                for (int y = 0; y < rgba.PixelHeight; y++)
                {
                    for (int x = 0; x < rgba.PixelWidth; x++)
                    {
                        if (pixels[y * stride + x * 4 + 3] == 0) continue;
                        left = Math.Min(left, x);
                        top = Math.Min(top, y);
                        right = Math.Max(right, x);
                        bottom = Math.Max(bottom, y);
                    }
                }
                if (right < 0) throw new InvalidDataException("这张 PNG 是全透明的，请换一张。");

                var cropped = new CroppedBitmap(rgba, new Int32Rect(left, top, right - left + 1, bottom - top + 1));
                if (Math.Max(cropped.PixelWidth, cropped.PixelHeight) > 512)
                {
                    double scale = 512.0 / Math.Max(cropped.PixelWidth, cropped.PixelHeight);
                    image = new TransformedBitmap(cropped, new ScaleTransform(scale, scale));
                }
                else image = cropped;
                image.Freeze();
                return image;
            }
        }

        private static uint PngDimension(byte[] header, int offset)
        {
            return ((uint)header[offset] << 24) | ((uint)header[offset + 1] << 16) |
                ((uint)header[offset + 2] << 8) | header[offset + 3];
        }
    }
}
