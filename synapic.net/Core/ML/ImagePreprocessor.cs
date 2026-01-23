using OpenCvSharp;
using TorchSharp;
using System;
using System.IO;

namespace synapic.net.Core.ML
{
    public static class ImagePreprocessor
    {
        public static torch.Tensor Preprocess(string imagePath, int height = 224, int width = 224, float[]? mean = null, float[]? std = null)
        {
            if (!File.Exists(imagePath))
                throw new FileNotFoundException($"Image not found: {imagePath}");

            // Load Image
            using var mat = Cv2.ImRead(imagePath, ImreadModes.Color);
            if (mat.Empty())
                throw new ArgumentException("Failed to decode image");

            // Convert to RGB
            using var rgbMat = new Mat();
            Cv2.CvtColor(mat, rgbMat, ColorConversionCodes.BGR2RGB);

            // Resize
            using var resizedMat = new Mat();
            Cv2.Resize(rgbMat, resizedMat, new OpenCvSharp.Size(width, height), 0, 0, InterpolationFlags.Linear);

            // Convert to float 0-1
            using var floatMat = new Mat();
            resizedMat.ConvertTo(floatMat, MatType.CV_32FC3, 1.0 / 255.0);

            // Get bytes/floats
            var floatArray = new float[height * width * 3];
            System.Runtime.InteropServices.Marshal.Copy(floatMat.Data, floatArray, 0, floatArray.Length);

            // Create Tensor [H, W, C]
            using var tensorHWC = torch.tensor(floatArray, new long[] { height, width, 3 });
            
            // Permute to [C, H, W]
            var tensorCHW = tensorHWC.permute(2, 0, 1);

            // Normalize if mean/std provided
            if (mean != null && std != null)
            {
                using var meanTensor = torch.tensor(mean, new long[] { 3, 1, 1 });
                using var stdTensor = torch.tensor(std, new long[] { 3, 1, 1 });
                tensorCHW = (tensorCHW - meanTensor) / stdTensor;
            }

            // Add batch dimension [1, 3, H, W]
            return tensorCHW.unsqueeze(0);
        }
    }
}
