using System;
using System.IO;

namespace RejoinFps
{
    internal static class ReduxPackage
    {
        internal const string FileName = "texture-lite-color-v3.rpf";

        internal static string Export(string parent)
        {
            string target = Path.Combine(parent, FileName);
            string stage = Path.Combine(parent, ".texture-lite-" + Guid.NewGuid().ToString("N") + ".tmp");
            if (File.Exists(target))
                throw new IOException("Файл «" + FileName + "» уже существует. Выбери другое место.");

            using (Stream payload = typeof(ReduxPackage).Assembly.GetManifestResourceStream(FileName))
            {
                if (payload == null || payload.Length < 512)
                    throw new IOException("В этой сборке отсутствует архив редукса.");
                try
                {
                    using (Stream file = File.Open(stage, FileMode.CreateNew)) payload.CopyTo(file);
                    File.Move(stage, target);
                }
                finally
                {
                    if (File.Exists(stage)) File.Delete(stage);
                }
            }
            return target;
        }
    }
}
