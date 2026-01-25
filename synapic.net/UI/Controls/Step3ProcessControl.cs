using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using synapic.net.Infrastructure.Logging;

namespace synapic.net.UI.Controls;

/// <summary>
/// Step 3: Processing with progress tracking
/// </summary>
public partial class Step3ProcessControl : UserControl
{
    private readonly MainForm _mainForm;
    private Button _btnStart;
    private Button _btnAbort;
    private ProgressBar _progressBar;
    private Label _lblProgress;
    private TextBox _txtLog;
    private CancellationTokenSource? _cts;

    public Step3ProcessControl(MainForm mainForm)
    {
        _mainForm = mainForm;
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        this.Size = new System.Drawing.Size(980, 580);
        this.BackColor = System.Drawing.Color.White;

        // Title
        var lblTitle = new Label
        {
            Text = "Process Images",
            Font = new System.Drawing.Font("Segoe UI", 16, System.Drawing.FontStyle.Bold),
            Location = new System.Drawing.Point(20, 20),
            Size = new System.Drawing.Size(400, 35)
        };

        // Start button
        _btnStart = new Button
        {
            Text = "Start Processing",
            Location = new System.Drawing.Point(20, 70),
            Size = new System.Drawing.Size(150, 40),
            Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold),
            BackColor = System.Drawing.Color.FromArgb(0, 120, 215),
            ForeColor = System.Drawing.Color.White,
            FlatStyle = FlatStyle.Flat
        };
        _btnStart.Click += BtnStart_Click;

        // Abort button
        _btnAbort = new Button
        {
            Text = "Abort",
            Location = new System.Drawing.Point(180, 70),
            Size = new System.Drawing.Size(100, 40),
            Enabled = false
        };
        _btnAbort.Click += BtnAbort_Click;

        // Progress bar
        _progressBar = new ProgressBar
        {
            Location = new System.Drawing.Point(20, 130),
            Size = new System.Drawing.Size(940, 30),
            Style = ProgressBarStyle.Continuous
        };

        // Progress label
        _lblProgress = new Label
        {
            Text = "Ready to process",
            Location = new System.Drawing.Point(20, 170),
            Size = new System.Drawing.Size(500, 20),
            Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Regular)
        };

        // Log text box
        var lblLog = new Label
        {
            Text = "Processing Log:",
            Location = new System.Drawing.Point(20, 200),
            Size = new System.Drawing.Size(150, 20)
        };

        _txtLog = new TextBox
        {
            Location = new System.Drawing.Point(20, 225),
            Size = new System.Drawing.Size(940, 330),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            ReadOnly = true,
            Font = new System.Drawing.Font("Consolas", 9),
            BackColor = System.Drawing.Color.FromArgb(245, 245, 245)
        };

        // Add controls
        this.Controls.Add(lblTitle);
        this.Controls.Add(_btnStart);
        this.Controls.Add(_btnAbort);
        this.Controls.Add(_progressBar);
        this.Controls.Add(_lblProgress);
        this.Controls.Add(lblLog);
        this.Controls.Add(_txtLog);
    }

    private async void BtnStart_Click(object? sender, EventArgs e)
    {
        // Validate configuration
        if (string.IsNullOrWhiteSpace(_mainForm.Session.DataSource.LocalPath))
        {
            MessageBox.Show("Please select a data source in Step 1.", "Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(_mainForm.Session.Engine.ModelId) || _mainForm.Session.Engine.ModelId.Contains("("))
        {
            MessageBox.Show("Please select a valid model in Step 2.", "Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // Prepare UI
        _btnStart.Enabled = false;
        _btnAbort.Enabled = true;
        _txtLog.Clear();
        _progressBar.Value = 0;
        _cts = new CancellationTokenSource();

        try
        {
            var logger = LoggerFactory.GetLogger();
            logger.LogInfo("=== Starting Processing Job ===");
            LogMessage("=== Starting Processing Job ===");

            // Create orchestrator
            logger.LogInfo("Creating processing orchestrator...");
            var dataSourceProvider = new Infrastructure.DataSources.LocalFileSystemProvider();
            var inferenceEngine = new Infrastructure.Inference.LocalTorchSharpEngine();
            var tagExtractor = new Infrastructure.ImageProcessing.TagExtractor();
            var metadataWriter = new Infrastructure.Metadata.BasicMetadataWriter();

            var orchestrator = new Application.Services.ProcessingOrchestrator(
                dataSourceProvider,
                inferenceEngine,
                tagExtractor,
                metadataWriter);

            logger.LogInfo($"Processing configuration: Source={_mainForm.Session.DataSource.LocalPath}, Model={_mainForm.Session.Engine.ModelId}");

            // Run processing
            var results = await orchestrator.ProcessAsync(
                _mainForm.Session,
                onLog: msg =>
                {
                    LogMessage(msg);
                    logger.LogInfo(msg);
                },
                onProgress: new Progress<(int current, int total, float percentage)>(UpdateProgress),
                cancellationToken: _cts.Token);

            LogMessage("=== Processing Complete ===");
            LogMessage($"Total: {_mainForm.Session.TotalItems}");
            LogMessage($"Succeeded: {_mainForm.Session.ProcessedItems - _mainForm.Session.FailedItems}");
            LogMessage($"Failed: {_mainForm.Session.FailedItems}");

            logger.LogInfo($"Processing complete. Total: {_mainForm.Session.TotalItems}, Succeeded: {_mainForm.Session.ProcessedItems - _mainForm.Session.FailedItems}, Failed: {_mainForm.Session.FailedItems}");

            // Navigate to results
            _mainForm.NavigateToStep(3);
        }
        catch (OperationCanceledException)
        {
            LogMessage("Processing was cancelled.");
            LoggerFactory.GetLogger().LogInfo("Processing was cancelled by user.");
        }
        catch (Exception ex)
        {
            var errorMsg = $"ERROR: {ex.Message}";
            LogMessage(errorMsg);
            LogMessage($"Stack Trace: {ex.StackTrace}");
            LoggerFactory.GetLogger().LogError("Processing failed", ex);
            MessageBox.Show($"Processing failed: {ex.Message}\n\nCheck the log for details.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _btnStart.Enabled = true;
            _btnAbort.Enabled = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void BtnAbort_Click(object? sender, EventArgs e)
    {
        _cts?.Cancel();
        _btnAbort.Enabled = false;
        LogMessage("Abort requested...");
    }

    private void LogMessage(string message)
    {
        if (_txtLog.InvokeRequired)
        {
            _txtLog.Invoke(() => LogMessage(message));
            return;
        }

        _txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\r\n");
        _txtLog.SelectionStart = _txtLog.Text.Length;
        _txtLog.ScrollToCaret();
    }

    private void UpdateProgress((int current, int total, float percentage) progress)
    {
        if (_progressBar.InvokeRequired)
        {
            _progressBar.Invoke(() => UpdateProgress(progress));
            return;
        }

        _progressBar.Maximum = progress.total;
        _progressBar.Value = progress.current;
        _lblProgress.Text = $"Processing: {progress.current} of {progress.total} ({progress.percentage:P0})";
    }
}
