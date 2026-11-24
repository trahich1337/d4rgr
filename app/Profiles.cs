using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Threading;
using System.Xml;

namespace RejoinFps
{
    internal enum RenderScale
    {
        Keep = -1,
        Half = 1,
        TwoThirds = 2,
        ThreeQuarters = 3
    }

    internal sealed class Setting
    {
        internal readonly string Label, XmlName, Flag, Fps, Balanced, FpsArg, BalancedArg;

        internal Setting(string label, string xml, string flag, string fps, string balanced,
                         string fpsArg = null, string balancedArg = null)
        {
            Label = label;
            XmlName = xml;
            Flag = flag;
            Fps = fps;
            Balanced = balanced ?? fps;
            FpsArg = fpsArg ?? fps;
            BalancedArg = balancedArg ?? (fpsArg == null ? Balanced : FpsArg);
        }

        internal string Display(string value)
        {
            if (value == null) return "—";
            if (XmlName == "SamplingMode")
            {
                switch (value)
                {
                    case "0": return "100%";
                    case "1": return "½";
                    case "2": return "⅔";
                    case "3": return "¾";
                    default: return "Режим " + value;
                }
            }
            if (value == "true" || value == "false") return value == "true" ? "Вкл." : "Выкл.";
            if (XmlName == "LodScale" || XmlName == "MaxLodScale")
            {
                double number;
                if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                    return Math.Round(number * 100) + "%";
            }
            if (XmlName == "TextureQuality" || XmlName == "GrassQuality" || XmlName == "ReflectionQuality" ||
                XmlName == "ShadowQuality" || XmlName == "PostFX")
            {
                int level;
                if (int.TryParse(value, out level))
                {
                    if (XmlName == "ShadowQuality") level--;
                    string[] levels = { "Нормально", "Высоко", "Очень высоко", "Ультра" };
                    if (level >= 0 && level < levels.Length) return levels[level];
                }
            }
            if (value == "0") return "Выкл.";
            if (XmlName == "MSAA" || XmlName == "ReflectionMSAA") return value + "×";
            return value;
        }
    }

    internal sealed class Change
    {
        internal readonly Setting Setting;
        internal readonly string Before, After;
        internal readonly bool Available;
        internal readonly bool Changed;

        internal Change(Setting setting, string before, string after, bool available, bool? changed = null)
        {
            Setting = setting;
            Before = before;
            After = after;
            Available = available;
            Changed = changed ?? (available && before != after);
        }
    }

    internal sealed class Preview
    {
        internal readonly byte[] Original, Updated;
        internal readonly List<Change> Changes;
        internal int Count { get { return Changes.Count(change => change.Changed); } }
        internal bool SupportsRenderScale
        {
            get { return Changes.Any(change => change.Setting.XmlName == "SamplingMode"); }
        }

        internal Preview(byte[] original, byte[] updated, List<Change> changes)
        {
            Original = original;
            Updated = updated;
            Changes = changes;
        }
    }

    internal sealed class Backup
    {
        internal readonly string Path;
        internal readonly DateTime Date;
        internal bool WasAbsent { get { return Path.EndsWith(".absent", StringComparison.OrdinalIgnoreCase); } }

