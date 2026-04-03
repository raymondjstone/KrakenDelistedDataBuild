using System.Text;
using System.Text.Json;

namespace KrakenDelistedDataBuild
{
    file sealed class AppSettings
    {
        public string LastDirectory { get; set; } = string.Empty;
        public string LastCutoffDate { get; set; } = string.Empty;
    }

    public partial class Form1 : Form
    {
        // Entries from this date onwards are included for delisted pairs
        private static readonly DateTime DelistWindowStart = new(2022, 4, 6, 0, 0, 0, DateTimeKind.Utc);
        private static readonly long DelistWindowStartUnix = new DateTimeOffset(DelistWindowStart).ToUnixTimeSeconds();

        private static string SettingsPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "KrakenDelistedDataBuild", "settings.json");

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            LoadSettings();
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            SaveSettings();
        }

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsPath)) return;
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath));
                if (settings is null) return;

                // Restore directory regardless of whether it still exists on disk
                if (!string.IsNullOrEmpty(settings.LastDirectory))
                    txtDirectory.Text = settings.LastDirectory;

                // Prefer GBPUSD-derived date when the directory is available
                if (Directory.Exists(settings.LastDirectory))
                {
                    try
                    {
                        DateTime? gbpUsdDate = FindLatestGbpUsdDate(settings.LastDirectory);
                        if (gbpUsdDate.HasValue)
                        {
                            dtpCutoffDate.Value = gbpUsdDate.Value;
                            return;
                        }
                    }
                    catch { /* fall through to saved date */ }
                }

                if (DateTime.TryParse(settings.LastCutoffDate, out DateTime saved))
                    dtpCutoffDate.Value = saved;
            }
            catch { /* silently ignore corrupt settings */ }
        }

        private void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
                var settings = new AppSettings
                {
                    LastDirectory = txtDirectory.Text,
                    LastCutoffDate = dtpCutoffDate.Value.Date.ToString("yyyy-MM-dd")
                };
                File.WriteAllText(SettingsPath,
                    JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { /* silently ignore */ }
        }

        private static DateTime? FindLatestGbpUsdDate(string directory)
        {
            var gbpFiles = Directory.GetFiles(directory, "*1440.csv", SearchOption.AllDirectories)
                .Where(f => Path.GetFileNameWithoutExtension(f)
                    .Contains("GBPUSD", StringComparison.OrdinalIgnoreCase))
                .ToArray();

            if (gbpFiles.Length == 0) return null;

            long maxTs = long.MinValue;
            foreach (string file in gbpFiles)
            {
                string? last = ReadLastLine(file);
                if (last is null || !char.IsAsciiDigit(last[0])) continue;
                int comma = last.IndexOf(',');
                if (comma <= 0) continue;
                if (long.TryParse(last.AsSpan(0, comma), out long ts) && ts > maxTs)
                    maxTs = ts;
            }

            return maxTs != long.MinValue
                ? DateTimeOffset.FromUnixTimeSeconds(maxTs).UtcDateTime.Date
                : null;
        }

        private void BtnFindLatest_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtDirectory.Text) || !Directory.Exists(txtDirectory.Text))
            {
                MessageBox.Show("Please select a valid directory first.", "No Directory",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DateTime? latest = FindLatestDate(txtDirectory.Text);
            if (latest.HasValue)
                dtpCutoffDate.Value = latest.Value;
            else
                MessageBox.Show("No *1440.csv files with valid timestamps found.", "Nothing Found",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static DateTime? FindLatestDate(string directory)
        {
            string[] files = Directory.GetFiles(directory, "*1440.csv", SearchOption.AllDirectories);
            if (files.Length == 0) return null;

            DateTime? bestDate = null;
            int bestCount = 0;

            foreach (string file in files)
            {
                string? last = ReadLastLine(file);
                if (last is null || !char.IsAsciiDigit(last[0])) continue;

                int comma = last.IndexOf(',');
                if (comma <= 0) continue;
                if (!long.TryParse(last.AsSpan(0, comma), out long ts)) continue;

                DateTime date = DateTimeOffset.FromUnixTimeSeconds(ts).UtcDateTime.Date;

                if (date == bestDate)
                {
                    if (++bestCount >= 20)
                        return bestDate;
                }
                else if (!bestDate.HasValue || date > bestDate.Value)
                {
                    bestDate = date;
                    bestCount = 1;
                }
            }

            return bestDate;
        }

        private static string? ReadLastLine(string filePath)
        {
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (fs.Length == 0) return null;

            int bufSize = (int)Math.Min(512, fs.Length);
            fs.Seek(-bufSize, SeekOrigin.End);
            byte[] buf = new byte[bufSize];
            int read = fs.Read(buf, 0, bufSize);

            string tail = Encoding.UTF8.GetString(buf, 0, read);
            string[] lines = tail.Split('\n');

            for (int i = lines.Length - 1; i >= 0; i--)
            {
                string line = lines[i].Trim('\r', ' ');
                if (!string.IsNullOrWhiteSpace(line))
                    return line;
            }
            return null;
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Select the directory containing Kraken *1440.csv files",
                UseDescriptionForTitle = true
            };

            if (!string.IsNullOrEmpty(txtDirectory.Text))
                dialog.SelectedPath = txtDirectory.Text;

            if (dialog.ShowDialog() != DialogResult.OK) return;

            txtDirectory.Text = dialog.SelectedPath;
            SaveSettings();

            DateTime? gbpUsdDate = FindLatestGbpUsdDate(dialog.SelectedPath);
            if (gbpUsdDate.HasValue)
                dtpCutoffDate.Value = gbpUsdDate.Value;
        }

        private async void BtnProcess_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtDirectory.Text) || !Directory.Exists(txtDirectory.Text))
            {
                MessageBox.Show("Please select a valid directory.", "Invalid Directory",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnProcess.Enabled = false;
            rtbLog.Clear();
            progressBar.Value = 0;
            SetStatus("Processing...");

            try
            {
                string directory = txtDirectory.Text;
                DateTime cutoffDate = dtpCutoffDate.Value.Date;
                await Task.Run(() => ProcessFiles(directory, cutoffDate));
            }
            catch (Exception ex)
            {
                Log($"Error: {ex.Message}");
                SetStatus("Error — see log.");
            }
            finally
            {
                btnProcess.Enabled = true;
            }
        }

        private void ProcessFiles(string directory, DateTime cutoffDate)
        {
            long cutoffUnix = new DateTimeOffset(DateTime.SpecifyKind(cutoffDate, DateTimeKind.Utc)).ToUnixTimeSeconds();
            string[] files = Directory.GetFiles(directory, "*1440.csv", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            if (files.Length == 0)
            {
                Log("No *1440.csv files found in the selected directory.");
                SetStatus("Done — no files found.");
                return;
            }

            Log($"Found {files.Length} file(s).");
            Log($"Delisted if no entry from : {cutoffDate:yyyy-MM-dd}");
            Log($"Including rows from       : {DelistWindowStart:yyyy-MM-dd} onwards");
            Log(new string('-', 72));
            SetProgress(0, files.Length);

            var delistedEntries = new List<(string Pair, string Line)>();
            int delistedCount = 0;

            for (int i = 0; i < files.Length; i++)
            {
                string pair = ExtractPairName(files[i]);
                ProcessFile(files[i], pair, cutoffUnix, delistedEntries, ref delistedCount);
                SetProgress(i + 1, files.Length);
            }

            if (delistedEntries.Count == 0)
            {
                Log(new string('-', 72));
                Log("No delisted assets found with data from 2022-04-06 onwards. No output file created.");
                SetStatus("Done — no delisted assets found.");
                return;
            }

            // Sort by pair name then by timestamp for a clean output file
            delistedEntries.Sort((a, b) =>
            {
                int c = string.Compare(a.Pair, b.Pair, StringComparison.Ordinal);
                if (c != 0) return c;
                long.TryParse(a.Line.AsSpan(0, a.Line.IndexOf(',')), out long la);
                long.TryParse(b.Line.AsSpan(0, b.Line.IndexOf(',')), out long lb);
                return la.CompareTo(lb);
            });

            string outputPath = Path.Combine(directory, $"kraken_delisted_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            WriteOutputFile(outputPath, delistedEntries);

            Log(new string('-', 72));
            Log($"Output file  : {outputPath}");
            Log($"Delisted pairs: {delistedCount}   Total rows: {delistedEntries.Count}");
            SetStatus($"Done — {delistedCount} delisted pair(s), {delistedEntries.Count} rows written to {Path.GetFileName(outputPath)}");
        }

        private void ProcessFile(string filePath, string pair, long cutoffUnix,
            List<(string Pair, string Line)> delistedEntries, ref int delistedCount)
        {
            string[] lines = File.ReadAllLines(filePath);
            long minTimestamp = long.MaxValue;
            long maxTimestamp = long.MinValue;
            var windowEntries = new List<string>();

            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                if (!char.IsAsciiDigit(line[0])) continue; // skip headers

                int firstComma = line.IndexOf(',');
                if (firstComma <= 0) continue;

                if (!long.TryParse(line.AsSpan(0, firstComma), out long ts)) continue;

                if (ts < minTimestamp) minTimestamp = ts;
                if (ts > maxTimestamp) maxTimestamp = ts;

                if (ts >= DelistWindowStartUnix)
                    windowEntries.Add(line);
            }

            bool hasData = maxTimestamp != long.MinValue;
            bool isDelisted = hasData && maxTimestamp < cutoffUnix;

            string firstStr = hasData ? ToUkDate(UnixToDate(minTimestamp)) : "no data";
            string lastStr  = hasData ? ToUkDate(UnixToDate(maxTimestamp)) : "no data";

            if (isDelisted)
            {
                delistedCount++;
                Log($"  DELISTED  {pair,-20}  first: {firstStr}  last: {lastStr}  rows from 06/04/2022: {windowEntries.Count}");
                foreach (string entry in windowEntries)
                    delistedEntries.Add((pair, entry));
            }
            else
            {
                Log($"  active    {pair,-20}  first: {firstStr}  last: {lastStr}");
            }
        }

        private static void WriteOutputFile(string path, List<(string Pair, string Line)> entries)
        {
            var sb = new StringBuilder();
            sb.AppendLine("pair,timestamp,open,high,low,close,vwap,volume,count");
            foreach (var (pair, line) in entries)
            {
                sb.Append(pair);
                sb.Append(',');
                sb.AppendLine(line);
            }
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        private static string ExtractPairName(string filePath)
        {
            string name = Path.GetFileNameWithoutExtension(filePath);
            if (name.EndsWith("_1440", StringComparison.OrdinalIgnoreCase))
                name = name[..^5];
            return name;
        }

        private static DateTime UnixToDate(long unixSeconds)
            => DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime;

        private static string ToUkDate(DateTime dt)
            => dt.ToString("dd/MM/yyyy");

        private void Log(string message)
        {
            if (rtbLog.InvokeRequired)
                rtbLog.Invoke(() => rtbLog.AppendText(message + Environment.NewLine));
            else
                rtbLog.AppendText(message + Environment.NewLine);
        }

        private void SetStatus(string message)
        {
            if (lblStatus.InvokeRequired)
                lblStatus.Invoke(() => lblStatus.Text = message);
            else
                lblStatus.Text = message;
        }

        private void SetProgress(int value, int maximum)
        {
            if (progressBar.InvokeRequired)
                progressBar.Invoke(() => { progressBar.Maximum = maximum; progressBar.Value = value; });
            else
            {
                progressBar.Maximum = maximum;
                progressBar.Value = value;
            }
        }
    }
}
