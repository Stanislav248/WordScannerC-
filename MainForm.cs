using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace WordScanner
{
    public partial class MainForm : Form
    {
        private ScanController _controller;
        private System.Windows.Forms.Timer _uiTimer;

        public MainForm()
        {
            InitializeComponent();
            SetupUiTimer();
        }

        private void SetupUiTimer()
        {
            _uiTimer = new System.Windows.Forms.Timer();
            _uiTimer.Interval = 300;
            _uiTimer.Tick += UiTimer_Tick;
        }

        private void btnLoadWords_Click(object sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog { Filter = "Text files|*.txt|All files|*.*" };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                var words = File.ReadAllLines(dlg.FileName)
                               .Select(w => w.Trim())
                               .Where(w => w.Length > 0)
                               .ToList();
                txtWords.Lines = words.ToArray();
                lblWordCount.Text = $"Слів: {words.Count}";
            }
        }

        private void btnChooseOutput_Click(object sender, EventArgs e)
        {
            using var dlg = new FolderBrowserDialog { Description = "Виберіть папку для результатів" };
            if (dlg.ShowDialog() == DialogResult.OK)
                txtOutputFolder.Text = dlg.SelectedPath;
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            var words = txtWords.Lines
                                .Select(w => w.Trim())
                                .Where(w => w.Length > 0)
                                .Distinct(StringComparer.OrdinalIgnoreCase)
                                .ToList();

            if (words.Count == 0)
            {
                MessageBox.Show("Введіть хоча б одне заборонене слово.", "Увага",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtOutputFolder.Text))
            {
                MessageBox.Show("Виберіть папку для збереження результатів.", "Увага",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            lstResults.Items.Clear();
            progressTotal.Value = 0;
            progressFile.Value = 0;
            lblStatus.Text = "Запуск...";
            lblFilesFound.Text = "Знайдено файлів: 0";
            lblReplacements.Text = "Замін: 0";

            SetButtonState(running: true);

            _controller = new ScanController(words, txtOutputFolder.Text);
            _controller.FileFound       += OnFileFound;
            _controller.ProgressChanged += OnProgressChanged;
            _controller.StatusChanged   += OnStatusChanged;
            _controller.Finished        += OnFinished;

            _uiTimer.Start();
            _controller.Start();
        }

        private void btnPause_Click(object sender, EventArgs e)
        {
            if (_controller == null) return;
            if (_controller.IsPaused)
            {
                _controller.Resume();
                btnPause.Text  = "⏸ Пауза";
                lblStatus.Text = "Відновлено...";
            }
            else
            {
                _controller.Pause();
                btnPause.Text  = "▶ Продовжити";
                lblStatus.Text = "Призупинено";
            }
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            _controller?.Stop();
            lblStatus.Text    = "Зупиняється...";
            btnStop.Enabled   = false;
        }

        private void OnFileFound(string path, int replacements)
        {
            if (InvokeRequired) { Invoke(new Action(() => OnFileFound(path, replacements))); return; }
            lstResults.Items.Add($"[{replacements} замін] {path}");
            lstResults.TopIndex  = lstResults.Items.Count - 1;
            lblFilesFound.Text   = $"Знайдено файлів: {lstResults.Items.Count}";
        }

        private void OnProgressChanged(int totalPercent, int filePercent, int totalReplacements)
        {
            if (InvokeRequired) { Invoke(new Action(() => OnProgressChanged(totalPercent, filePercent, totalReplacements))); return; }
            progressTotal.Value  = Math.Min(totalPercent, 100);
            progressFile.Value   = Math.Min(filePercent, 100);
            lblReplacements.Text = $"Замін: {totalReplacements}";
        }

        private void OnStatusChanged(string status)
        {
            if (InvokeRequired) { Invoke(new Action(() => OnStatusChanged(status))); return; }
            lblStatus.Text = status;
        }

        private void OnFinished(ScanResult result)
        {
            if (InvokeRequired) { Invoke(new Action(() => OnFinished(result))); return; }

            _uiTimer.Stop();
            progressTotal.Value = 100;
            progressFile.Value  = 0;
            SetButtonState(running: false);
            lblStatus.Text = result.WasCancelled ? "Зупинено користувачем" : "Завершено!";

            lstTop10.Items.Clear();
            foreach (var kv in result.WordFrequency
                                     .OrderByDescending(x => x.Value)
                                     .Take(10))
                lstTop10.Items.Add($"{kv.Value,6}x  {kv.Key}");

            lblFilesFound.Text   = $"Знайдено файлів: {result.FilesFound}";
            lblReplacements.Text = $"Замін: {result.TotalReplacements}";

            if (!result.WasCancelled)
                MessageBox.Show(
                    $"Готово!\nФайлів знайдено: {result.FilesFound}\n" +
                    $"Замін: {result.TotalReplacements}\n" +
                    $"Звіт: {result.ReportPath}",
                    "Сканування завершено",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void UiTimer_Tick(object sender, EventArgs e)
        {
            if (_controller == null) return;
            string f = _controller.CurrentFile;
            lblStatus.Text = f.Length > 70 ? "..." + f.Substring(f.Length - 70) : f;
        }

        private void SetButtonState(bool running)
        {
            btnStart.Enabled  = !running;
            btnPause.Enabled  = running;
            btnStop.Enabled   = running;
            btnPause.Text     = "⏸ Пауза";
            txtWords.ReadOnly = running;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _controller?.Stop();
            base.OnFormClosing(e);
        }
    }
}
