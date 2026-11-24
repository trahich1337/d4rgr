using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using CodeWalker.GameFiles;

internal static class AssembleRejoinRedux
{
    private static void Main(string[] args)
    {
        if (args.Length < 2 || args.Length > 3)
            throw new ArgumentException("Usage: AssembleRejoinRedux STAGING_DIRECTORY OUTPUT_RPF [WEATHER_DIRECTORY]");
        string assets = Path.GetFullPath(args[0]);
        string output = Path.GetFullPath(args[1]);
        bool hasWeather = args.Length == 3;
        var inputs = File.ReadLines(Path.Combine(assets, "assets.tsv")).Skip(1)
            .Select(line => line.Split('\t'))
            .Select(row => Tuple.Create(Path.Combine(assets, row[0]), row[1])).ToList();
        if (inputs.Count == 0) throw new InvalidDataException("No texture replacements");
        if (hasWeather)
        {
            string weather = Path.GetFullPath(args[2]);
            inputs.AddRange(Directory.EnumerateFiles(weather, "w_*.xml").Select(path =>
                Tuple.Create(path, @"update\update.rpf\common\data\timecycle\" + Path.GetFileName(path))));
        }
        inputs = inputs.OrderBy(entry => entry.Item2, StringComparer.Ordinal).ToList();

        var content = new XElement("content");
        var package = new XDocument(new XDeclaration("1.0", "UTF-8", null),
            new XElement("package", new XAttribute("version", "2.1"),
                new XAttribute("id", hasWeather ? "{3E7B0230-D908-4146-896B-A38AF088B139}" :
                    "{7F96380A-DE6D-44C5-A6BA-F6CFB75FB310}"),
                new XAttribute("target", "Five"),
                new XElement("metadata", new XElement("name", hasWeather ? "Texture Lite Color" : "Texture Lite"),
                    new XElement("version", new XElement("major", hasWeather ? 3 : 2), new XElement("minor", 0)),
                    new XElement("author", new XElement("displayName", "Texture Lite"))),
                content));

        var rpf = RpfFile.CreateNew(Path.GetDirectoryName(output), Path.GetFileName(output), RpfEncryption.OPEN);
        var expected = new Dictionary<string, string>(StringComparer.Ordinal);
        var directories = new Dictionary<string, RpfDirectoryEntry>(StringComparer.Ordinal);
        foreach (var entry in inputs)
        {
            string[] path = entry.Item2.Split('\\');
            string source = string.Join("/", path.Select(segment => segment.EndsWith(".rpf", StringComparison.Ordinal)
                ? segment.Substring(0, segment.Length - 4) + "_rpf" : segment));
            string input = entry.Item1;
            expected.Add(source, input);

            XElement target = content;
            int start = 0;
            for (int i = 0; i < path.Length - 1; i++)
            {
                if (!path[i].EndsWith(".rpf", StringComparison.Ordinal)) continue;
                string name = string.Join("\\", path.Skip(start).Take(i + 1 - start));
                var archive = target.Elements("archive").FirstOrDefault(element => (string)element.Attribute("path") == name);
                if (archive == null)
                {
                    archive = new XElement("archive", new XAttribute("path", name),
                        new XAttribute("createIfNotExist", "False"), new XAttribute("type", "RPF7"));
                    target.Add(archive);
                }
                target = archive;
                start = i + 1;
            }
            target.Add(new XElement("add", new XAttribute("source", source), string.Join("/", path.Skip(start))));

            string[] internalPath = ("content/" + source).Split('/');
            string key = "";
            var directory = rpf.Root;
            foreach (string segment in internalPath.Take(internalPath.Length - 1))
            {
                key += "/" + segment;
                RpfDirectoryEntry child;
                if (!directories.TryGetValue(key, out child))
                {
                    child = RpfFile.CreateDirectory(directory, segment);
                    directories.Add(key, child);
                }
                directory = child;
            }
            RpfFile.CreateFile(directory, internalPath.Last(), File.ReadAllBytes(input), false);
        }

        using (var xml = new MemoryStream())
        {
            package.Save(xml);
            RpfFile.CreateFile(rpf.Root, "assembly.xml", xml.ToArray(), false);
        }
        Verify(output, inputs.Select(entry => entry.Item2), expected);
    }

    private static void Verify(string output, IEnumerable<string> originalPaths, Dictionary<string, string> expected)
    {
        var rpf = new RpfFile(output, Path.GetFileName(output));
        rpf.ScanStructure(null, null);
        if (rpf.LastException != null) throw rpf.LastException;
        var files = rpf.AllEntries.OfType<RpfFileEntry>()
            .ToDictionary(entry => entry.Path.Substring(rpf.Path.Length + 1).Replace('\\', '/'), StringComparer.Ordinal);
        XElement read = XDocument.Load(new MemoryStream(rpf.ExtractFile(files["assembly.xml"]))).Root;
        var rows = read.Element("content").Descendants("add").ToList();
        if ((string)read.Attribute("version") != "2.1" || (string)read.Attribute("target") != "Five" ||
            rows.Count != expected.Count || files.Count != expected.Count + 1)
            throw new InvalidDataException("Invalid package inventory");
        var checkedPaths = new List<string>();
        int textures = 0, weather = 0;
        foreach (var row in rows)
        {
            string target = string.Join("\\", row.Ancestors("archive").Reverse().Select(archive => (string)archive.Attribute("path"))) +
                "\\" + row.Value.Replace('/', '\\');
            checkedPaths.Add(target);
            string from = (string)row.Attribute("source");
            if (from.EndsWith(".xml", StringComparison.Ordinal))
            {
                var stored = rpf.ExtractFile(files["content/" + from]);
                if (stored == null || !stored.SequenceEqual(File.ReadAllBytes(expected[from])) ||
                    XDocument.Load(new MemoryStream(stored)).Root.Name != "timecycle_keyframe_data")
                    throw new InvalidDataException("Weather data differs at " + from);
                weather++;
                continue;
            }
            textures++;
            var copy = new YtdFile();
            copy.Load(File.ReadAllBytes(expected[from]));
            var loaded = RpfFile.GetFile<YtdFile>(files["content/" + from]);
            var left = copy.TextureDict.Textures.data_items;
            var right = loaded.TextureDict.Textures.data_items;
            if (left.Length != right.Length ||
                !copy.TextureDict.TextureNameHashes.data_items.SequenceEqual(loaded.TextureDict.TextureNameHashes.data_items))
                throw new InvalidDataException("Texture list differs at " + from);
            for (int i = 0; i < left.Length; i++)
            {
                if (left[i].Name != right[i].Name || left[i].Width != right[i].Width || left[i].Height != right[i].Height ||
                    left[i].Format != right[i].Format || left[i].Levels != right[i].Levels ||
                    !left[i].Data.FullData.SequenceEqual(right[i].Data.FullData))
                    throw new InvalidDataException("Texture data differs at " + from);
            }
        }
        if (!checkedPaths.OrderBy(path => path, StringComparer.Ordinal).SequenceEqual(originalPaths))
            throw new InvalidDataException("Package must resolve to the original game texture paths");
        Console.WriteLine("{0} texture dictionaries and {1} weather profiles verified through assembly.xml.", textures, weather);
    }
}
