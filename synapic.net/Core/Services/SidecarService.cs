using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace synapic.net.Core.Services
{
    public class SidecarService
    {
        private readonly string _pythonPath;
        private readonly string _scriptPath;

        public event Action<int, string>? ProgressChanged;
        public event Action<string>? OutputReceived;

        public SidecarService(string scriptPath, string pythonPath = "python")
        {
            _scriptPath = scriptPath;
            _pythonPath = pythonPath;
        }

        public async Task RunSidecarAsync(string modelId, string outputDir)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _pythonPath,
                Arguments = $"\"{_scriptPath}\" --model_id \"{modelId}\" --output_dir \"{outputDir}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = startInfo };
            
            process.OutputDataReceived += (sender, e) =>
            {
                if (string.IsNullOrEmpty(e.Data)) return;
                ParseOutput(e.Data);
            };

            process.ErrorDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    OutputReceived?.Invoke($"ERROR: {e.Data}");
                }
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                throw new Exception($"Sidecar exited with code {process.ExitCode}");
            }
        }

        private void ParseOutput(string data)
        {
            OutputReceived?.Invoke(data);

            // Format: PROGRESS:50:Message
            // My python script outputs "PROGRESS:xx:Msg"
            // Wait, my python script: `print(f"PROGRESS:{message}")` where message itself is "xx:Msg" or just "Msg"?
            // Python: `log_progress("10:Initializing...")` -> "PROGRESS:10:Initializing..."
            
            var match = Regex.Match(data, @"PROGRESS:(\d+):(.*)");
            if (match.Success)
            {
                if (int.TryParse(match.Groups[1].Value, out int percent))
                {
                    ProgressChanged?.Invoke(percent, match.Groups[2].Value);
                }
            }
        }
    }
}
