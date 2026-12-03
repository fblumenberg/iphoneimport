using System.Runtime.InteropServices;
using IPhoneImporter.Exceptions;
using IPhoneImporter.Infrastructure;
using IPhoneImporter.Models;
using IPhoneImporter.Services;

namespace IPhoneImporter.Forms;

public sealed class ImportForm : Form
{
    // Controls
    private TextBox _outputFolderBox = null!;
    private Button _browseButton = null!;
    private DateTimePicker _fromPicker = null!;
    private DateTimePicker _toPicker = null!;
    private CheckBox _dryRunCheckBox = null!;
    private CheckBox _verboseCheckBox = null!;
    private CheckBox _debugCheckBox = null!;
    private Button _startButton = null!;
    private Label _errorLabel = null!;
    private ProgressBar _progressBar = null!;
    private RichTextBox _logBox = null!;

    public ImportForm()
    {
        Text = "iPhone Importer";
        MinimumSize = new Size(700, 500);
        Size = new Size(800, 600);
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        // --- top panel ---
        var topPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(8),
            ColumnCount = 3,
            RowCount = 5,
        };
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));          // label column
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));     // input column
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));          // button column

        // Row 0: output folder
        topPanel.Controls.Add(new Label { Text = "Output folder:", Anchor = AnchorStyles.Left | AnchorStyles.Right, AutoSize = true }, 0, 0);
        _outputFolderBox = new TextBox { Dock = DockStyle.Fill };
        topPanel.Controls.Add(_outputFolderBox, 1, 0);
        _browseButton = new Button { Text = "Browse", AutoSize = true };
        _browseButton.Click += BrowseButton_Click;
        topPanel.Controls.Add(_browseButton, 2, 0);

        // Row 1: From / To / Dry run (span column 1 across 2 cells using a nested FlowLayoutPanel)
        topPanel.Controls.Add(new Label { Text = "From:", AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Right }, 0, 1);
        var dateRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        _fromPicker = MakeMonthPicker();
        _toPicker   = MakeMonthPicker();
        _fromPicker.ValueChanged += (_, _) => _fromPicker.Checked = true;
        _toPicker.ValueChanged += (_, _) => _toPicker.Checked = true;
        _dryRunCheckBox = new CheckBox { Text = "Dry run", AutoSize = true, Checked = false };
        dateRow.Controls.AddRange([_fromPicker, new Label { Text = "To:", AutoSize = true, Anchor = AnchorStyles.Left }, _toPicker, _dryRunCheckBox]);
        topPanel.Controls.Add(dateRow, 1, 1);
        topPanel.SetColumnSpan(dateRow, 2);

        var outputRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        _verboseCheckBox = new CheckBox { Text = "Verbose", AutoSize = true };
        _debugCheckBox = new CheckBox { Text = "Debug (includes verbose)", AutoSize = true };
        outputRow.Controls.AddRange([_verboseCheckBox, _debugCheckBox]);
        topPanel.Controls.Add(outputRow, 1, 2);
        topPanel.SetColumnSpan(outputRow, 2);

        // Row 3: error label
        _errorLabel = new Label { ForeColor = Color.Red, AutoSize = true, Visible = false, Dock = DockStyle.Fill };
        topPanel.Controls.Add(_errorLabel, 0, 3);
        topPanel.SetColumnSpan(_errorLabel, 3);

        // Row 4: Start button
        _startButton = new Button
        {
            Text = "Start import",
            Dock = DockStyle.Fill,
            MinimumSize = new Size(0, 48),
            Margin = new Padding(3, 10, 3, 3),
            FlatStyle = FlatStyle.Flat,
            BackColor = SystemColors.Highlight,
            ForeColor = SystemColors.HighlightText,
            Font = new Font(Font.FontFamily, 11f, FontStyle.Bold),
        };
        _startButton.Click += StartButton_Click;
        topPanel.Controls.Add(_startButton, 0, 4);
        topPanel.SetColumnSpan(_startButton, 3);
        AcceptButton = _startButton;

        // --- progress bar ---
        _progressBar = new ProgressBar { Dock = DockStyle.Top, Height = 20 };

        // --- log box ---
        _logBox = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = SystemColors.Window, Font = new Font("Consolas", 9f) };

        Controls.Add(_logBox);
        Controls.Add(_progressBar);
        Controls.Add(topPanel);

        Load += ImportForm_Load;
        ResumeLayout(true);
    }

    private static DateTimePicker MakeMonthPicker() => new DateTimePicker
    {
        Format       = DateTimePickerFormat.Custom,
        CustomFormat = "MMMM yyyy",
        ShowCheckBox = true,
        Checked      = false,
        Value        = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1),
        MinDate      = new DateTime(2000, 1, 1),
        Width        = 160,
    };

    // --- Validation helpers ---

    private bool ValidateInputs(out string? outputFolder, out DateRangeFilter? filter)
    {
        outputFolder = null;
        filter = null;
        _errorLabel.Visible = false;

        var folder = _outputFolderBox.Text.Trim();
        if (string.IsNullOrEmpty(folder))
        {
            _errorLabel.Text = "Output folder is required.";
            _errorLabel.Visible = true;
            return false;
        }

        string? from = _fromPicker.Checked
            ? $"{_fromPicker.Value:yyyyMM}"
            : null;

        string? to = _toPicker.Checked
            ? $"{_toPicker.Value:yyyyMM}"
            : null;

        if (from is not null && to is not null)
        {
            int fromOrd = _fromPicker.Value.Year * 12 + _fromPicker.Value.Month;
            int toOrd   = _toPicker.Value.Year   * 12 + _toPicker.Value.Month;
            if (fromOrd > toOrd)
            {
                _errorLabel.Text    = "From must not be later than To.";
                _errorLabel.Visible = true;
                return false;
            }
        }

        outputFolder = folder;
        filter = (from is not null || to is not null)
            ? new DateRangeFilter(from, to)
            : null;
        return true;
    }

    // --- UserSettings ---

    private void ImportForm_Load(object? sender, EventArgs e)
    {
        var settings = UserSettings.Load();
        if (!string.IsNullOrEmpty(settings.LastOutputFolder))
            _outputFolderBox.Text = settings.LastOutputFolder;
    }

    private void BrowseButton_Click(object? sender, EventArgs e)
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "Select output folder",
            UseDescriptionForTitle = true,
        };
        if (!string.IsNullOrEmpty(_outputFolderBox.Text))
            dlg.InitialDirectory = _outputFolderBox.Text;
        if (dlg.ShowDialog(this) == DialogResult.OK)
            _outputFolderBox.Text = dlg.SelectedPath;
    }

    // --- Start button orchestration ---

    private void StartButton_Click(object? sender, EventArgs e)
    {
        _errorLabel.Visible = false;
        if (!ValidateInputs(out var outputFolder, out var filter))
            return;

        new UserSettings { LastOutputFolder = outputFolder! }.Save();

        _logBox.Clear();
        AppendLog("Connecting to iPhone…");
        _startButton.Enabled = false;
        _startButton.Text = "Running…";
        _progressBar.Style = ProgressBarStyle.Marquee;
        _progressBar.Value = 0;

        var logProgress   = new Progress<string>(AppendLog);
        var countProgress = new Progress<int>(cur => _progressBar.Value = Math.Min(cur, _progressBar.Maximum));

        var dryRun = _dryRunCheckBox.Checked;
        var verbose = _verboseCheckBox.Checked;
        var debug = _debugCheckBox.Checked;
        _ = Task.Run(() => RunImport(outputFolder!, filter, dryRun, verbose, debug, logProgress, countProgress))
                .ContinueWith(_ => Invoke(() =>
                {
                    _startButton.Enabled = true;
                    _startButton.Text = "Start import";
                    _progressBar.Style = ProgressBarStyle.Blocks;
                }));
    }

    private void AppendLog(string message)
    {
        _logBox.AppendText(message + Environment.NewLine);
        _logBox.ScrollToCaret();
    }

    // --- Background import ---

    private void RunImport(
        string outputFolder,
        DateRangeFilter? filter,
        bool dryRun,
        bool verbose,
        bool debug,
        IProgress<string> logProgress,
        IProgress<int> countProgress)
    {
        var repo           = new HistoryRepository();
        var historyService = new ImportHistoryService(repo);
        var deviceService  = new DeviceService();
        var enumerator     = new MediaFileEnumerator();
        var importer       = new FileImporter(historyService);
        verbose |= debug;

        try
        {
            using var device = deviceService.Connect();
            var adapter = new MediaDeviceAdapter(device);

            logProgress.Report(filter is null
                ? "Scanning device (all months)…"
                : $"Scanning device ({filter.From ?? "earliest"} to {filter.To ?? "latest"})…");
            var files = new List<MediaFile>();
            foreach (var file in enumerator.EnumerateFiles(
                adapter, onDebug: debug ? logProgress.Report : null, filter: filter))
            {
                if (verbose)
                    logProgress.Report($"SCAN  {file.DevicePath}");
                files.Add(file);
            }
            logProgress.Report($"Found {files.Count} file(s) — starting import…");

            Invoke(() =>
            {
                _progressBar.Style   = ProgressBarStyle.Blocks;
                _progressBar.Maximum = Math.Max(files.Count, 1);
                _progressBar.Value   = 0;
            });

            var result = importer.Import(
                files,
                outputFolder,
                adapter,
                dryRun,
                onProgress: (file, cur, _) =>
                {
                    var verb = dryRun ? "would copy" : "copied";
                    logProgress.Report(verbose
                        ? $"{(dryRun ? "DRY RUN " : "")}{file.DevicePath} → {Path.Combine(outputFolder, file.FileName)}"
                        : $"{file.FileName} → {verb}");
                },
                onProcessed: (_, cur, _) => countProgress.Report(cur));

            logProgress.Report(
                $"Done. {result.Copied} copied, {result.Failed} failed, {result.Skipped} skipped.");

            foreach (var (fileName, reason) in result.Failures)
                logProgress.Report($"WARN: {fileName} — {reason}");
        }
        catch (DeviceNotFoundException)
        {
            logProgress.Report("Error: no iPhone found. Connect and unlock your iPhone, then try again.");
        }
        catch (DeviceAccessDeniedException)
        {
            logProgress.Report("Error: access denied. Tap \"Trust\" on the iPhone and try again.");
        }
        catch (Exception ex)
        {
            logProgress.Report($"Error: {ex.Message}");
        }
    }
}
