using System;
using System.Drawing;
using System.Windows.Forms;

namespace EasierTartube
{
    public class UrlRowControl : UserControl
    {
        private Label _lblNumber;
        private TextBox _txtUrl;
        private ComboBox _cmbFormat;
        private ProgressBar _progressBar;
        private Label _lblStatus;

        public string Url
        {
            get { return _txtUrl.Text.Trim(); }
            set { _txtUrl.Text = value; }
        }

        public string SelectedFormat
        {
            get { return _cmbFormat.SelectedItem != null ? _cmbFormat.SelectedItem.ToString() : "Best Quality (Default)"; }
            set { _cmbFormat.SelectedItem = value; }
        }

        public UrlRowControl(int index)
        {
            InitializeComponent(index);
        }

        public void SetRowNumber(int index)
        {
            _lblNumber.Text = string.Format("#{0}", index);
        }

        public void SetProgress(int percentage, string status)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<int, string>(SetProgress), percentage, status);
                return;
            }

            if (percentage < 0) percentage = 0;
            if (percentage > 100) percentage = 100;

            _progressBar.Value = percentage;
            if (!string.IsNullOrEmpty(status))
            {
                _lblStatus.Text = status;
            }
        }

        public void SetStatus(string status, Color color)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string, Color>(SetStatus), status, color);
                return;
            }
            _lblStatus.Text = status;
            _lblStatus.ForeColor = color;
        }

        public void ResetProgress()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(ResetProgress));
                return;
            }
            _progressBar.Value = 0;
            _lblStatus.Text = "Ready";
            _lblStatus.ForeColor = SystemColors.ControlDarkDark;
        }

        private void InitializeComponent(int index)
        {
            this.SuspendLayout();

            this.Height = 56;
            this.Dock = DockStyle.Top;
            this.Padding = new Padding(4, 2, 4, 4);

            _lblNumber = new Label
            {
                Text = string.Format("#{0}", index),
                Width = 28,
                Height = 23,
                Top = 6,
                Left = 4,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };

            _txtUrl = new TextBox
            {
                Top = 6,
                Left = 36,
                Height = 23,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Font = new Font("Segoe UI", 9.25F)
            };

            _cmbFormat = new ComboBox
            {
                Top = 5,
                Width = 175,
                Height = 23,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9F)
            };

            _cmbFormat.Items.AddRange(new object[]
            {
                "Best Quality (Default / H.264 MP4)",
                "1080p (MP4 - Premiere/H.264)",
                "720p (MP4 - Premiere/H.264)",
                "480p (MP4 - Premiere/H.264)",
                "Audio Only (MP3)",
                "Audio Only (M4A/AAC)",
                "Audio Only (Best/WAV)"
            });
            _cmbFormat.SelectedIndex = 0;

            _progressBar = new ProgressBar
            {
                Top = 33,
                Left = 36,
                Height = 16,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Minimum = 0,
                Maximum = 100,
                Value = 0
            };

            _lblStatus = new Label
            {
                Top = 33,
                Width = 240,
                Height = 18,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 8.25F),
                ForeColor = SystemColors.ControlDarkDark,
                Text = "Ready"
            };

            // Layout adjustments on resize
            this.Resize += (s, e) =>
            {
                int rightMargin = 8;
                _cmbFormat.Left = this.ClientSize.Width - _cmbFormat.Width - rightMargin;
                _txtUrl.Width = _cmbFormat.Left - _txtUrl.Left - 8;

                _lblStatus.Left = this.ClientSize.Width - _lblStatus.Width - rightMargin;
                _progressBar.Width = _lblStatus.Left - _progressBar.Left - 8;
            };

            this.Controls.Add(_lblNumber);
            this.Controls.Add(_txtUrl);
            this.Controls.Add(_cmbFormat);
            this.Controls.Add(_progressBar);
            this.Controls.Add(_lblStatus);

            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
