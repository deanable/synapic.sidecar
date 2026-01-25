using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using synapic.net.Domain.Enums;

namespace synapic.net.UI.Controls;

/// <summary>
/// Step 2: Tagging Engine Configuration (Local inference only for now)
/// Task type is auto-detected from model config.json
/// </summary>
public partial class Step2TaggingControl : UserControl
{
    private readonly MainForm _mainForm;
    private ComboBox _cmbModelId;
    private TrackBar _trackConfidence;
    private Label _lblConfidenceValue;
    private ComboBox _cmbDevice;
    private TextBox _txtModelsPath;

    public Step2TaggingControl(MainForm mainForm)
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
            Text = "Configure Tagging Engine",
            Font = new System.Drawing.Font("Segoe UI", 16, System.Drawing.FontStyle.Bold),
            Location = new System.Drawing.Point(20, 20),
            Size = new System.Drawing.Size(400, 35)
        };

        // Provider (hardcoded to Local for now)
        var lblProvider = new Label
        {
            Text = "Provider: Local (TorchSharp)",
            Location = new System.Drawing.Point(20, 80),
            Size = new System.Drawing.Size(300, 20),
            Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold)
        };

        // Models folder path
        var lblModelsPath = new Label
        {
            Text = "Models Folder:",
            Location = new System.Drawing.Point(20, 115),
            Size = new System.Drawing.Size(100, 20)
        };

        _txtModelsPath = new TextBox
        {
            Location = new System.Drawing.Point(20, 140),
            Size = new System.Drawing.Size(400, 25),
            ReadOnly = true,
            BackColor = System.Drawing.Color.White
        };

        var btnBrowseModels = new Button
        {
            Text = "Browse...",
            Location = new System.Drawing.Point(430, 139),
            Size = new System.Drawing.Size(80, 27)
        };
        btnBrowseModels.Click += BtnBrowseModels_Click;

        // Model selection
        var lblModel = new Label
        {
            Text = "Model:",
            Location = new System.Drawing.Point(20, 180),
            Size = new System.Drawing.Size(100, 20)
        };

        _cmbModelId = new ComboBox
        {
            Location = new System.Drawing.Point(20, 205),
            Size = new System.Drawing.Size(300, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        LoadAvailableModels();

        var btnBrowseHF = new Button
        {
            Text = "Browse HF Models...",
            Location = new System.Drawing.Point(330, 204),
            Size = new System.Drawing.Size(140, 27)
        };
        btnBrowseHF.Click += BtnBrowseHF_Click;

        // NOTE: Task Type removed - auto-detected from model config.json

        // Confidence threshold
        var lblConfidence = new Label
        {
            Text = "Confidence Threshold:",
            Location = new System.Drawing.Point(20, 245),
            Size = new System.Drawing.Size(200, 20)
        };

        _trackConfidence = new TrackBar
        {
            Location = new System.Drawing.Point(20, 270),
            Size = new System.Drawing.Size(300, 45),
            Minimum = 1,
            Maximum = 100,
            Value = 50,
            TickFrequency = 10
        };
        _trackConfidence.ValueChanged += (s, e) =>
        {
            _lblConfidenceValue.Text = $"{_trackConfidence.Value}%";
            SaveConfiguration();
        };

        _lblConfidenceValue = new Label
        {
            Text = "50%",
            Location = new System.Drawing.Point(330, 280),
            Size = new System.Drawing.Size(50, 20),
            Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold)
        };

        // Device selection
        var lblDevice = new Label
        {
            Text = "Device:",
            Location = new System.Drawing.Point(20, 330),
            Size = new System.Drawing.Size(100, 20)
        };

        _cmbDevice = new ComboBox
        {
            Location = new System.Drawing.Point(20, 355),
            Size = new System.Drawing.Size(150, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cmbDevice.Items.AddRange(new object[] { "CPU", "CUDA (GPU)" });
        _cmbDevice.SelectedIndex = 0;

        // Help text
        var lblHelp = new Label
        {
            Text = "Lower threshold = more tags (less strict)\nHigher threshold = fewer tags (more strict)",
            Location = new System.Drawing.Point(20, 395),
            Size = new System.Drawing.Size(400, 40),
            Font = new System.Drawing.Font("Segoe UI", 8, System.Drawing.FontStyle.Italic),
            ForeColor = System.Drawing.Color.Gray
        };

        // Add controls (Task Type controls removed)
        this.Controls.Add(lblTitle);
        this.Controls.Add(lblProvider);
        this.Controls.Add(lblModelsPath);
        this.Controls.Add(_txtModelsPath);
        this.Controls.Add(btnBrowseModels);
        this.Controls.Add(lblModel);
        this.Controls.Add(_cmbModelId);
        this.Controls.Add(btnBrowseHF);
        this.Controls.Add(lblConfidence);
        this.Controls.Add(_trackConfidence);
        this.Controls.Add(_lblConfidenceValue);
        this.Controls.Add(lblDevice);
        this.Controls.Add(_cmbDevice);
        this.Controls.Add(lblHelp);

        // Load saved configuration
        LoadConfiguration();

        // Wire up change events (Task Type event removed)
        _cmbModelId.SelectedIndexChanged += (s, e) => SaveConfiguration();
        _cmbDevice.SelectedIndexChanged += (s, e) => SaveConfiguration();
    }

    private void BtnBrowseModels_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select the folder containing your models",
            ShowNewFolderButton = false
        };

        // Set initial directory if we have a saved path
        if (!string.IsNullOrEmpty(_mainForm.Session.Engine.ModelsPath) && Directory.Exists(_mainForm.Session.Engine.ModelsPath))
        {
            dialog.SelectedPath = _mainForm.Session.Engine.ModelsPath;
        }

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            _txtModelsPath.Text = dialog.SelectedPath;
            _mainForm.Session.Engine.ModelsPath = dialog.SelectedPath;
            LoadAvailableModels();
            SaveConfiguration();
        }
    }

    private void BtnBrowseHF_Click(object? sender, EventArgs e)
    {
        try
        {
            // Get path to Python model browser
            var sidecarPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "sidecar.synapic.net", "model_browser_gui.py");
            var fullPath = Path.GetFullPath(sidecarPath);

            if (!File.Exists(fullPath))
            {
                MessageBox.Show("Model browser not found. Please ensure sidecar.synapic.net is in the solution.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Launch Python GUI
            var startInfo = new ProcessStartInfo
            {
                FileName = "python",
                Arguments = $"\"{fullPath}\"",
                UseShellExecute = false,
                CreateNoWindow = false
            };

            Process.Start(startInfo);

            // Refresh model list after a delay (user might download models)
            MessageBox.Show("Model browser launched. Click OK after downloading models to refresh the list.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadAvailableModels();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to launch model browser: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadAvailableModels()
    {
        _cmbModelId.Items.Clear();

        try
        {
            string modelsDir;

            // Use custom path if set, otherwise use default
            if (!string.IsNullOrEmpty(_mainForm.Session.Engine.ModelsPath))
            {
                modelsDir = _mainForm.Session.Engine.ModelsPath;
            }
            else
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                modelsDir = Path.Combine(baseDir, "models");
            }

            if (Directory.Exists(modelsDir))
            {
                var modelFolders = Directory.GetDirectories(modelsDir)
                    .Select(d => new
                    {
                        Path = d,
                        Name = Path.GetFileName(d),
                        // Convert org--model-name to org/model-name for display
                        DisplayName = Path.GetFileName(d).Replace("--", "/")
                    })
                    .ToArray();

                if (modelFolders.Length > 0)
                {
                    foreach (var folder in modelFolders)
                    {
                        _cmbModelId.Items.Add(folder.DisplayName);
                    }
                    _cmbModelId.SelectedIndex = 0;
                }
                else
                {
                    _cmbModelId.Items.Add("(No models found)");
                    _cmbModelId.SelectedIndex = 0;
                }
            }
            else
            {
                _cmbModelId.Items.Add("(models folder not found)");
                _cmbModelId.SelectedIndex = 0;
            }
        }
        catch
        {
            _cmbModelId.Items.Add("(Error loading models)");
            _cmbModelId.SelectedIndex = 0;
        }
    }

    /// <summary>
    /// Load configuration from session into UI controls
    /// </summary>
    public void LoadConfiguration()
    {
        // Load models path
        if (!string.IsNullOrEmpty(_mainForm.Session.Engine.ModelsPath))
        {
            _txtModelsPath.Text = _mainForm.Session.Engine.ModelsPath;
        }
        else
        {
            _txtModelsPath.Text = "(using default: bin/Debug/models)";
        }

        // Load model selection - convert org/model-name to org--model-name for matching
        if (!string.IsNullOrEmpty(_mainForm.Session.Engine.ModelId))
        {
            // Try exact match first
            var index = _cmbModelId.FindStringExact(_mainForm.Session.Engine.ModelId);
            if (index >= 0)
            {
                _cmbModelId.SelectedIndex = index;
            }
            else
            {
                // Try converting slashes to dashes
                var convertedName = _mainForm.Session.Engine.ModelId.Replace("--", "/");
                index = _cmbModelId.FindStringExact(convertedName);
                if (index >= 0) _cmbModelId.SelectedIndex = index;
            }
        }

        // Task type is auto-detected, no UI control needed
        _trackConfidence.Value = _mainForm.Session.Engine.ConfidenceThreshold;
        _lblConfidenceValue.Text = $"{_trackConfidence.Value}%";
        _cmbDevice.SelectedIndex = _mainForm.Session.Engine.Device == "cuda" ? 1 : 0;
    }

    private void SaveConfiguration()
    {
        _mainForm.Session.Engine.Provider = InferenceProvider.Local;
        
        // Convert display name (org/model-name) back to folder name (org--model-name) for storage
        var selectedItem = _cmbModelId.SelectedItem?.ToString() ?? "";
        _mainForm.Session.Engine.ModelId = selectedItem.Replace("/", "--");
        
        // Task type will be auto-detected during InitializeAsync, keep current value
        _mainForm.Session.Engine.ConfidenceThreshold = _trackConfidence.Value;
        _mainForm.Session.Engine.Device = _cmbDevice.SelectedIndex == 1 ? "cuda" : "cpu";
    }
}
