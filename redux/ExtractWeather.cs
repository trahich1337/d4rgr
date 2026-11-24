using System;
using System.IO;
using System.Linq;
using CodeWalker.GameFiles;

internal static class ExtractWeather
{
    private const string Timecycle = @"\common\data\timecycle\";

    private static void Main(string[] args)
    {
        GTA5Keys.LoadFromPath(args[0], null);
        Directory.CreateDirectory(args[2]);
        foreach (string path in Directory.EnumerateFiles(args[1], "update+update*.rpf_*"))
        {
            string name = Path.GetFileName(path).Split('+').Last().Split('_').First();
            string relative = @"update\" + name;
            var rpf = new RpfFile(path, relative) { Name = name, NameLower = name.ToLowerInvariant() };
            rpf.ScanStructure(null, null);
            if (rpf.LastException != null) throw rpf.LastException;
            var weather = rpf.AllEntries.OfType<RpfBinaryFileEntry>().Where(entry =>
                entry.Path.StartsWith(relative + Timecycle + "w_", StringComparison.OrdinalIgnoreCase) &&
                entry.NameLower.EndsWith(".xml", StringComparison.Ordinal)).ToList();
            Console.WriteLine("{0}: {1} weather profiles", name, weather.Count);
            if (weather.Count == 0) continue;
            string folder = Path.Combine(args[2], name);
            Directory.CreateDirectory(folder);
            foreach (var entry in weather)
            {
                byte[] data = rpf.ExtractFile(entry);
                if (data == null) throw new InvalidDataException("Could not read " + entry.Path);
                File.WriteAllBytes(Path.Combine(folder, entry.NameLower), data);
            }
        }
    }
}
