using System;
using System.Windows.Forms;
using synapic.net.Application.Configuration;
using synapic.net.UI.Services;
using synapic.net.Infrastructure.Logging;

namespace synapic.net.UI;

/// <summary>
/// Main application window with 4-step wizard navigation
/// </summary>
public partial class MainForm : Form
{
    private SessionConfig _session;
    private TabControl _tabControl;
    private Button _btnNext;
    private Button _btnPrevious;
    private Button _btnCancel;
    
    // Step controls (needed for config reloading)
    private Controls.Step1DataSourceControl? _step1Control;
    private Controls.Step2TaggingControl? _step2Control;

    public SessionConfig Session => _session;

    public MainForm()
    {
        InitializeComponent();
        _session = new SessionConfig();
        
        // Load saved configuration
        LoadSavedConfiguration();
        
        InitializeUI();
        
        // Subscribe to FormClosing event for auto-save
        this.FormClosing += MainForm_FormClosing;
    }

    private void InitializeComponent()
    {
        this.Text = "Synapic .NET - AI Image Tagging";
        this.Size = new System.Drawing.Size(1000, 700);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
    }

    private void InitializeUI()
    {
        // Create TabControl for steps
        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Appearance = TabAppearance.FlatButtons,
            ItemSize = new System.Drawing.Size(0, 1),
            SizeMode = TabSizeMode.Fixed
        };

        // Create navigation buttons
        var navigationPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 60,
            Padding = new Padding(10)
        };

        _btnPrevious = new Button
        {
            Text = "← Previous",
            Size = new System.Drawing.Size(100, 35),
            Location = new System.Drawing.Point(10, 12),
            Enabled = false
        };
        _btnPrevious.Click += BtnPrevious_Click;

        _btnNext = new Button
        {
            Text = "Next →",
            Size = new System.Drawing.Size(100, 35),
            Location = new System.Drawing.Point(120, 12)
        };
        _btnNext.Click += BtnNext_Click;

        _btnCancel = new Button
        {
            Text = "Exit",
            Size = new System.Drawing.Size(100, 35),
            Location = new System.Drawing.Point(870, 12)
        };
        _btnCancel.Click += (s, e) => this.Close();

        navigationPanel.Controls.Add(_btnPrevious);
        navigationPanel.Controls.Add(_btnNext);
        navigationPanel.Controls.Add(_btnCancel);

        // Create step tabs (store references for config reload)
        _step1Control = new Controls.Step1DataSourceControl(this);
        _step2Control = new Controls.Step2TaggingControl(this);
        var step3 = new Controls.Step3ProcessControl(this);
        var step4 = new Controls.Step4ResultsControl(this);

        _tabControl.TabPages.Add(new TabPage("Step 1: Data Source") { Controls = { _step1Control } });
        _tabControl.TabPages.Add(new TabPage("Step 2: Tagging Engine") { Controls = { _step2Control } });
        _tabControl.TabPages.Add(new TabPage("Step 3: Process") { Controls = { step3 } });
        _tabControl.TabPages.Add(new TabPage("Step 4: Results") { Controls = { step4 } });

        _step1Control.Dock = DockStyle.Fill;
        _step2Control.Dock = DockStyle.Fill;
        step3.Dock = DockStyle.Fill;
        step4.Dock = DockStyle.Fill;
        
        // Notify controls to load from session after they're initialized
        _step1Control.LoadConfiguration();
        _step2Control.LoadConfiguration();

        _tabControl.SelectedIndexChanged += TabControl_SelectedIndexChanged;

        // Add controls to form
        this.Controls.Add(_tabControl);
        this.Controls.Add(navigationPanel);

        UpdateNavigationButtons();
    }

    private void BtnPrevious_Click(object? sender, EventArgs e)
    {
        if (_tabControl.SelectedIndex > 0)
        {
            _tabControl.SelectedIndex--;
        }
    }

    private void BtnNext_Click(object? sender, EventArgs e)
    {
        if (_tabControl.SelectedIndex < _tabControl.TabPages.Count - 1)
        {
            _tabControl.SelectedIndex++;
        }
    }

    private void TabControl_SelectedIndexChanged(object? sender, EventArgs e)
    {
        UpdateNavigationButtons();
    }

    private void UpdateNavigationButtons()
    {
        _btnPrevious.Enabled = _tabControl.SelectedIndex > 0;
        _btnNext.Enabled = _tabControl.SelectedIndex < _tabControl.TabPages.Count - 1;

        if (_tabControl.SelectedIndex == _tabControl.TabPages.Count - 1)
        {
            _btnNext.Text = "Finish";
        }
        else
        {
            _btnNext.Text = "Next →";
        }
    }

    public void NavigateToStep(int stepIndex)
    {
        if (stepIndex >= 0 && stepIndex < _tabControl.TabPages.Count)
        {
            _tabControl.SelectedIndex = stepIndex;
        }
    }
    
    private void LoadSavedConfiguration()
    {
        try
        {
            var config = RegistryConfigService.Load();
            if (config != null)
            {
                _session = config;
            }
        }
        catch (Exception ex)
        {
            // Log but don't block - just use defaults
            LoggerFactory.GetLogger().LogError("Failed to load config", ex);
        }
    }
    
    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        try
        {
            RegistryConfigService.Save(_session);
        }
        catch (Exception ex)
        {
            // Log but don't block closing
            LoggerFactory.GetLogger().LogError("Failed to save config", ex);
        }
    }
}
