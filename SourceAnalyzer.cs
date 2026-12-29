using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace IcsDesktopSetup
{
    public sealed class SourceAppInfo
    {
        public string Folder { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Version { get; set; } = string.Empty;

        public string ExecutablePath { get; set; } = string.Empty;

        public int FileCount { get; set; }

        public long TotalBytes { get; set; }

        public int ComponentCount { get; set; }

        public string SuggestedTarget { get; set; } = string.Empty;

        public string SizeText
        {
            get
            {
                double megabytes = TotalBytes / (1024d * 1024d);
                return megabytes >= 1
                    ? string.Format("{0:0.#} ميجا", megabytes)
                    : string.Format("{0:0} كيلو", TotalBytes / 1024d);
            }
        }

        public string Summary =>
            string.Format("اتلقى: {0} — الإصدار {1} — {2} ملف · {3}", Name, Version, FileCount, SizeText);
    }

    public static class SourceAnalyzer
    {
        public static SourceAppInfo Analyze(string folder)
        {
            if (!Directory.Exists(folder))
            {
                throw new DirectoryNotFoundException(folder);
            }

            string[] files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);
            long totalBytes = 0;
            foreach (string file in files)
            {
                try
                {
                    totalBytes += new FileInfo(file).Length;
                }
                catch (Exception)
                {
                    // A file we cannot read still counts as present.
                }
            }

            string? executable = files
                .Where(path => path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(path =>
                {
                    try
                    {
                        return new FileInfo(path).Length;
                    }
                    catch (Exception)
                    {
                        return 0L;
                    }
                })
                .FirstOrDefault();

            SourceAppInfo info = new SourceAppInfo
            {
                Folder = folder,
                FileCount = files.Length,
                TotalBytes = totalBytes,
                ExecutablePath = executable ?? string.Empty,
                ComponentCount = files.Count(path =>
                    path.EndsWith(".ocx", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            };

            string folderName = new DirectoryInfo(folder).Name;
            info.Name = folderName;
            info.Version = "1.0";

            if (!string.IsNullOrEmpty(executable))
            {
                try
                {
                    FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(executable);
                    string? productName = versionInfo.ProductName;
                    if (!string.IsNullOrWhiteSpace(productName) &&
                        !productName!.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase))
                    {
                        info.Name = productName!;
                    }
                    else
                    {
                        info.Name = Path.GetFileNameWithoutExtension(executable);
                    }

                    string? version = versionInfo.FileVersion ?? versionInfo.ProductVersion;
                    if (!string.IsNullOrWhiteSpace(version))
                    {
                        info.Version = version!;
                    }
                }
                catch (Exception)
                {
                    info.Name = Path.GetFileNameWithoutExtension(executable);
                }
            }

            string safeName = Sanitize(info.Name);
            info.SuggestedTarget = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "ICS",
                safeName);

            return info;
        }

        private static string Sanitize(string name)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string cleaned = new string(name.Where(character => !invalid.Contains(character)).ToArray()).Trim();
            return string.IsNullOrWhiteSpace(cleaned) ? "ICS App" : cleaned;
        }
    }
}