        internal Backup(string path)
        {
            Path = path;
            string name = System.IO.Path.GetFileName(path);
            int start = name.IndexOf(".fps-", StringComparison.OrdinalIgnoreCase) + 5;
            int end = name.IndexOfAny(new[] { '-', '.' }, Math.Min(name.Length, start + 16));
            string stamp = end > start ? name.Substring(start, end - start) : "";
            DateTime date;
            Date = DateTime.TryParseExact(stamp, new[] { "yyyyMMdd-HHmmss-fffffff", "yyyyMMdd-HHmmss-fff" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
                ? date : File.GetLastWriteTime(path);
        }

        public override string ToString()
        {
            return Date.ToString("dd.MM.yyyy  HH:mm:ss") + (WasAbsent ? "  ·  Исходного файла не было" : "");
        }
    }

    internal sealed class GraphicsFile
    {
        private const int MaxSize = 1024 * 1024;
        private static readonly Regex Tokens = new Regex(@"(?:""[^""]*""|[^\s""])+");
        private static readonly Setting Sampling = new Setting("Масштаб рендера", "SamplingMode", null, "0", null);
        private static readonly Setting[] Settings = {
            new Setting("Текстуры", "TextureQuality", "-textureQuality", "0", "1"),
            new Setting("Трава", "GrassQuality", "-grassQuality", "0", null),
            new Setting("Тени", "ShadowQuality", "-shadowQuality", "0", "0", "1"),
            new Setting("Отражения", "ReflectionQuality", "-reflectionQuality", "0", "1"),
            new Setting("Сглаживание MSAA", "MSAA", null, "0", null),
            new Setting("Дальность прорисовки", "LodScale", "-lodScale", "0.250000", "0.360000", "0.25", "0.36"),
            new Setting("Сглаживание FXAA", "FXAA_Enabled", "-fxaa", "true", null, "1"),
            new Setting("MSAA отражений", "ReflectionMSAA", null, "0", null),
            new Setting("Сглаживание TXAA", "TXAA_Enabled", "-txaa", "false", null, "0"),
            new Setting("Постобработка", "PostFX", "-postFX", "0", null),
            new Setting("Затенение SSAO", "SSAO", "-SSAO", "0", null),
            new Setting("Расширенная дальность", "MaxLodScale", null, "0.000000", null),
            new Setting("Тени высокого разрешения", "UltraShadows_Enabled", null, "false", null),
            new Setting("Длинные тени", "Shadow_LongShadows", "-shadowLongShadows", "false", null, "0"),
            new Setting("Фрагменты MSAA", "MSAAFragments", null, "0", null),
            new Setting("Качество MSAA", "MSAAQuality", null, "0", null)
        };

        internal readonly string Path;
        internal readonly bool IsXml;
        internal bool IsGateMp { get { return IsGateMpSettingsName(System.IO.Path.GetFileName(Path)); } }

        internal static bool IsGateMpSettingsName(string name)
        {
            return string.Equals(name, "gta5_settings.xml", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool IsSettingsName(string name)
        {
            return IsGateMpSettingsName(name) || string.Equals(name, "settings.xml", StringComparison.OrdinalIgnoreCase);
        }

        internal GraphicsFile(string path)
        {
            Path = System.IO.Path.GetFullPath(path);
            string name = System.IO.Path.GetFileName(Path);
            IsXml = IsSettingsName(name);
            if (!IsXml && !name.Equals("commandline.txt", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Выбери gta5_settings.xml, settings.xml или GTA5.exe.");
        }

        internal static IEnumerable<Change> Sample(bool balanced)
        {
            return Settings.Select(setting => new Change(setting, null, balanced ? setting.Balanced : setting.Fps, false));
        }

        internal Preview Read(bool balanced, RenderScale scale = RenderScale.Keep)
        {
            byte[] original = ReadCurrent();
            if (IsXml)
            {
                if (original == null) throw new IOException("Файл настроек не найден.");
                return ReadXml(original, balanced, scale);
            }
            return ReadArguments(original, balanced);
        }

        internal DisplayMode ReadDisplay()
        {
            byte[] original;
            XmlDocument document = ReadDisplayDocument(out original);
            return new DisplayMode(VideoNumber(document, "ScreenWidth"), VideoNumber(document, "ScreenHeight"),
                VideoNumber(document, "RefreshRate"));
        }

        internal Preview ReadDisplay(DisplayMode mode)
        {
            if (mode == null || mode.Width <= 0 || mode.Height <= 0 || mode.RefreshRate <= 0)
                throw new ArgumentException("Сначала выбери поддерживаемое разрешение.");

            byte[] original;
            XmlDocument document = ReadDisplayDocument(out original);
            var changes = new List<Change>();
            SetVideoValue(document, changes, "ScreenWidth", mode.Width);
            SetVideoValue(document, changes, "ScreenHeight", mode.Height);
            SetVideoValue(document, changes, "RefreshRate", mode.RefreshRate);
            SetVideoValue(document, changes, "Windowed", 0);
            SetVideoValue(document, changes, "AspectRatio", 0, false);
            return SaveXmlPreview(document, original, changes);
        }

        private XmlDocument ReadDisplayDocument(out byte[] original)
        {
            if (!IsXml) throw new InvalidOperationException("Для настройки экрана нужен XML-профиль Rejoin.");
            original = ReadCurrent();
            if (original == null) throw new IOException("Файл настроек не найден.");
            return ParseXml(original);
        }

        private static int VideoNumber(XmlDocument document, string key)
        {
            var node = document.SelectSingleNode("/Settings/video/" + key + "/@value");
            int number;
            if (node == null || !int.TryParse(node.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                throw new InvalidDataException("Файл настроек не содержит значения " + key + ".");
            return number;
        }

        private static void SetVideoValue(XmlDocument document, List<Change> changes, string key, int number,
                                          bool required = true)
        {
            var node = document.SelectSingleNode("/Settings/video/" + key + "/@value");
            if (node == null)
            {
                if (required) throw new InvalidDataException("Файл настроек не содержит значения " + key + ".");
                return;
            }
            string target = number.ToString(CultureInfo.InvariantCulture);
            var change = new Change(new Setting(key, key, null, target, null), node.Value, target, true);
            if (change.Changed) node.Value = target;
            changes.Add(change);
        }

        internal byte[] ReadCurrent()
        {
            try { return ReadSmallFile(Path); }
            catch (FileNotFoundException) { return null; }
        }

        private static byte[] ReadSmallFile(string path)
        {
            using (var stream = File.OpenRead(path))
            {
                if (stream.Length > MaxSize)
                    throw new IOException("Файл настроек слишком большой.");
                var bytes = new byte[checked((int)stream.Length)];
                int offset = 0;
                while (offset < bytes.Length)
                {
                    int read = stream.Read(bytes, offset, bytes.Length - offset);
                    if (read == 0) throw new IOException("Файл изменился во время чтения.");
                    offset += read;
                }
                return bytes;
            }
        }

        private static XmlDocument ParseXml(byte[] bytes)
        {
            var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
            using (var stream = new MemoryStream(bytes))
            using (var reader = XmlReader.Create(stream, new XmlReaderSettings {
                DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxSize
            }))
                document.Load(reader);

            if (document.SelectSingleNode("/Settings/graphics/TextureQuality/@value") == null ||
                document.SelectSingleNode("/Settings/graphics/GrassQuality/@value") == null ||
                document.SelectSingleNode("/Settings/graphics/LodScale/@value") == null)
                throw new InvalidDataException("У файла нет ожидаемых параметров графики GTA V.");
            return document;
        }

        private static Preview ReadXml(byte[] bytes, bool balanced, RenderScale scale)
        {
            XmlDocument document = ParseXml(bytes);
            var changes = new List<Change>();
            var sampling = document.SelectSingleNode("/Settings/graphics/SamplingMode/@value");
            if (sampling != null && document.SelectSingleNode("/Settings/graphics/ResScalingType") == null)
            {
                string before = sampling.Value;
                string target = scale == RenderScale.Keep ? before : ((int)scale).ToString(CultureInfo.InvariantCulture);
                var change = new Change(Sampling, before, target, true);
                if (change.Changed) sampling.Value = target;
                changes.Add(change);
            }
            foreach (var setting in Settings)
            {
                var value = document.SelectSingleNode("/Settings/graphics/" + setting.XmlName + "/@value");
                string target = balanced ? setting.Balanced : setting.Fps;
                string current = value == null ? null : value.Value;
                var change = new Change(setting, current, target, value != null);
                changes.Add(change);
                if (change.Changed) value.Value = target;
            }
            return SaveXmlPreview(document, bytes, changes);
        }

        private static Preview SaveXmlPreview(XmlDocument document, byte[] bytes, List<Change> changes)
        {
            if (!changes.Any(change => change.Changed)) return new Preview(bytes, bytes, changes);
            using (var stream = new MemoryStream())
            {
                document.Save(stream);
                return new Preview(bytes, stream.ToArray(), changes);
            }
        }

        private static Preview ReadArguments(byte[] bytes, bool balanced)
        {
            Encoding encoding;
            byte[] preamble;
            string text = DecodeArguments(bytes, out encoding, out preamble);
            MatchCollection tokens = Tokens.Matches(text);
            var changes = new List<Change>();
            var removals = new List<Tuple<int, int>>();
            var arguments = new List<string>();

            foreach (var setting in Settings.Where(setting => setting.Flag != null))
            {
                var occurrences = new List<Tuple<int, int>>();
                string oldValue = null;
                for (int i = 0; i < tokens.Count; i++)
                {
                    Match token = tokens[i];
                    if (!token.Value.Trim('"').Equals(setting.Flag, StringComparison.OrdinalIgnoreCase)) continue;

                    Match end = token;
                    oldValue = null;
                    double number;
                    if (i + 1 < tokens.Count && double.TryParse(tokens[i + 1].Value.Trim('"'),
                            NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                    {
                        end = tokens[++i];
                        oldValue = end.Value.Trim('"');
                    }
                    occurrences.Add(Tuple.Create(token.Index, end.Index + end.Length - token.Index));
                }

                string target = balanced ? setting.BalancedArg : setting.FpsArg;
                string displayOld = oldValue;
                double numeric;
                bool equivalent = double.TryParse(oldValue, NumberStyles.Float, CultureInfo.InvariantCulture, out numeric) &&
                    numeric == double.Parse(target, CultureInfo.InvariantCulture);
                if (setting.Fps == "true" || setting.Fps == "false")
                {
                    if (oldValue == "0") displayOld = "false";
                    if (oldValue == "1") displayOld = "true";
                }
                var change = new Change(setting, displayOld, balanced ? setting.Balanced : setting.Fps,
                    true, !equivalent || occurrences.Count > 1);
                changes.Add(change);
                if (!change.Changed) continue;
                removals.AddRange(occurrences);
                arguments.Add(setting.Flag + " " + target);
            }

            if (arguments.Count == 0) return new Preview(bytes, bytes, changes);
            var updated = new StringBuilder(text);
            foreach (var span in removals.OrderByDescending(span => span.Item1))
                updated.Remove(span.Item1, span.Item2);
            var separator = text.Contains("\r\n") || !text.Contains("\n") ? "\r\n" : "\n";
            if (updated.Length > 0 && updated[updated.Length - 1] != '\n')
                updated.Append(separator);
            updated.Append(string.Join(separator, arguments)).Append(separator);
            byte[] payload = encoding.GetBytes(updated.ToString());
            return new Preview(bytes, preamble.Concat(payload).ToArray(), changes);
        }

        private static string DecodeArguments(byte[] bytes, out Encoding encoding, out byte[] preamble)
        {
            encoding = new UTF8Encoding(false, true);
            preamble = new byte[0];
            if (bytes == null || bytes.Length == 0) return "";
            foreach (Encoding candidate in new[] { new UTF8Encoding(true, true), Encoding.Unicode, Encoding.BigEndianUnicode })
            {
                byte[] marker = candidate.GetPreamble();
                if (!bytes.Take(marker.Length).SequenceEqual(marker)) continue;
                encoding = candidate;
                preamble = marker;
                return encoding.GetString(bytes, marker.Length, bytes.Length - marker.Length);
            }
            try { return encoding.GetString(bytes); }
            catch (DecoderFallbackException)
            {
                encoding = Encoding.Default;
                return encoding.GetString(bytes);
            }
        }

        internal List<Backup> ListBackups()
        {
            string directory = System.IO.Path.GetDirectoryName(Path);
            string name = System.IO.Path.GetFileName(Path);
            return Directory.EnumerateFiles(directory, name + ".fps-*")
                .Where(file => file.EndsWith(".bak", StringComparison.OrdinalIgnoreCase) ||
                               file.EndsWith(".absent", StringComparison.OrdinalIgnoreCase))
                .Select(file => new Backup(file)).OrderByDescending(backup => backup.Date)
                .ThenByDescending(backup => backup.Path, StringComparer.OrdinalIgnoreCase).ToList();
        }

        internal bool Apply(Preview preview)
        {
            if (preview.Count == 0) return false;
            return Commit(preview.Original, preview.Updated);
        }

        internal bool Restore(Backup backup, byte[] current)
        {
            byte[] saved = ReadSmallFile(backup.Path);
            if (backup.WasAbsent)
            {
                if (IsXml || saved.Length != 0) throw new InvalidDataException("Некорректная копия.");
                saved = null;
            }
            else if (IsXml) ParseXml(saved);

            if (Same(saved, current)) return Same(current, ReadCurrent());
            return Commit(current, saved);
        }

        private bool Commit(byte[] expected, byte[] updated)
        {
            string identity;
            using (var hash = SHA256.Create())
                identity = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(Path.ToUpperInvariant())))
                    .Replace('/', '_');
            using (var gate = new Mutex(false, "Local\\RejoinFPS-" + identity))
            {
                bool acquired;
                try { acquired = gate.WaitOne(0); }
                catch (AbandonedMutexException) { acquired = true; }
                if (!acquired) return false;
                try { return CommitLocked(expected, updated); }
                finally { gate.ReleaseMutex(); }
            }
        }

        private bool CommitLocked(byte[] expected, byte[] updated)
        {
            string suffix = DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff", CultureInfo.InvariantCulture) +
                "-" + Guid.NewGuid().ToString("N");
            string backup = Path + ".fps-" + suffix + (expected == null ? ".absent" : ".bak");
            string temp = Path + "." + suffix + ".tmp";

            if (expected == null && updated == null) return ReadCurrent() == null;
            try
            {
                if (updated != null) File.WriteAllBytes(temp, updated);
                if (!Same(expected, ReadCurrent())) return false;
                if (updated == null)
                {
                    File.Move(Path, backup);
                }
                else if (expected != null)
                {
                    File.Replace(temp, Path, backup);
                }
                else
                {
                    using (File.Open(backup, FileMode.CreateNew)) { }
                    try { File.Move(temp, Path); }
                    catch
                    {
                        File.Delete(backup);
                        throw;
                    }
                }
                return true;
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        private static bool Same(byte[] left, byte[] right)
        {
            return left == null ? right == null : right != null && left.SequenceEqual(right);
        }
    }

    internal static class Discovery
    {
        internal static string GateMpSettings()
        {
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(roaming, "GateMP", "gta5_settings.xml");
        }

        internal static IEnumerable<string> ConfigFolders()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (string folder in new[] { docs, Path.Combine(profile, "Documents") }.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                yield return Path.Combine(folder, @"Rockstar Games\GTA V");
                yield return Path.Combine(folder, @"Rockstar Games\GTAV");
                yield return Path.Combine(folder, "Rejoin");
            }
        }

        internal static string LauncherGameFolder()
        {
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string config = Path.Combine(roaming, @".rejoin\userconfig.yml");
            try
            {
                string line = File.ReadLines(config).FirstOrDefault(value => value.StartsWith("dir:", StringComparison.Ordinal));
                if (line == null) return null;
                string dir = line.Substring(4).Trim().Trim('"', '\'');
                if (!Path.IsPathRooted(dir)) return null;
                foreach (string folder in new[] { Path.Combine(dir, "Rejoin"), dir })
                {
                    if (File.Exists(Path.Combine(folder, "GTA5.exe"))) return folder;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
            return null;
        }
    }
}
