using System;
using System.Windows.Forms;
using synapic.net.Domain.Enums;

namespace synapic.net.UI.Controls;

/// <summary>
/// Step 1: Data Source Selection (Local and Daminion)
/// </summary>
public partial class Step1DataSourceControl : UserControl
{
    private readonly MainForm _mainForm;
    
    // Local controls
    private RadioButton _rbLocal;
    private RadioButton _rbDaminion;
    private Panel _pnlLocal;
    private Panel _pnlDaminion;
    private TextBox _txtLocalPath;
    private Button _btnBrowse;
    private CheckBox _chkRecursive;
    
    // Daminion controls
    private TextBox _txtDaminionUrl;
    private TextBox _txtDaminionUser;
    private TextBox _txtDaminionPassword;
    private ComboBox _cmbCollections;
    private Button _btnTestConnection;
    private Button _btnLoadCollections;
    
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

        // Data source type selection
        _rbLocal = new RadioButton
        {
            Text = "Local Folder",
            Location = new System.Drawing.Point(20, 70),
            Size = new System.Drawing.Size(150, 25),
            Checked = true
        };
        _rbLocal.CheckedChanged += DataSourceType_CheckedChanged;

        _rbDaminion = new RadioButton
        {
            Text = "Daminion DAM",
            Location = new System.Drawing.Point(180, 70),
            Size = new System.Drawing.Size(150, 25)
        };
        _rbDaminion.CheckedChanged += DataSourceType_CheckedChanged;

        // Local panel
        _pnlLocal = CreateLocalPanel();
        _pnlLocal.Location = new System.Drawing.Point(20, 110);
        _pnlLocal.Size = new System.Drawing.Size(940, 200);

        // Daminion panel
        _pnlDaminion = CreateDaminionPanel();
        _pnlDaminion.Location = new System.Drawing.Point(20, 110);
        _pnlDaminion.Size = new System.Drawing.Size(940, 350);
        _pnlDaminion.Visible = false;

