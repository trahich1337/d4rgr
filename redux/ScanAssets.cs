using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using CodeWalker.GameFiles;

internal static class ScanAssets
{
    internal static IEnumerable<RpfFile> Walk(RpfFile archive)
    {
        yield return archive;
        if (archive.Children != null)
            foreach (var child in archive.Children)
                foreach (var nested in Walk(child))
                    yield return nested;
    }

    internal static IEnumerable<RpfResourceFileEntry> Read(string root, IEnumerable<string> relativeArchives)
    {
        foreach (string name in relativeArchives)
        {
            var rpf = new RpfFile(Path.Combine(root, name), name);
            rpf.ScanStructure(null, null);
            if (rpf.LastException != null) throw new InvalidDataException("Cannot open " + name, rpf.LastException);
            foreach (RpfFile archive in Walk(rpf))
                if (archive.AllEntries != null)
                    foreach (var entry in archive.AllEntries.OfType<RpfResourceFileEntry>())
                        if (entry.NameLower.EndsWith(".ytd", StringComparison.Ordinal))
                            yield return entry;
        }
    }

    private static void Main(string[] args)
    {
        GTA5Keys.LoadFromPath(args[0], null);
        string[] archives = Directory.EnumerateFiles(args[0], "x64?.rpf").Select(Path.GetFileName).ToArray();
        foreach (var entry in Read(args[0], archives))
            Console.WriteLine("{0}\t{1}\t{2}", entry.Path, entry.File.NameLower, entry.FileSize);
    }
}
