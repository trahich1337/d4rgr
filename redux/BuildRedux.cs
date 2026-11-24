using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using CodeWalker.GameFiles;

internal static class BuildRedux
{
    private static readonly Regex SharedMaterials = new Regex(
        @"(?:road(?:s|north|south)?|city(?:east|west|north|south)rd|venicebeachrd|koreatownrd|grdairportterrain|global(?:canyon|desert)terrain|silverlaketerrain|(?:ch[1-3])land[^.]*|vbriverbed)\.ytd$");
    private static readonly Regex DowntownMaterials = new Regex(
        @"^(?:dt1_(?:rd1_1|\d{2}_(?:bld|build|grnd)[\dx]*)|fwy_\d{2}_road)\.ytd$");
    private static readonly Regex ProtectedMaterial = new Regex(
        @"(?:^|_)(?:decal|emissive|font|hud|icon|light|logo|numplate|minimap|sign|signs|text|ui)(?:_|$)");

    private static void Main(string[] args)
    {
        if (args.Length != 2) throw new ArgumentException("Usage: BuildRedux GAME_DIRECTORY STAGING_DIRECTORY");
        string source = Path.GetFullPath(args[0]);
        string staging = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(staging);
        GTA5Keys.LoadFromPath(source, null);
        var entries = ScanAssets.Read(source, new[] { "x64g.rpf", "x64i.rpf" })
            .Where(Selected).OrderBy(entry => entry.Path, StringComparer.Ordinal).ToList();
        int files = 0, textures = 0;
        long bytesSaved = 0;
        using (var manifest = new StreamWriter(Path.Combine(staging, "assets.tsv")))
        using (var detail = new StreamWriter(Path.Combine(staging, "texture-changes.tsv")))
        {
            manifest.WriteLine("asset\tarchivePath\ttextures\tbytesSaved\tbeforeYtdBytes\tafterYtdBytes");
            detail.WriteLine("archivePath\ttexture\tformat\tbefore\tafter\tbeforeMips\tafterMips\tbytesSaved");
            foreach (var entry in entries)
            {
                var ytd = RpfFile.GetFile<YtdFile>(entry);
                if (ytd == null || ytd.TextureDict == null || ytd.TextureDict.Textures == null)
                    throw new InvalidDataException("Cannot load " + entry.Path);
                var sourceTextures = ytd.TextureDict.Textures.data_items;
                if (sourceTextures == null) continue;

                int fileTextures = 0;
                long fileBytesSaved = 0;
                var names = ytd.TextureDict.TextureNameHashes.data_items.Select(value => value).ToArray();
                foreach (Texture tex in sourceTextures)
                {
                    int width = tex.Width, height = tex.Height, levels = tex.Levels;
                    int delta = Reduce(tex);
                    if (delta == 0) continue;
                    fileTextures++;
                    fileBytesSaved += delta;
                    detail.WriteLine("{0}\t{1}\t{2}\t{3}x{4}\t{5}x{6}\t{7}\t{8}\t{9}", entry.Path,
                        tex.Name, tex.Format, width, height, tex.Width, tex.Height, levels, tex.Levels, delta);
                }
                if (fileTextures == 0) continue;

                byte[] output = ytd.Save();
                Verify(output, sourceTextures, names);
                string name = "surface-" + (++files).ToString("D3") + ".ytd";
                File.WriteAllBytes(Path.Combine(staging, name), output);
                manifest.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}\t{5}", name, entry.Path,
                    fileTextures, fileBytesSaved, entry.FileSize, output.Length);
                textures += fileTextures;
                bytesSaved += fileBytesSaved;
            }
        }
        if (files == 0) throw new InvalidDataException("No texture dictionaries were modified.");
        Console.WriteLine("{0} dictionaries, {1} textures, {2} fewer bytes in mip chains", files, textures, bytesSaved);
    }

    private static bool Selected(RpfResourceFileEntry entry)
    {
        string path = entry.Path;
        if (path.StartsWith(@"x64g.rpf\levels\gta5\generic\gtxd.rpf\", StringComparison.Ordinal))
            return SharedMaterials.IsMatch(entry.NameLower);
        return path.StartsWith(@"x64i.rpf\levels\gta5\_citye\downtown_01\", StringComparison.Ordinal) &&
            DowntownMaterials.IsMatch(entry.NameLower);
    }

    private static bool PowerOfTwo(int value)
    {
        return value > 0 && (value & (value - 1)) == 0;
    }

    private static int Reduce(Texture tex)
    {
        if (tex == null || tex.Depth != 1 || tex.Levels < 3 || tex.Data == null || tex.Data.FullData == null)
            return 0;
        if (tex.Name == null || ProtectedMaterial.IsMatch(tex.Name.ToLowerInvariant())) return 0;
        int width = tex.Width, height = tex.Height, stride = tex.Stride;
        if (Math.Max(width, height) < 512 || Math.Min(width, height) < 128 ||
            !PowerOfTwo(width) || !PowerOfTwo(height) || (stride & 1) != 0) return 0;

        int blockBytes;
        switch (tex.Format.ToString())
        {
            case "D3DFMT_DXT1":
            case "D3DFMT_ATI1": blockBytes = 8; break;
            case "D3DFMT_DXT3":
            case "D3DFMT_DXT5":
            case "D3DFMT_ATI2": blockBytes = 16; break;
            default: return 0;
        }
        if (stride != width * blockBytes / 16) return 0;

        int top = stride * height;
        int total = 0, level = top;
        for (int i = 0; i < tex.Levels; i++)
        {
            total += level;
            level /= 4;
        }
        if (tex.Data.FullData.Length != total || total <= top) return 0;

        var smaller = new byte[total - top];
        Buffer.BlockCopy(tex.Data.FullData, top, smaller, 0, smaller.Length);
        tex.Width /= 2;
        tex.Height /= 2;
        tex.Stride /= 2;
        tex.Levels--;
        tex.Data = new TextureData { FullData = smaller };
        return top;
    }

    private static void Verify(byte[] bytes, Texture[] expected, uint[] hashes)
    {
        var ytd = new YtdFile();
        ytd.Load(bytes);
        var textures = ytd.TextureDict.Textures.data_items;
        if (textures.Length != expected.Length ||
            !hashes.SequenceEqual(ytd.TextureDict.TextureNameHashes.data_items))
            throw new InvalidDataException("Saved dictionary has different inventory or hashes");
        for (int slot = 0; slot < expected.Length; slot++)
        {
            var left = expected[slot];
            var right = textures[slot];
            if (left.Name != right.Name || left.Format != right.Format || left.Width != right.Width ||
                left.Height != right.Height || left.Depth != right.Depth || left.Stride != right.Stride ||
                left.Levels != right.Levels || !left.Data.FullData.SequenceEqual(right.Data.FullData))
                throw new InvalidDataException("Cannot round-trip texture " + left.Name);
        }
    }
}
