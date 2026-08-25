using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;

namespace EasierTartube
{
    public static class DependencyHelper
    {
        private const string YtDlpDownloadUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";

        public static string AppBinDir
        {
            get
            {
                string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bin");
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                return dir;
            }
        }

        public static string GetYtDlpPath()
        {
            // 1. Check local bin directory
            string localPath = Path.Combine(AppBinDir, "yt-dlp.exe");
            if (File.Exists(localPath))
            {
                return localPath;
            }

            // 2. Check current base directory
            string baseDirYtDlp = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "yt-dlp.exe");
            if (File.Exists(baseDirYtDlp))
            {
                return baseDirYtDlp;
            }

            // 3. Check workspace yt-dlp binary if present
            string workspaceBin = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "yt-dlp", "yt-dlp.exe");
            if (File.Exists(workspaceBin))
            {
                return Path.GetFullPath(workspaceBin);
            }

            // 4. Check system PATH
            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            string[] paths = pathEnv.Split(';');
            foreach (string path in paths)
            {
                if (string.IsNullOrWhiteSpace(path)) continue;
                try
                {
                    string candidate = Path.Combine(path.Trim(), "yt-dlp.exe");
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
                catch { }
            }

            return null;
        }

        public static string GetFfmpegDir()
        {
            string localBin = AppBinDir;
            if (File.Exists(Path.Combine(localBin, "ffmpeg.exe")))
            {
                return localBin;
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (File.Exists(Path.Combine(baseDir, "ffmpeg.exe")))
            {
                return baseDir;
            }

            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            string[] paths = pathEnv.Split(';');
            foreach (string path in paths)
            {
                if (string.IsNullOrWhiteSpace(path)) continue;
                try
                {
                    string candidate = Path.Combine(path.Trim(), "ffmpeg.exe");
                    if (File.Exists(candidate))
                    {
                        return Path.GetDirectoryName(candidate);
                    }
                }
                catch { }
            }

            return null;
        }

        public static bool IsYtDlpAvailable()
        {
            return !string.IsNullOrEmpty(GetYtDlpPath());
        }

        public static async Task<bool> DownloadYtDlpAsync(Action<int, string> progressCallback)
        {
            string targetPath = Path.Combine(AppBinDir, "yt-dlp.exe");
            string tempPath = targetPath + ".tmp";

            try
            {
                // Force TLS 1.2 / TLS 1.3
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288 | SecurityProtocolType.Tls12;

                using (var client = new WebClient())
                {
                    client.Headers.Add("User-Agent", "EasierTartube-Downloader/1.0");

                    client.DownloadProgressChanged += (sender, e) =>
                    {
                        if (progressCallback != null)
                        {
                            progressCallback(e.ProgressPercentage, string.Format("Downloading yt-dlp: {0}% ({1:0.0}MB / {2:0.0}MB)", 
                                e.ProgressPercentage, 
                                e.BytesReceived / 1048576.0, 
                                e.TotalBytesToReceive / 1048576.0));
                        }
                    };

                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }

                    await client.DownloadFileTaskAsync(new Uri(YtDlpDownloadUrl), tempPath);

                    if (File.Exists(targetPath))
                    {
                        File.Delete(targetPath);
                    }

                    File.Move(tempPath, targetPath);
                    return true;
                }
            }
            catch (Exception ex)
            {
                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { }
                }
                if (progressCallback != null)
                {
                    progressCallback(0, "Download failed: " + ex.Message);
                }
                return false;
            }
        }
    }
}