        // Item count label (shared)
        _lblItemCount = new Label
        {
            Text = "Items found: 0",
            Location = new System.Drawing.Point(20, 480),
            Size = new System.Drawing.Size(300, 20),
            Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Italic)
        };

        var btnCount = new Button
        {
            Text = "Count Items",
            Location = new System.Drawing.Point(20, 510),
            Size = new System.Drawing.Size(120, 30)
        };
        btnCount.Click += BtnCount_Click;

        // Add controls
        this.Controls.Add(lblTitle);
        this.Controls.Add(_rbLocal);
        this.Controls.Add(_rbDaminion);
        this.Controls.Add(_pnlLocal);
        this.Controls.Add(_pnlDaminion);
        this.Controls.Add(_lblItemCount);
        this.Controls.Add(btnCount);

        // Load saved configuration
        LoadSavedConfiguration();
    }

    private Panel CreateLocalPanel()
    {
        var panel = new Panel();

        var lblPath = new Label
        {
            Text = "Folder Path:",
            Location = new System.Drawing.Point(0, 0),
            Size = new System.Drawing.Size(100, 20)
        };

        _txtLocalPath = new TextBox
        {
            Location = new System.Drawing.Point(0, 25),
            Size = new System.Drawing.Size(500, 25)
        };

        _btnBrowse = new Button
        {
            Text = "Browse...",
            Location = new System.Drawing.Point(510, 23),
            Size = new System.Drawing.Size(90, 27)
        };
        _btnBrowse.Click += BtnBrowse_Click;

        _chkRecursive = new CheckBox
        {
            Text = "Scan subfolders recursively",
            Location = new System.Drawing.Point(0, 60),
            Size = new System.Drawing.Size(250, 25)
        };

        panel.Controls.Add(lblPath);
        panel.Controls.Add(_txtLocalPath);
        panel.Controls.Add(_btnBrowse);
        panel.Controls.Add(_chkRecursive);

        return panel;
    }

    private Panel CreateDaminionPanel()
    {
        var panel = new Panel();

        // Server URL
        var lblUrl = new Label
        {
            Text = "Daminion Server URL:",
            Location = new System.Drawing.Point(0, 0),
            Size = new System.Drawing.Size(150, 20)
        };

        _txtDaminionUrl = new TextBox
        {
            Location = new System.Drawing.Point(0, 25),
            Size = new System.Drawing.Size(400, 25),
            Text = "http://localhost:5000"
        };

        // Username
        var lblUser = new Label
        {
            Text = "Username:",
            Location = new System.Drawing.Point(0, 60),
            Size = new System.Drawing.Size(100, 20)
        };

        _txtDaminionUser = new TextBox
        {
            Location = new System.Drawing.Point(0, 85),
            Size = new System.Drawing.Size(200, 25)
        };

        // Password
        var lblPassword = new Label
        {
            Text = "Password:",
            Location = new System.Drawing.Point(220, 60),
            Size = new System.Drawing.Size(100, 20)
        };

        _txtDaminionPassword = new TextBox
        {
            Location = new System.Drawing.Point(220, 85),
            Size = new System.Drawing.Size(200, 25),
            PasswordChar = '●'
        };

        _btnTestConnection = new Button
        {
            Text = "Test Connection",
            Location = new System.Drawing.Point(0, 120),
            Size = new System.Drawing.Size(130, 30)
        };
        _btnTestConnection.Click += BtnTestConnection_Click;

        // Collections
        var lblCollections = new Label
        {
            Text = "Collection:",
            Location = new System.Drawing.Point(0, 165),
            Size = new System.Drawing.Size(100, 20)
        };

        _cmbCollections = new ComboBox
        {
            Location = new System.Drawing.Point(0, 190),
            Size = new System.Drawing.Size(400, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cmbCollections.SelectedIndexChanged += (s, e) => SaveConfiguration();

        _btnLoadCollections = new Button
        {
            Text = "Load Collections",
            Location = new System.Drawing.Point(410, 188),
            Size = new System.Drawing.Size(130, 27)
        };
        _btnLoadCollections.Click += BtnLoadCollections_Click;

        panel.Controls.Add(lblUrl);
        panel.Controls.Add(_txtDaminionUrl);
        panel.Controls.Add(lblUser);
        panel.Controls.Add(_txtDaminionUser);
        panel.Controls.Add(lblPassword);
        panel.Controls.Add(_txtDaminionPassword);
        panel.Controls.Add(_btnTestConnection);
        panel.Controls.Add(lblCollections);
        panel.Controls.Add(_cmbCollections);
        panel.Controls.Add(_btnLoadCollections);

        return panel;
    }

    private void DataSourceType_CheckedChanged(object? sender, EventArgs e)
    {
        _pnlLocal.Visible = _rbLocal.Checked;
        _pnlDaminion.Visible = _rbDaminion.Checked;
        SaveConfiguration();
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

    private async void BtnTestConnection_Click(object? sender, EventArgs e)
    {
        SaveConfiguration();

        try
        {
            this.Cursor = Cursors.WaitCursor;
            _btnTestConnection.Enabled = false;

            var provider = new Infrastructure.DataSources.DaminionDataSourceProvider();
            var success = await provider.TestConnectionAsync(_mainForm.Session.DataSource);

            if (success)
            {
                MessageBox.Show("Successfully connected to Daminion server!", "Success", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Failed to connect. Please check your credentials.", "Connection Failed", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Connection error: {ex.Message}", "Error", 
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            this.Cursor = Cursors.Default;
            _btnTestConnection.Enabled = true;
        }
    }

    private async void BtnLoadCollections_Click(object? sender, EventArgs e)
    {
        SaveConfiguration();

        try
        {
            this.Cursor = Cursors.WaitCursor;
            _btnLoadCollections.Enabled = false;
            _cmbCollections.Items.Clear();

            using var client = new Infrastructure.Daminion.DaminionClient(
                _txtDaminionUrl.Text,
                _txtDaminionUser.Text,
                _txtDaminionPassword.Text);

            if (!await client.AuthenticateAsync())
            {
                MessageBox.Show("Authentication failed. Please check your credentials.", 
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var collections = await client.GetCollectionsAsync();

            if (collections.Count == 0)
            {
                _cmbCollections.Items.Add("(No collections found)");
            }
            else
            {
                foreach (var collection in collections)
                {
                    _cmbCollections.Items.Add(new CollectionItem 
                    { 
                        Id = collection.Id, 
                        Name = $"{collection.Name} ({collection.ItemCount} items)" 
                    });
                }
                _cmbCollections.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading collections: {ex.Message}", "Error", 
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            this.Cursor = Cursors.Default;
            _btnLoadCollections.Enabled = true;
        }
    }

    private async void BtnCount_Click(object? sender, EventArgs e)
    {
        SaveConfiguration();

        try
        {
            _lblItemCount.Text = "Counting...";
            this.Cursor = Cursors.WaitCursor;

            Application.Interfaces.IDataSourceProvider provider = _rbLocal.Checked
                ? new Infrastructure.DataSources.LocalFileSystemProvider()
                : new Infrastructure.DataSources.DaminionDataSourceProvider();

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

    private void LoadSavedConfiguration()
    {
        var config = _mainForm.Session.DataSource;

        if (config.Type == DataSourceType.Daminion)
        {
            _rbDaminion.Checked = true;
            _txtDaminionUrl.Text = config.DaminionUrl;
            _txtDaminionUser.Text = config.DaminionUser;
            _txtDaminionPassword.Text = config.DaminionPassword;
        }
        else
        {
            _rbLocal.Checked = true;
            if (!string.IsNullOrEmpty(config.LocalPath))
            {
                _txtLocalPath.Text = config.LocalPath;
                _chkRecursive.Checked = config.LocalRecursive;
            }
        }
    }

    private void SaveConfiguration()
    {
        if (_rbLocal.Checked)
        {
            _mainForm.Session.DataSource.Type = DataSourceType.Local;
            _mainForm.Session.DataSource.LocalPath = _txtLocalPath.Text;
            _mainForm.Session.DataSource.LocalRecursive = _chkRecursive.Checked;
        }
        else
        {
            _mainForm.Session.DataSource.Type = DataSourceType.Daminion;
            _mainForm.Session.DataSource.DaminionUrl = _txtDaminionUrl.Text;
            _mainForm.Session.DataSource.DaminionUser = _txtDaminionUser.Text;
            _mainForm.Session.DataSource.DaminionPassword = _txtDaminionPassword.Text;
            
            if (_cmbCollections.SelectedItem is CollectionItem item)
            {
                _mainForm.Session.DataSource.DaminionCollectionId = item.Id.ToString();
            }
        }
    }
    
    /// <summary>
    /// Load configuration from session into UI controls
    /// </summary>
    public void LoadConfiguration()
    {
        var config = _mainForm.Session.DataSource;
        
        // Set data source type
        _rbLocal.Checked = config.Type == DataSourceType.Local;
        _rbDaminion.Checked = config.Type == DataSourceType.Daminion;
        
        // Load local settings
        if (!string.IsNullOrEmpty(config.LocalPath))
        {
            _txtLocalPath.Text = config.LocalPath;
            _chkRecursive.Checked = config.LocalRecursive;
        }
        
        // Load Daminion settings
        if (!string.IsNullOrEmpty(config.DaminionUrl))
        {
            _txtDaminionUrl.Text = config.DaminionUrl;
            _txtDaminionUser.Text = config.DaminionUser;
            _txtDaminionPassword.Text = config.DaminionPassword;
            // Note: Collection will need to be reloaded via LoadCollections button
        }
    }

    private class CollectionItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public override string ToString() => Name;
    }
}
