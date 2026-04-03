namespace KrakenDelistedDataBuild
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            lblDirectory = new Label();
            txtDirectory = new TextBox();
            btnBrowse = new Button();
            lblCutoffDate = new Label();
            dtpCutoffDate = new DateTimePicker();
            btnFindLatest = new Button();
            btnProcess = new Button();
            progressBar = new ProgressBar();
            rtbLog = new RichTextBox();
            lblStatus = new Label();

            SuspendLayout();

            // lblDirectory
            lblDirectory.AutoSize = true;
            lblDirectory.Location = new Point(12, 17);
            lblDirectory.Text = "Directory:";

            // txtDirectory
            txtDirectory.Location = new Point(80, 14);
            txtDirectory.Size = new Size(690, 23);
            txtDirectory.ReadOnly = true;

            // btnBrowse
            btnBrowse.Location = new Point(778, 13);
            btnBrowse.Size = new Size(94, 25);
            btnBrowse.Text = "Browse...";
            btnBrowse.Click += BtnBrowse_Click;

            // lblCutoffDate
            lblCutoffDate.AutoSize = true;
            lblCutoffDate.Location = new Point(12, 50);
            lblCutoffDate.Text = "Delisted if no entry from:";

            // dtpCutoffDate
            dtpCutoffDate.Location = new Point(197, 46);
            dtpCutoffDate.Size = new Size(150, 23);
            dtpCutoffDate.Format = DateTimePickerFormat.Short;
            dtpCutoffDate.Value = DateTime.Today;

            // btnFindLatest
            btnFindLatest.Location = new Point(355, 46);
            btnFindLatest.Size = new Size(100, 25);
            btnFindLatest.Text = "Find Latest";
            btnFindLatest.Click += BtnFindLatest_Click;

            // btnProcess
            btnProcess.Location = new Point(635, 46);
            btnProcess.Size = new Size(237, 25);
            btnProcess.Text = "Process Files";
            btnProcess.Click += BtnProcess_Click;

            // progressBar
            progressBar.Location = new Point(12, 80);
            progressBar.Size = new Size(860, 20);
            progressBar.Minimum = 0;

            // rtbLog
            rtbLog.Location = new Point(12, 108);
            rtbLog.Size = new Size(860, 395);
            rtbLog.ReadOnly = true;
            rtbLog.Font = new Font("Consolas", 9F);
            rtbLog.ScrollBars = RichTextBoxScrollBars.Vertical;

            // lblStatus
            lblStatus.AutoSize = false;
            lblStatus.Location = new Point(12, 511);
            lblStatus.Size = new Size(860, 20);
            lblStatus.Text = "Ready";

            // Form1
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(884, 545);
            Controls.Add(lblDirectory);
            Controls.Add(txtDirectory);
            Controls.Add(btnBrowse);
            Controls.Add(lblCutoffDate);
            Controls.Add(dtpCutoffDate);
            Controls.Add(btnFindLatest);
            Controls.Add(btnProcess);
            Controls.Add(progressBar);
            Controls.Add(rtbLog);
            Controls.Add(lblStatus);
            Name = "Form1";
            Text = "Kraken Delisted Data Builder";
            Load += Form1_Load;
            FormClosing += Form1_FormClosing;
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblDirectory;
        private TextBox txtDirectory;
        private Button btnBrowse;
        private Label lblCutoffDate;
        private DateTimePicker dtpCutoffDate;
        private Button btnFindLatest;
        private Button btnProcess;
        private ProgressBar progressBar;
        private RichTextBox rtbLog;
        private Label lblStatus;
    }
}
