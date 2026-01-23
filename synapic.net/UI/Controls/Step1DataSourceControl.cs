using System;
using System.Windows.Forms;
using synapic.net.Domain.Enums;

namespace synapic.net.UI.Controls;

/// <summary>
/// Step 1: Data Source Selection (Local only for now)
/// </summary>
public partial class Step1DataSourceControl : UserControl
{
    private readonly MainForm _mainForm;
    private RadioButton _rbLocal;
    private TextBox _txtLocalPath;
    private Button _btnBrowse;
    private CheckBox _chkRecursive;
    private Label _lblItemCount;

    public Step1DataSourceControl(MainForm mainForm)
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
            Text = "Select Data Source",
            Font = new System.Drawing.Font("Segoe UI", 16, System.Drawing.FontStyle.Bold),
            Location = new System.Drawing.Point(20, 20),
            Size = new System.Drawing.Size(400, 35)
        };

        // Local source option
        _rbLocal = new RadioButton
        {
            Text = "Local Folder",
            Location = new System.Drawing.Point(20, 80),
            Size = new System.Drawing.Size(150, 25),
            Checked = true
        };

        var lblPath = new Label
        {
            Text = "Folder Path:",
            Location = new System.Drawing.Point(40, 115),
            Size = new System.Drawing.Size(100, 20)
        };

        _txtLocalPath = new TextBox
        {
            Location = new System.Drawing.Point(40, 140),
            Size = new System.Drawing.Size(500, 25)
        };

        _btnBrowse = new Button
        {
            Text = "Browse...",
            Location = new System.Drawing.Point(550, 138),
            Size = new System.Drawing.Size(90, 27)
        };
        _btnBrowse.Click += BtnBrowse_Click;

        _chkRecursive = new CheckBox
        {
            Text = "Scan subfolders recursively",
            Location = new System.Drawing.Point(40, 175),
            Size = new System.Drawing.Size(250, 25)
        };

        _lblItemCount = new Label
        {
            Text = "Items found: 0",
            Location = new System.Drawing.Point(40, 210),
            Size = new System.Drawing.Size(300, 20),
            Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Italic)
        };

        var btnCount = new Button
        {
            Text = "Count Items",
            Location = new System.Drawing.Point(40, 240),
            Size = new System.Drawing.Size(120, 30)
        };
        btnCount.Click += BtnCount_Click;

        // Add controls
        this.Controls.Add(lblTitle);
        this.Controls.Add(_rbLocal);
        this.Controls.Add(lblPath);
        this.Controls.Add(_txtLocalPath);
        this.Controls.Add(_btnBrowse);
        this.Controls.Add(_chkRecursive);
        this.Controls.Add(_lblItemCount);
        this.Controls.Add(btnCount);

        // Load saved configuration
        if (!string.IsNullOrEmpty(_mainForm.Session.DataSource.LocalPath))
        {
            _txtLocalPath.Text = _mainForm.Session.DataSource.LocalPath;
            _chkRecursive.Checked = _mainForm.Session.DataSource.LocalRecursive;
        }
    }

    private void BtnBrowse_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select folder containing images",
            ShowNewFolderButton = false
        };

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            _txtLocalPath.Text = dialog.SelectedPath;
            SaveConfiguration();
        }
    }

    private async void BtnCount_Click(object? sender, EventArgs e)
    {
        SaveConfiguration();

        try
        {
            _lblItemCount.Text = "Counting...";
            this.Cursor = Cursors.WaitCursor;

            var provider = new Infrastructure.DataSources.LocalFileSystemProvider();
            var count = await provider.GetItemCountAsync(_mainForm.Session.DataSource);

            _lblItemCount.Text = $"Items found: {count}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error counting items: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _lblItemCount.Text = "Error counting items";
        }
        finally
        {
            this.Cursor = Cursors.Default;
        }
    }

    private void SaveConfiguration()
    {
        _mainForm.Session.DataSource.Type = DataSourceType.Local;
        _mainForm.Session.DataSource.LocalPath = _txtLocalPath.Text;
        _mainForm.Session.DataSource.LocalRecursive = _chkRecursive.Checked;
    }
}
