using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;
using synapic.net.Core.ML;
using synapic.net.Core.Services;
using synapic.net.Infrastructure.Logging;

namespace synapic.net
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // To run the console test, uncomment the line below and change return type to async Task
            // await RunConsoleTest();
            
            // To test the processing pipeline, uncomment the line below and change return type to async Task
            // await TestProcessingPipeline();

            System.Windows.Forms.Application.SetHighDpiMode(System.Windows.Forms.HighDpiMode.SystemAware);
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            System.Windows.Forms.Application.Run(new UI.MainForm());
        }

        static async Task RunConsoleTest()
        {
            Console.WriteLine("Synapic .NET Phase 1: The Bridge");
            Console.WriteLine("================================");

            // Paths
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var modelDir = Path.Combine(baseDir, "models", "vit-base");
            var sidecarScript = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "sidecar.synapic.net", "sidecar.py")); // Relative to bin/Debug/net8.0
            
            // Adjust sidecar path if needed based on typical VS structure
            // Executing in bin\Debug\net8.0-windows
            // Project root is up 3 levels.
            // Solution root is up 4 levels.
            // sidecar is in sidecar.synapic.net folder next to synapic.net folder.
            
            // Let's verify paths at runtime
            if (!File.Exists(sidecarScript))
            {
               // Try standard repo layout
               sidecarScript = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "..", "sidecar.synapic.net", "sidecar.py"));
            }
            
            Console.WriteLine($"Sidecar Script: {sidecarScript}");
            
            // 1. Download Sample Image
            var imagePath = Path.Combine(baseDir, "test_cat.jpg");
            if (!File.Exists(imagePath))
            {
                Console.WriteLine("Downloading sample image...");
                using var client = new HttpClient();
                // Standard cat image
                var bytes = await client.GetByteArrayAsync("http://images.cocodataset.org/val2017/000000039769.jpg");
                await File.WriteAllBytesAsync(imagePath, bytes);
            }
            Console.WriteLine($"Test Image: {imagePath}");

            // 2. Run Sidecar
            if (!File.Exists(Path.Combine(modelDir, "model.pt")))
            {
                Console.WriteLine("Model not found. Running Sidecar...");
                var sidecar = new SidecarService(sidecarScript);
                sidecar.ProgressChanged += (p, m) => Console.Write($"\rDownloading/Tracing: {p}% - {m}       ");
                sidecar.OutputReceived += (l) => { if (l.StartsWith("ERROR")) Console.WriteLine($"\n{l}"); };

                try 
                {
                    await sidecar.RunSidecarAsync("google/vit-base-patch16-224", modelDir);
                    Console.WriteLine("\nSidecar completed successfully.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"\nSidecar failed: {ex.Message}");
                    return;
                }
            }
            else
            {
                Console.WriteLine("Model already exists. Skipping Sidecar.");
            }

            // 3. Inference
            Console.WriteLine("Loading Model...");
            try
            {
                using var engine = new InferenceEngine(modelDir);
                engine.Load();
                
                Console.WriteLine("Running Inference...");
                var predictions = engine.Predict(imagePath);
                
                Console.WriteLine("\nResults:");
                foreach (var p in predictions)
                {
                    Console.WriteLine($"{p.Label}: {p.Confidence:P2}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Inference Failed: {ex}");
            }

            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }

        /// <summary>
        /// Test method for the processing pipeline (Phase 2)
        /// Uncomment in Main() to test before UI is ready
        /// </summary>
        static async Task TestProcessingPipeline()
        {
            var orchestrator = CreateTestOrchestrator();
            
            var session = new Application.Configuration.SessionConfig
            {
                DataSource = new Application.Configuration.DataSourceConfig
                {
                    Type = Domain.Enums.DataSourceType.Local,
                    LocalPath = @"C:\Users\Dean\source\repos\synapic.net\synapic.net\bin\Debug\net10.0-windows",  // Change to your test folder
                    LocalRecursive = false
                },
                Engine = new Application.Configuration.EngineConfig
                {
                    Provider = Domain.Enums.InferenceProvider.Local,
                    ModelId = "vit-base",  // Name of folder in models/
                    Task = Domain.Enums.ModelTask.ImageClassification,
                    ConfidenceThreshold = 10,
                    Device = "cpu"
                }
            };

            Console.WriteLine("=== Synapic .NET Phase 2 Test ===\n");
            
            var results = await orchestrator.ProcessAsync(
                session,
                onLog: msg => Console.WriteLine(msg),
                onProgress: new Progress<(int current, int total, float percentage)>(
                    p => Console.WriteLine($"Progress: {p.current}/{p.total} ({p.percentage:P0})")),
                CancellationToken.None);

            Console.WriteLine($"\n=== Test Complete ===");
            Console.WriteLine($"Total: {results.Count}");
            Console.WriteLine($"Succeeded: {results.Count(r => r.Status == Domain.Enums.ProcessingStatus.Success)}");
            Console.WriteLine($"Failed: {results.Count(r => r.Status == Domain.Enums.ProcessingStatus.Failed)}");
        }

        static Application.Services.ProcessingOrchestrator CreateTestOrchestrator()
        {
            var dataSourceProvider = new Infrastructure.DataSources.LocalFileSystemProvider();
            var inferenceEngine = new Infrastructure.Inference.LocalTorchSharpEngine();
            var tagExtractor = new Infrastructure.ImageProcessing.TagExtractor();
            var metadataWriter = new Infrastructure.Metadata.BasicMetadataWriter();

            return new Application.Services.ProcessingOrchestrator(
                dataSourceProvider,
                inferenceEngine,
                tagExtractor,
                metadataWriter);
        }
    }
}
