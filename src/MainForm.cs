using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace EasierTartube
{
    public class MainForm : Form
    {
        private TabControl _tabControl;
        private TabPage _tabMain;
        private TabPage _tabHistory;
        private TabPage _tabLogs;

        // Main Tab Controls
        private Panel _urlContainerPanel;
        private Button _btnAddUrl;
        private Button _btnRemoveUrl;
        private Button _btnPasteUrls;
        private Button _btnClearUrls;
        private TextBox _txtTargetFolder;
        private Button _btnBrowseFolder;
        private Button _btnStart;
        private Button _btnCancel;
        private Label _lblOverallStatus;
        private ProgressBar _overallProgressBar;
        private Label _lblDependencyWarning;
        private Button _btnFixDependency;

        // History Tab Controls
        private ListView _listHistory;
        private Button _btnRefreshHistory;
        private Button _btnClearHistory;
        private Button _btnOpenSelectedFolder;

        // Logs Tab Controls
        private TextBox _txtLogs;
        private Button _btnClearLogs;
        private Button _btnCopyLogs;

        private readonly List<UrlRowControl> _urlRows = new List<UrlRowControl>();
        private readonly DownloaderEngine _engine = new DownloaderEngine();
        private bool _isDownloading = false;

        public MainForm()
        {
            InitializeComponent();
            CheckDependencies();
            LoadHistoryData();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();

            this.Text = "Easier Tartube";
            this.Size = new Size(820, 640);
            this.MinimumSize = new Size(680, 480);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            _tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25F)
            };

            _tabMain = new TabPage("Download");
            _tabHistory = new TabPage("History");
            _tabLogs = new TabPage("Logs / Output");

            InitializeMainTab();
            InitializeHistoryTab();
            InitializeLogsTab();

            _tabControl.TabPages.Add(_tabMain);
            _tabControl.TabPages.Add(_tabHistory);
            _tabControl.TabPages.Add(_tabLogs);

            this.Controls.Add(_tabControl);

            // Hook engine events
            _engine.ProgressChanged += Engine_ProgressChanged;
            _engine.JobCompleted += Engine_JobCompleted;
            _engine.LogMessageReceived += Engine_LogMessageReceived;

            this.ResumeLayout(false);
        }

        private void InitializeMainTab()
        {
            var pnlTopNotice = new Panel
            {
                Dock = DockStyle.Top,
                Height = 34,
                BackColor = Color.FromArgb(254, 243, 199),
                Visible = false
            };

            _lblDependencyWarning = new Label
            {
                Text = "yt-dlp is not installed. Click to download standalone binary directly.",
                ForeColor = Color.FromArgb(146, 64, 14),
                Dock = DockStyle.Left,
                AutoSize = false,
                Width = 520,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0)
            };

            _btnFixDependency = new Button
            {
                Text = "Download yt-dlp Now",
                Width = 160,
                Height = 26,
                Top = 4,
                RightToLeft = RightToLeft.No,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Left = 540,
                BackColor = Color.White,
                FlatStyle = FlatStyle.System
            };
            _btnFixDependency.Click += async (s, e) => await DownloadYtDlpBinaryAsync();

            pnlTopNotice.Controls.Add(_btnFixDependency);
            pnlTopNotice.Controls.Add(_lblDependencyWarning);

            // Scrollable URL Rows area
            _urlContainerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(6)
            };

            // Buttons panel directly below URL list (+ / - / Start / Paste / Clear)
            var pnlUrlButtons = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 44,
                Padding = new Padding(6, 6, 6, 6)
            };

            _btnAddUrl = new Button
            {
                Text = "+",
                Width = 40,
                Height = 30,
                Left = 8,
                Top = 6,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            };
            _btnAddUrl.Click += (s, e) => AddUrlRow();

            _btnRemoveUrl = new Button
            {
                Text = "-",
                Width = 40,
                Height = 30,
                Left = 52,
                Top = 6,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            };
            _btnRemoveUrl.Click += (s, e) => RemoveUrlRow();

            _btnPasteUrls = new Button
            {
                Text = "Paste Multi-line",
                Width = 110,
                Height = 30,
                Left = 98,
                Top = 6
            };
            _btnPasteUrls.Click += (s, e) => PasteMultiLineUrls();

            _btnClearUrls = new Button
            {
                Text = "Clear Empty",
                Width = 95,
                Height = 30,
                Left = 212,
                Top = 6
            };
            _btnClearUrls.Click += (s, e) => ClearEmptyRows();

            _btnStart = new Button
            {
                Text = "Start Download",
                Width = 160,
                Height = 32,
                Top = 5,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.System
            };
            _btnStart.Left = pnlUrlButtons.ClientSize.Width - _btnStart.Width - 8;
            _btnStart.Click += async (s, e) => await StartDownloadsAsync();

            _btnCancel = new Button
            {
                Text = "Cancel",
                Width = 160,
                Height = 32,
                Top = 5,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Visible = false
            };
            _btnCancel.Left = pnlUrlButtons.ClientSize.Width - _btnCancel.Width - 8;
            _btnCancel.Click += (s, e) =>
            {
                _engine.Cancel();
                _lblOverallStatus.Text = "Cancelling...";
            };

            pnlUrlButtons.Resize += (s, e) =>
            {
                _btnStart.Left = pnlUrlButtons.ClientSize.Width - _btnStart.Width - 8;
                _btnCancel.Left = pnlUrlButtons.ClientSize.Width - _btnCancel.Width - 8;
            };

            pnlUrlButtons.Controls.Add(_btnAddUrl);
            pnlUrlButtons.Controls.Add(_btnRemoveUrl);
            pnlUrlButtons.Controls.Add(_btnPasteUrls);
            pnlUrlButtons.Controls.Add(_btnClearUrls);
            pnlUrlButtons.Controls.Add(_btnStart);
            pnlUrlButtons.Controls.Add(_btnCancel);

            // Bottom folder & overall progress bar panel
            var pnlBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 82,
                Padding = new Padding(10, 6, 10, 6),
                BackColor = SystemColors.Control
            };

            var lblFolder = new Label
            {
                Text = "Save to Folder:",
                Left = 10,
                Top = 11,
                Width = 95,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular)
            };

            string defaultDownloadDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (!Directory.Exists(defaultDownloadDir))
            {
                defaultDownloadDir = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
            }

            _txtTargetFolder = new TextBox
            {
                Text = defaultDownloadDir,
                Left = 110,
                Top = 8,
                Width = 560,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _btnBrowseFolder = new Button
            {
                Text = "📁 Select...",
                Width = 90,
                Height = 26,
                Top = 7,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 9F)
            };
            _btnBrowseFolder.Click += (s, e) =>
            {
                string selected = ShowModernFolderPicker(_txtTargetFolder.Text);
                if (!string.IsNullOrEmpty(selected))
                {
                    _txtTargetFolder.Text = selected;
                }
            };

            var btnOpenFolder = new Button
            {
                Text = "Open Folder",
                Width = 95,
                Height = 26,
                Top = 7,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 9F)
            };
            btnOpenFolder.Click += (s, e) =>
            {
                string path = _txtTargetFolder.Text.Trim();
                if (!Directory.Exists(path))
                {
                    try
                    {
                        Directory.CreateDirectory(path);
                    }
                    catch { }
                }
                if (Directory.Exists(path))
                {
                    System.Diagnostics.Process.Start("explorer.exe", path);
                }
                else
                {
                    MessageBox.Show("Folder does not exist and could not be created.", "Folder Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            _overallProgressBar = new ProgressBar
            {
                Left = 10,
                Top = 38,
                Height = 16,
                Minimum = 0,
                Maximum = 100,
                Value = 0
            };

            _lblOverallStatus = new Label
            {
                Left = 10,
                Top = 57,
                Height = 20,
                Text = "Ready to download",
                ForeColor = SystemColors.ControlDarkDark
            };

            Action updateFolderControlsLayout = () =>
            {
                int rightMargin = 10;
                btnOpenFolder.Left = pnlBottom.ClientSize.Width - btnOpenFolder.Width - rightMargin;
                _btnBrowseFolder.Left = btnOpenFolder.Left - _btnBrowseFolder.Width - 6;
                _txtTargetFolder.Width = _btnBrowseFolder.Left - _txtTargetFolder.Left - 8;

                _overallProgressBar.Width = pnlBottom.ClientSize.Width - 20;
                _lblOverallStatus.Width = pnlBottom.ClientSize.Width - 20;
            };

            pnlBottom.Resize += (s, e) => updateFolderControlsLayout();
            updateFolderControlsLayout();

            pnlBottom.Controls.Add(lblFolder);
            pnlBottom.Controls.Add(_txtTargetFolder);
            pnlBottom.Controls.Add(_btnBrowseFolder);
            pnlBottom.Controls.Add(btnOpenFolder);
            pnlBottom.Controls.Add(_overallProgressBar);
            pnlBottom.Controls.Add(_lblOverallStatus);

            // Add panels in proper WinForms z-order
            _tabMain.Controls.Add(_urlContainerPanel);
            _tabMain.Controls.Add(pnlUrlButtons);
            _tabMain.Controls.Add(pnlBottom);
            _tabMain.Controls.Add(pnlTopNotice);

            pnlBottom.BringToFront();
            pnlUrlButtons.BringToFront();
            pnlTopNotice.BringToFront();
            _urlContainerPanel.BringToFront();

            // Add default initial row
            AddUrlRow();
        }

        private void InitializeHistoryTab()
        {
            var pnlTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(8, 6, 8, 6)
            };

            _btnRefreshHistory = new Button
            {
                Text = "Refresh",
                Width = 80,
                Height = 28,
                Left = 8,
                Top = 6
            };
            _btnRefreshHistory.Click += (s, e) => LoadHistoryData();

            _btnOpenSelectedFolder = new Button
            {
                Text = "Open File Location",
                Width = 130,
                Height = 28,
                Left = 95,
                Top = 6
            };
            _btnOpenSelectedFolder.Click += (s, e) => OpenSelectedFileLocation();

            _btnClearHistory = new Button
            {
                Text = "Clear History",
                Width = 100,
                Height = 28,
                Left = 232,
                Top = 6
            };
            _btnClearHistory.Click += (s, e) =>
            {
                if (MessageBox.Show("Are you sure you want to clear the download history?", "Confirm Clear", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    HistoryManager.ClearHistory();
                    LoadHistoryData();
                }
            };

            pnlTop.Controls.Add(_btnRefreshHistory);
            pnlTop.Controls.Add(_btnOpenSelectedFolder);
            pnlTop.Controls.Add(_btnClearHistory);

            _listHistory = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                Font = new Font("Segoe UI", 9F)
            };

            _listHistory.Columns.Add("Date / Time", 130);
            _listHistory.Columns.Add("Status", 85);
            _listHistory.Columns.Add("Title / File", 250);
            _listHistory.Columns.Add("Format", 120);
            _listHistory.Columns.Add("URL", 200);
            _listHistory.Columns.Add("Path / Error", 250);

            _tabHistory.Controls.Add(_listHistory);
            _tabHistory.Controls.Add(pnlTop);
        }

        private void InitializeLogsTab()
        {
            var pnlTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(8, 6, 8, 6)
            };

            _btnClearLogs = new Button
            {
                Text = "Clear Logs",
                Width = 90,
                Height = 28,
                Left = 8,
                Top = 6
            };
            _btnClearLogs.Click += (s, e) => _txtLogs.Clear();

            _btnCopyLogs = new Button
            {
                Text = "Copy All",
                Width = 90,
                Height = 28,
                Left = 105,
                Top = 6
            };
            _btnCopyLogs.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(_txtLogs.Text))
                {
                    Clipboard.SetText(_txtLogs.Text);
                    MessageBox.Show("Logs copied to clipboard.", "Copied", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };

            pnlTop.Controls.Add(_btnClearLogs);
            pnlTop.Controls.Add(_btnCopyLogs);

            _txtLogs = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Both,
                ReadOnly = true,
                BackColor = Color.FromArgb(248, 249, 250),
                Font = new Font("Consolas", 9F)
            };

            _tabLogs.Controls.Add(_txtLogs);
            _tabLogs.Controls.Add(pnlTop);
        }

        private void AddUrlRow(string url = "")
        {
            int index = _urlRows.Count + 1;
            var row = new UrlRowControl(index)
            {
                Url = url
            };

            _urlRows.Add(row);
            _urlContainerPanel.Controls.Add(row);
            row.BringToFront(); // DockStyle.Top requires reverse stack or order correction
            RearrangeRows();
        }

        private void RemoveUrlRow()
        {
            if (_urlRows.Count > 1)
            {
                var last = _urlRows[_urlRows.Count - 1];
                _urlRows.RemoveAt(_urlRows.Count - 1);
                _urlContainerPanel.Controls.Remove(last);
                last.Dispose();
                RearrangeRows();
            }
        }

        private void ClearEmptyRows()
        {
            for (int i = _urlRows.Count - 1; i >= 1; i--)
            {
                if (string.IsNullOrWhiteSpace(_urlRows[i].Url))
                {
                    var row = _urlRows[i];
                    _urlRows.RemoveAt(i);
                    _urlContainerPanel.Controls.Remove(row);
                    row.Dispose();
                }
            }
            RearrangeRows();
        }

        private void PasteMultiLineUrls()
        {
            string clipboardText = Clipboard.GetText();
            if (string.IsNullOrWhiteSpace(clipboardText)) return;

            string[] lines = clipboardText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || 
                    trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    // Check if first row is empty
                    if (_urlRows.Count == 1 && string.IsNullOrWhiteSpace(_urlRows[0].Url))
                    {
                        _urlRows[0].Url = trimmed;
                    }
                    else
                    {
                        AddUrlRow(trimmed);
                    }
                }
            }
        }

        private void RearrangeRows()
        {
            for (int i = 0; i < _urlRows.Count; i++)
            {
                _urlRows[i].SetRowNumber(i + 1);
            }
        }

        private void CheckDependencies()
        {
            bool hasYtDlp = DependencyHelper.IsYtDlpAvailable();
            _lblDependencyWarning.Parent.Visible = !hasYtDlp;
            if (!hasYtDlp)
            {
                AppendLog("WARNING: yt-dlp binary was not found. Please click 'Download yt-dlp Now' to fetch it automatically.");
            }
            else
            {
                AppendLog(string.Format("Ready. Using yt-dlp binary at: {0}", DependencyHelper.GetYtDlpPath()));
            }
        }

        private async Task DownloadYtDlpBinaryAsync()
        {
            _btnFixDependency.Enabled = false;
            _lblDependencyWarning.Text = "Downloading official yt-dlp.exe to bin folder...";

            bool ok = await DependencyHelper.DownloadYtDlpAsync((pct, msg) =>
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => _lblDependencyWarning.Text = msg));
                }
                else
                {
                    _lblDependencyWarning.Text = msg;
                }
            });

            if (ok)
            {
                MessageBox.Show("yt-dlp has been successfully downloaded and configured!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                CheckDependencies();
            }
            else
            {
                MessageBox.Show("Failed to download yt-dlp. Check your internet connection or logs.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _btnFixDependency.Enabled = true;
            }
        }

        private async Task StartDownloadsAsync()
        {
            if (_isDownloading) return;

            string targetDir = _txtTargetFolder.Text.Trim();
            if (string.IsNullOrEmpty(targetDir) || !Directory.Exists(targetDir))
            {
                MessageBox.Show("Please select a valid destination folder.", "Folder Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!DependencyHelper.IsYtDlpAvailable())
            {
                var result = MessageBox.Show("yt-dlp is required to download videos. Would you like to download it now?", "yt-dlp Missing", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    await DownloadYtDlpBinaryAsync();
                    if (!DependencyHelper.IsYtDlpAvailable()) return;
                }
                else
                {
                    return;
                }
            }

            var jobs = new List<DownloadJob>();
            for (int i = 0; i < _urlRows.Count; i++)
            {
                string url = _urlRows[i].Url;
                if (!string.IsNullOrEmpty(url))
                {
                    _urlRows[i].ResetProgress();
                    jobs.Add(new DownloadJob
                    {
                        Url = url,
                        FormatOption = _urlRows[i].SelectedFormat,
                        OutputDirectory = targetDir,
                        RowIndex = i
                    });
                }
            }

            if (jobs.Count == 0)
            {
                MessageBox.Show("Please enter at least one URL to download.", "No URLs", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            SetDownloadState(true);

            int total = jobs.Count;
            int completed = 0;
            int succeeded = 0;

            _overallProgressBar.Value = 0;
            _lblOverallStatus.Text = string.Format("Downloading 0 of {0} items...", total);

            for (int i = 0; i < jobs.Count; i++)
            {
                if (!_isDownloading) break;

                var job = jobs[i];
                _lblOverallStatus.Text = string.Format("Downloading item {0} of {1}...", i + 1, total);

                bool ok = await _engine.ExecuteJobAsync(job);
                completed++;
                if (ok) succeeded++;

                _overallProgressBar.Value = (int)((completed / (double)total) * 100);
            }

            _lblOverallStatus.Text = string.Format("Finished: {0} / {1} downloaded successfully.", succeeded, total);
            SetDownloadState(false);
            LoadHistoryData();
        }

        private void SetDownloadState(bool downloading)
        {
            _isDownloading = downloading;
            _btnStart.Visible = !downloading;
            _btnCancel.Visible = downloading;
            _btnAddUrl.Enabled = !downloading;
            _btnRemoveUrl.Enabled = !downloading;
            _btnPasteUrls.Enabled = !downloading;
            _btnClearUrls.Enabled = !downloading;
            _btnBrowseFolder.Enabled = !downloading;
            _txtTargetFolder.Enabled = !downloading;
        }

        private void Engine_ProgressChanged(object sender, ProgressUpdateEventArgs e)
        {
            if (e.Job.RowIndex < _urlRows.Count)
            {
                _urlRows[e.Job.RowIndex].SetProgress((int)e.Percentage, e.StatusText);
            }
        }

        private void Engine_JobCompleted(object sender, JobCompletedEventArgs e)
        {
            if (e.Job.RowIndex < _urlRows.Count)
            {
                if (e.Success)
                {
                    _urlRows[e.Job.RowIndex].SetProgress(100, "Completed");
                    _urlRows[e.Job.RowIndex].SetStatus("Completed", Color.FromArgb(16, 149, 193));
                }
                else
                {
                    _urlRows[e.Job.RowIndex].SetStatus("Failed", Color.Crimson);
                }
            }

            // Save to history
            var historyItem = new HistoryItem
            {
                Timestamp = DateTime.Now,
                Status = e.Success ? "Completed" : "Failed",
                Url = e.Job.Url,
                Format = e.Job.FormatOption,
                Title = !string.IsNullOrEmpty(e.Title) ? e.Title : e.Job.Url,
                OutputPath = !string.IsNullOrEmpty(e.OutputFile) ? e.OutputFile : e.Job.OutputDirectory,
                ErrorMessage = e.ErrorMessage
            };
            HistoryManager.AddHistoryItem(historyItem);
        }

        private void Engine_LogMessageReceived(string msg)
        {
            AppendLog(msg);
        }

        private void AppendLog(string msg)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(AppendLog), msg);
                return;
            }

            _txtLogs.AppendText(msg + Environment.NewLine);
        }

        private void LoadHistoryData()
        {
            _listHistory.Items.Clear();
            var items = HistoryManager.LoadHistory();
            items.Reverse(); // Newest first

            foreach (var item in items)
            {
                var lvi = new ListViewItem(item.Timestamp.ToString("yyyy-MM-dd HH:mm"));
                lvi.SubItems.Add(item.Status);
                lvi.SubItems.Add(item.Title ?? "");
                lvi.SubItems.Add(item.Format ?? "");
                lvi.SubItems.Add(item.Url ?? "");
                lvi.SubItems.Add(string.IsNullOrEmpty(item.ErrorMessage) ? item.OutputPath : item.ErrorMessage);

                if (item.Status == "Completed")
                {
                    lvi.ForeColor = Color.FromArgb(20, 110, 30);
                }
                else if (item.Status == "Failed")
                {
                    lvi.ForeColor = Color.Crimson;
                }

                lvi.Tag = item;
                _listHistory.Items.Add(lvi);
            }
        }

        private void OpenSelectedFileLocation()
        {
            if (_listHistory.SelectedItems.Count > 0)
            {
                var item = _listHistory.SelectedItems[0].Tag as HistoryItem;
                if (item != null && !string.IsNullOrEmpty(item.OutputPath))
                {
                    try
                    {
                        if (File.Exists(item.OutputPath))
                        {
                            System.Diagnostics.Process.Start("explorer.exe", string.Format("/select,\"{0}\"", item.OutputPath));
                        }
                        else if (Directory.Exists(item.OutputPath))
                        {
                            System.Diagnostics.Process.Start("explorer.exe", item.OutputPath);
                        }
                        else
                        {
                            string dir = Path.GetDirectoryName(item.OutputPath);
                            if (Directory.Exists(dir))
                            {
                                System.Diagnostics.Process.Start("explorer.exe", dir);
                            }
                            else
                            {
                                MessageBox.Show("File or destination folder does not exist.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Could not open path: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private string ShowModernFolderPicker(string initialPath)
        {
            try
            {
                using (var ofd = new OpenFileDialog())
                {
                    ofd.Title = "Select Download Destination Folder";
                    ofd.CheckFileExists = false;
                    ofd.CheckPathExists = true;
                    ofd.FileName = "Folder Selection";
                    ofd.Filter = "Folders|no.files";
                    if (!string.IsNullOrEmpty(initialPath) && Directory.Exists(initialPath))
                    {
                        ofd.InitialDirectory = initialPath;
                    }

                    // Use Reflection to set FOS_PICKFOLDERS (0x00000020) on modern Vista/Win10/11 file dialog
                    var type = typeof(FileDialog);
                    var method = type.GetMethod("CreateVistaDialog", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (method != null)
                    {
                        var dialog = method.Invoke(ofd, null);
                        var methodOptions = dialog.GetType().GetMethod("GetOptions");
                        uint options = (uint)methodOptions.Invoke(dialog, null);
                        dialog.GetType().GetMethod("SetOptions").Invoke(dialog, new object[] { options | 0x00000020 });

                        var methodShow = type.GetMethod("RunDialogVista", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                        bool ok = (bool)methodShow.Invoke(ofd, new object[] { this.Handle });
                        if (ok)
                        {
                            return ofd.FileName;
                        }
                        return null;
                    }
                }
            }
            catch { }

            // Fallback to standard FolderBrowserDialog
            using (var fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Select Download Destination Folder";
                if (!string.IsNullOrEmpty(initialPath) && Directory.Exists(initialPath))
                {
                    fbd.SelectedPath = initialPath;
                }
                if (fbd.ShowDialog(this) == DialogResult.OK)
                {
                    return fbd.SelectedPath;
                }
            }
            return null;
        }
    }
}

