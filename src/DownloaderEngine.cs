using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace EasierTartube
{
    public class DownloadJob
    {
        public string Url { get; set; }
        public string FormatOption { get; set; }
        public string OutputDirectory { get; set; }
        public int RowIndex { get; set; }
    }

    public class ProgressUpdateEventArgs : EventArgs
    {
        public DownloadJob Job { get; set; }
        public double Percentage { get; set; }
        public string Speed { get; set; }
        public string ETA { get; set; }
        public string StatusText { get; set; }
        public string TotalSize { get; set; }
    }

    public class JobCompletedEventArgs : EventArgs
    {
        public DownloadJob Job { get; set; }
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
        public string OutputFile { get; set; }
        public string Title { get; set; }
    }

    public class DownloaderEngine
    {
        private static readonly Regex ProgressRegex = new Regex(@"\[download\]\s+(\d+(?:\.\d+)?)%\s+of\s+~?([^\s]+)\s+at\s+([^\s]+)\s+ETA\s+([^\s]+)", RegexOptions.Compiled);
        private static readonly Regex DestinationRegex = new Regex(@"\[(?:download|Merger|ExtractAudio)\]\s+Destination:\s+(.+)", RegexOptions.Compiled);
        private static readonly Regex AlreadyDownloadedRegex = new Regex(@"\[download\]\s+(.+)\s+has already been downloaded", RegexOptions.Compiled);

        public event EventHandler<ProgressUpdateEventArgs> ProgressChanged;
        public event EventHandler<JobCompletedEventArgs> JobCompleted;
        public event Action<string> LogMessageReceived;

        private Process _currentProcess;
        private readonly object _processLock = new object();
        private bool _isCancelled;

        public void Cancel()
        {
            _isCancelled = true;
            lock (_processLock)
            {
                if (_currentProcess != null && !_currentProcess.HasExited)
                {
                    try
                    {
                        _currentProcess.Kill();
                    }
                    catch { }
                }
            }
        }

        public async Task<bool> ExecuteJobAsync(DownloadJob job)
        {
            _isCancelled = false;
            string ytDlpPath = DependencyHelper.GetYtDlpPath();
            if (string.IsNullOrEmpty(ytDlpPath))
            {
                OnLog("ERROR: yt-dlp binary not found.");
                OnJobCompleted(job, false, "yt-dlp executable not found", null, null);
                return false;
            }

            string ffmpegDir = DependencyHelper.GetFfmpegDir();

            var arguments = new StringBuilder();
            arguments.Append("--newline ");
            arguments.Append("--ignore-errors ");
            arguments.Append("--no-mtime ");
            arguments.Append("--no-overwrites ");
            arguments.Append("--continue ");

            // Archive file to ensure already-downloaded videos are skipped instantly without re-downloading
            string archiveFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EasierTartube", "downloaded_archive.txt");
            arguments.AppendFormat("--download-archive \"{0}\" ", archiveFile);

            // Normalize base directory path
            string baseDir = job.OutputDirectory.TrimEnd('\\', '/');

            // If it's explicitly a playlist URL or channel, download whole playlist; otherwise don't force single video blocking
            bool isPlaylist = job.Url.IndexOf("playlist?list=", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             job.Url.IndexOf("/playlist", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             job.Url.IndexOf("/channel/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             job.Url.IndexOf("/videos", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isPlaylist)
            {
                arguments.Append("--yes-playlist ");
                // Form template using standard string concatenation to prevent Path.Combine CheckInvalidPathChars exception
                string outTemplate = baseDir + @"\%(playlist_title,playlist)s\%(playlist_index&{:02d} - |)s%(title)s [%(id)s].%(ext)s";
                arguments.AppendFormat("--output \"{0}\" ", outTemplate);
            }
            else
            {
                arguments.Append("--no-playlist ");
                string outTemplate = baseDir + @"\%(title)s [%(id)s].%(ext)s";
                arguments.AppendFormat("--output \"{0}\" ", outTemplate);
            }

            // FFmpeg location if known
            if (!string.IsNullOrEmpty(ffmpegDir))
            {
                arguments.AppendFormat("--ffmpeg-location \"{0}\" ", ffmpegDir);
            }

            // Apply format choices matching tartube / yt-dlp best practices
            // Premiere Pro & standard NLE compatibility: H.264 (avc1/h264) video + AAC/M4A audio in MP4 container
            switch (job.FormatOption)
            {
                case "Audio Only (MP3)":
                    arguments.Append("-x --audio-format mp3 --audio-quality 0 ");
                    break;
                case "Audio Only (M4A/AAC)":
                case "Audio Only (M4A)":
                    arguments.Append("-x --audio-format m4a ");
                    break;
                case "Audio Only (Best/WAV)":
                    arguments.Append("-x --audio-format wav ");
                    break;
                case "1080p (MP4 - Premiere/H.264)":
                case "1080p (MP4/Best)":
                    arguments.Append("-f \"bv*[vcodec^=avc1][height<=1080]+ba*[acodec^=mp4a]/bv*[height<=1080]+ba/b[height<=1080]/best\" --recode-video mp4 ");
                    break;
                case "720p (MP4 - Premiere/H.264)":
                case "720p (MP4/Best)":
                    arguments.Append("-f \"bv*[vcodec^=avc1][height<=720]+ba*[acodec^=mp4a]/bv*[height<=720]+ba/b[height<=720]/best\" --recode-video mp4 ");
                    break;
                case "480p (MP4 - Premiere/H.264)":
                case "480p (MP4/Best)":
                    arguments.Append("-f \"bv*[vcodec^=avc1][height<=480]+ba*[acodec^=mp4a]/bv*[height<=480]+ba/b[height<=480]/best\" --recode-video mp4 ");
                    break;
                case "Best Quality (Default / H.264 MP4)":
                case "Best Quality (Default)":
                default:
                    // Prefer H.264 + AAC first (no re-encoding needed), if unavailable fallback to best quality and recode to standard MP4 (H.264/AAC)
                    arguments.Append("-f \"bv*[vcodec^=avc1]+ba*[acodec^=mp4a]/bv*+ba/b\" --recode-video mp4 ");
                    break;
            }

            arguments.AppendFormat("\"{0}\"", job.Url);

            var startInfo = new ProcessStartInfo
            {
                FileName = ytDlpPath,
                Arguments = arguments.ToString(),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            // Inject bundled bin directory into PATH so yt-dlp can immediately find deno.exe, ffmpeg.exe, and ffprobe.exe
            string existingPath = startInfo.EnvironmentVariables["PATH"] ?? string.Empty;
            string appBin = DependencyHelper.AppBinDir;
            startInfo.EnvironmentVariables["PATH"] = appBin + ";" + existingPath;

            var errorLog = new StringBuilder();
            string lastDestination = null;
            string detectedTitle = null;

            OnLog(string.Format("Executing: yt-dlp {0}", arguments));

            bool success = false;

            await Task.Run(() =>
            {
                try
                {
                    using (var process = new Process { StartInfo = startInfo })
                    {
                        lock (_processLock)
                        {
                            _currentProcess = process;
                        }

                        process.OutputDataReceived += (s, e) =>
                        {
                            if (string.IsNullOrEmpty(e.Data)) return;

                            OnLog(e.Data);

                            var progressMatch = ProgressRegex.Match(e.Data);
                            if (progressMatch.Success)
                            {
                                double pct;
                                if (double.TryParse(progressMatch.Groups[1].Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out pct))
                                {
                                    string size = progressMatch.Groups[2].Value;
                                    string speed = progressMatch.Groups[3].Value;
                                    string eta = progressMatch.Groups[4].Value;

                                    OnProgressChanged(job, pct, speed, eta, string.Format("{0}% of {1} at {2} (ETA {3})", pct.ToString("0.0"), size, speed, eta), size);
                                }
                            }

                            var destMatch = DestinationRegex.Match(e.Data);
                            if (destMatch.Success)
                            {
                                lastDestination = destMatch.Groups[1].Value.Trim();
                                detectedTitle = Path.GetFileNameWithoutExtension(lastDestination);
                            }

                            var alreadyMatch = AlreadyDownloadedRegex.Match(e.Data);
                            if (alreadyMatch.Success)
                            {
                                lastDestination = alreadyMatch.Groups[1].Value.Trim();
                                detectedTitle = Path.GetFileNameWithoutExtension(lastDestination);
                                OnProgressChanged(job, 100.0, "Done", "00:00", "Already downloaded", "");
                            }
                        };

                        process.ErrorDataReceived += (s, e) =>
                        {
                            if (string.IsNullOrEmpty(e.Data)) return;
                            OnLog("[ERROR] " + e.Data);
                            errorLog.AppendLine(e.Data);
                        };

                        process.Start();
                        process.BeginOutputReadLine();
                        process.BeginErrorReadLine();

                        process.WaitForExit();

                        success = (process.ExitCode == 0) && !_isCancelled;
                    }
                }
                catch (Exception ex)
                {
                    errorLog.AppendLine(ex.Message);
                    success = false;
                }
                finally
                {
                    lock (_processLock)
                    {
                        _currentProcess = null;
                    }
                }
            });

            string finalError = _isCancelled ? "Cancelled by user" : errorLog.ToString().Trim();
            OnJobCompleted(job, success, finalError, lastDestination, detectedTitle);
            return success;
        }

        private void OnProgressChanged(DownloadJob job, double pct, string speed, string eta, string statusText, string totalSize)
        {
            if (ProgressChanged != null)
            {
                ProgressChanged(this, new ProgressUpdateEventArgs
                {
                    Job = job,
                    Percentage = pct,
                    Speed = speed,
                    ETA = eta,
                    StatusText = statusText,
                    TotalSize = totalSize
                });
            }
        }

        private void OnJobCompleted(DownloadJob job, bool success, string error, string dest, string title)
        {
            if (JobCompleted != null)
            {
                JobCompleted(this, new JobCompletedEventArgs
                {
                    Job = job,
                    Success = success,
                    ErrorMessage = error,
                    OutputFile = dest,
                    Title = title
                });
            }
        }

        private void OnLog(string msg)
        {
            if (LogMessageReceived != null)
            {
                LogMessageReceived(string.Format("[{0:HH:mm:ss}] {1}", DateTime.Now, msg));
            }
        }
    }
}
