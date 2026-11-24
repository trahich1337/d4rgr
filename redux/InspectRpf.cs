using System;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using CodeWalker.GameFiles;

internal static class InspectRpf
{
    private static void Main(string[] args)
    {
        var archive = new RpfFile(args[0], Path.GetFileName(args[0]));
        if (args.Length > 1 && args[1] != "manifest" && args[1] != "hashes")
            GTA5Keys.LoadFromPath(args[1], null);
        archive.ScanStructure(null, null);
        if (archive.LastException != null) throw archive.LastException;
        if (args.Length > 1 && args[1] == "manifest")
        {
            var manifest = archive.AllEntries.OfType<RpfBinaryFileEntry>().Single(entry => entry.NameLower == "assembly.xml");
            using (var output = Console.OpenStandardOutput())
            {
                byte[] xml = archive.ExtractFile(manifest);
                output.Write(xml, 0, xml.Length);
            }
            return;
        }
        if (args.Length > 1 && args[1] == "hashes")
        {
            using (var hash = SHA256.Create())
            {
                foreach (var entry in archive.AllEntries.OfType<RpfResourceFileEntry>()
                             .Where(entry => entry.NameLower.EndsWith(".ytd", StringComparison.Ordinal))
                             .OrderBy(entry => entry.Path, StringComparer.Ordinal))
                {
                    string path = entry.Path.Substring(archive.Path.Length + 1);
                    string payload = BitConverter.ToString(hash.ComputeHash(archive.ExtractFile(entry)));
                    Console.WriteLine(path + "\t" + entry.SystemFlags + "\t" + entry.GraphicsFlags + "\t" + payload);
                }
            }
            return;
        }
        foreach (var sub in ScanAssets.Walk(archive))
        {
            Console.WriteLine("RPF " + sub.Path + " " + sub.Encryption + " count " + sub.EntryCount);
            foreach (RpfEntry entry in sub.AllEntries.Where(e => e is RpfFileEntry))
                Console.WriteLine(entry.Path + "\t" + entry.GetType().Name);
        }
    }
}
