using System.Windows.Forms;

namespace WordScanner
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        private GroupBox    grpWords;
        private TextBox     txtWords;
        private Button      btnLoadWords;
        private Label       lblWordCount;
        private GroupBox    grpOutput;
        private TextBox     txtOutputFolder;
        private Button      btnChooseOutput;
        private GroupBox    grpControl;
        private Button      btnStart;
        private Button      btnPause;
        private Button      btnStop;
        private GroupBox    grpProgress;
        private Label       lblTotalProgress;
        private ProgressBar progressTotal;
        private Label       lblFileProgress;
        private ProgressBar progressFile;
        private Label       lblStatus;
        private GroupBox    grpResults;
        private ListBox     lstResults;
        private Label       lblFilesFound;
        private Label       lblReplacements;
        private GroupBox    grpTop10;
        private ListBox     lstTop10;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();

            this.Text          = "Word Scanner — Сканер заборонених слів";
            this.Size          = new System.Drawing.Size(900, 700);
            this.MinimumSize   = new System.Drawing.Size(860, 660);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font          = new System.Drawing.Font("Segoe UI", 9f);

            grpWords     = new GroupBox { Text = "Заборонені слова", Location = new System.Drawing.Point(12, 10), Size = new System.Drawing.Size(260, 220) };
            txtWords     = new TextBox  { Multiline = true, ScrollBars = ScrollBars.Vertical, Location = new System.Drawing.Point(8, 18), Size = new System.Drawing.Size(244, 160), AcceptsReturn = true };
            btnLoadWords = new Button   { Text = "📂 Завантажити з файлу", Location = new System.Drawing.Point(8, 184), Size = new System.Drawing.Size(160, 28) };
            lblWordCount = new Label    { Text = "Слів: 0", Location = new System.Drawing.Point(176, 190), AutoSize = true };
            grpWords.Controls.AddRange(new System.Windows.Forms.Control[] { txtWords, btnLoadWords, lblWordCount });

            grpOutput       = new GroupBox { Text = "Папка результатів", Location = new System.Drawing.Point(12, 238), Size = new System.Drawing.Size(260, 70) };
            txtOutputFolder = new TextBox  { Location = new System.Drawing.Point(8, 20), Size = new System.Drawing.Size(160, 23), ReadOnly = true };
            btnChooseOutput = new Button   { Text = "📁 Вибрати", Location = new System.Drawing.Point(174, 19), Size = new System.Drawing.Size(78, 25) };
            grpOutput.Controls.AddRange(new System.Windows.Forms.Control[] { txtOutputFolder, btnChooseOutput });

            grpControl = new GroupBox { Text = "Керування", Location = new System.Drawing.Point(12, 316), Size = new System.Drawing.Size(260, 64) };
            btnStart   = new Button   { Text = "▶ Старт", Location = new System.Drawing.Point(8, 24),   Size = new System.Drawing.Size(74, 30), BackColor = System.Drawing.Color.LightGreen };
            btnPause   = new Button   { Text = "⏸ Пауза", Location = new System.Drawing.Point(90, 24),  Size = new System.Drawing.Size(74, 30), Enabled = false };
            btnStop    = new Button   { Text = "⏹ Стоп",  Location = new System.Drawing.Point(172, 24), Size = new System.Drawing.Size(74, 30), BackColor = System.Drawing.Color.LightCoral, Enabled = false };
            grpControl.Controls.AddRange(new System.Windows.Forms.Control[] { btnStart, btnPause, btnStop });

            grpProgress      = new GroupBox    { Text = "Прогрес", Location = new System.Drawing.Point(286, 10), Size = new System.Drawing.Size(590, 110) };
            lblTotalProgress = new Label       { Text = "Загальний прогрес:", Location = new System.Drawing.Point(8, 22), AutoSize = true };
            progressTotal    = new ProgressBar { Location = new System.Drawing.Point(8, 40), Size = new System.Drawing.Size(570, 20), Style = ProgressBarStyle.Continuous };
            lblFileProgress  = new Label       { Text = "Поточний файл:", Location = new System.Drawing.Point(8, 68), AutoSize = true };
            progressFile     = new ProgressBar { Location = new System.Drawing.Point(8, 86), Size = new System.Drawing.Size(570, 18), Style = ProgressBarStyle.Continuous };
            grpProgress.Controls.AddRange(new System.Windows.Forms.Control[] { lblTotalProgress, progressTotal, lblFileProgress, progressFile });

            lblStatus       = new Label { Text = "Готовий до роботи", Location = new System.Drawing.Point(286, 126), AutoSize = true, ForeColor = System.Drawing.Color.DarkBlue };
            lblFilesFound   = new Label { Text = "Знайдено файлів: 0", Location = new System.Drawing.Point(286, 148), AutoSize = true };
            lblReplacements = new Label { Text = "Замін: 0",           Location = new System.Drawing.Point(460, 148), AutoSize = true };

            grpResults = new GroupBox { Text = "Знайдені файли", Location = new System.Drawing.Point(286, 168), Size = new System.Drawing.Size(590, 340), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
            lstResults = new ListBox  { Location = new System.Drawing.Point(8, 18), Size = new System.Drawing.Size(574, 314), HorizontalScrollbar = true, ScrollAlwaysVisible = true, Font = new System.Drawing.Font("Consolas", 8.5f) };
            grpResults.Controls.Add(lstResults);

            grpTop10 = new GroupBox { Text = "Топ-10 заборонених слів", Location = new System.Drawing.Point(12, 390), Size = new System.Drawing.Size(260, 220), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            lstTop10 = new ListBox  { Location = new System.Drawing.Point(8, 18), Size = new System.Drawing.Size(244, 192), Font = new System.Drawing.Font("Consolas", 8.5f) };
            grpTop10.Controls.Add(lstTop10);

            btnLoadWords.Click    += btnLoadWords_Click;
            btnChooseOutput.Click += btnChooseOutput_Click;
            btnStart.Click        += btnStart_Click;
            btnPause.Click        += btnPause_Click;
            btnStop.Click         += btnStop_Click;

            this.Controls.AddRange(new System.Windows.Forms.Control[] {
                grpWords, grpOutput, grpControl, grpTop10,
                grpProgress, lblStatus, lblFilesFound, lblReplacements,
                grpResults
            });

            this.ResumeLayout(false);
        }
    }
}
