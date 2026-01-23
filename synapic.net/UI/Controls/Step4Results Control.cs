using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using synapic.net.Domain.Enums;

namespace synapic.net.UI.Controls;

/// <summary>
/// Step 4: Results display and export
/// </summary>
public partial class Step4ResultsControl : UserControl
{
    private readonly MainForm _mainForm;
    private DataGridView _gridResults;
    private Label _lblStats;
    private Button _btnExport;

    public Step4ResultsControl(MainForm mainForm)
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
            Text = "Processing Results",
            Font = new System.Drawing.Font("Segoe UI", 16, System.Drawing.FontStyle.Bold),
            Location = new System.Drawing.Point(20, 20),
            Size = new System.Drawing.Size(400, 35)
        };

        // Statistics
        _lblStats = new Label
        {
            Text = "No results yet",
            Location = new System.Drawing.Point(20, 65),
            Size = new System.Drawing.Size(600, 25),
            Font = new System.Drawing.Font("Segoe UI", 10)
        };

        // Export button
        _btnExport = new Button
        {
            Text = "Export to CSV",
            Location = new System.Drawing.Point(820, 60),
            Size = new System.Drawing.Size(140, 30)
        };
        _btnExport.Click += BtnExport_Click;

        // Results grid
        _gridResults = new DataGridView
        {
            Location = new System.Drawing.Point(20, 100),
            Size = new System.Drawing.Size(940, 460),
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false
        };

        _gridResults.Columns.Add("FileName", "File Name");
        _gridResults.Columns.Add("Status", "Status");
        _gridResults.Columns.Add("Category", "Category");
        _gridResults.Columns.Add("Keywords", "Keywords");
        _gridResults.Columns.Add("Description", "Description");

        _gridResults.Columns["FileName"].FillWeight = 20;
        _gridResults.Columns["Status"].FillWeight = 10;
        _gridResults.Columns["Category"].FillWeight = 15;
        _gridResults.Columns["Keywords"].FillWeight = 25;
        _gridResults.Columns["Description"].FillWeight = 30;

        // Add controls
        this.Controls.Add(lblTitle);
        this.Controls.Add(_lblStats);
        this.Controls.Add(_btnExport);
        this.Controls.Add(_gridResults);

        // Subscribe to form events to refresh when shown
        this.VisibleChanged += Step4ResultsControl_VisibleChanged;
    }

    private void Step4ResultsControl_VisibleChanged(object? sender, EventArgs e)
    {
        if (this.Visible)
        {
            RefreshResults();
        }
    }

    private void RefreshResults()
    {
        _gridResults.Rows.Clear();

        var results = _mainForm.Session.Results;
        if (results.Count == 0)
        {
            _lblStats.Text = "No results to display. Run processing in Step 3 first.";
            return;
        }

        // Update statistics
        var succeeded = results.Count(r => r.Status == ProcessingStatus.Success);
        var failed = results.Count(r => r.Status == ProcessingStatus.Failed);
        _lblStats.Text = $"Total: {results.Count} | Succeeded: {succeeded} | Failed: {failed}";

        // Populate grid
        foreach (var result in results)
        {
            var keywords = result.Keywords.Count > 0
                ? string.Join(", ", result.Keywords)
                : "(none)";

            var description = !string.IsNullOrEmpty(result.Description)
                ? (result.Description.Length > 50 ? result.Description.Substring(0, 50) + "..." : result.Description)
                : "(none)";

            var category = !string.IsNullOrEmpty(result.Category)
                ? result.Category
                : "(none)";

            _gridResults.Rows.Add(
                result.MediaItem.FileName,
                result.Status.ToString(),
                category,
                keywords,
                description
            );

            // Color code by status
            var row = _gridResults.Rows[_gridResults.Rows.Count - 1];
            if (result.Status == ProcessingStatus.Success)
            {
                row.DefaultCellStyle.BackColor = System.Drawing.Color.FromArgb(230, 255, 230);
            }
            else if (result.Status == ProcessingStatus.Failed)
            {
                row.DefaultCellStyle.BackColor = System.Drawing.Color.FromArgb(255, 230, 230);
            }
        }
    }

    private void BtnExport_Click(object? sender, EventArgs e)
    {
        if (_mainForm.Session.Results.Count == 0)
        {
            MessageBox.Show("No results to export.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            DefaultExt = "csv",
            FileName = $"synapic_results_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            try
            {
                using var writer = new StreamWriter(dialog.FileName);

                // Write header
                writer.WriteLine("FileName,Status,Category,Keywords,Description");

                // Write data
                foreach (var result in _mainForm.Session.Results)
                {
                    var keywords = string.Join(";", result.Keywords);
                    var description = result.Description.Replace("\"", "\"\""); // Escape quotes

                    writer.WriteLine($"\"{result.MediaItem.FileName}\",\"{result.Status}\",\"{result.Category}\",\"{keywords}\",\"{description}\"");
                }

                MessageBox.Show($"Results exported successfully to:\n{dialog.FileName}", "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to export results: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
