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

            // Default CLIP/ViT normalization stats if not provided
            mean ??= new float[] { 0.5f, 0.5f, 0.5f };
            std ??= new float[] { 0.5f, 0.5f, 0.5f };

            // 1. Load Image (OpenCV loads as BGR)
            using var mat = Cv2.ImRead(imagePath, ImreadModes.Color);
            if (mat.Empty())
                throw new ArgumentException("Failed to decode image");

            // 2. Convert to RGB
            using var rgbMat = new Mat();
            Cv2.CvtColor(mat, rgbMat, ColorConversionCodes.BGR2RGB);

            // 3. Resize
            // Note: HuggingFace ViTImageProcessor usually resizes to (224, 224) directly if do_center_crop is False (default for some).
            // If do_center_crop is True, it usually resizes shortest edge to 256 then center crops.
            // For simplicity in Phase 1, we will force resize to target dimensions.
            using var resizedMat = new Mat();
            Cv2.Resize(rgbMat, resizedMat, new OpenCvSharp.Size(width, height), 0, 0, InterpolationFlags.Linear);

            // 4. Convert to Tensor and Normalize
            // OpenCvSharp Mat -> float array? Or manually iterate.
            // Efficient way:
            
            // Normalize: (pixel/255.0 - mean) / std
            // We can do this in OpenCV or TorchSharp.
            // Let's Convert to float 0-1 first
            using var floatMat = new Mat();
            resizedMat.ConvertTo(floatMat, MatType.CV_32FC3, 1.0 / 255.0);

            // Get bytes/floats
            var floatArray = new float[height * width * 3];
            // OpenCv stores typically as HWC (Height, Width, Channel) interleaved: R,G,B, R,G,B...
            System.Runtime.InteropServices.Marshal.Copy(floatMat.Data, floatArray, 0, floatArray.Length);

            // Create Tensor from array
            // TorchSharp expects simple flat array, assume it's default layout
            // But we need to permute from HWC to CHW (Channels, Height, Width)
            
            // Create a tensor of shape [H, W, C]
            var tensorHWC = torch.tensor(floatArray, new long[] { height, width, 3 });
            
            // Permute to [C, H, W] -> (2, 0, 1)
            var tensorCHW = tensorHWC.permute(2, 0, 1);

            // Normalize
            // tensor is now [3, H, W]
            // We need to normalize each channel.
            
            // Create mean/std tensors [3, 1, 1] for broadcasting
            using var meanTensor = torch.tensor(mean, new long[] { 3, 1, 1 });
            using var stdTensor = torch.tensor(std, new long[] { 3, 1, 1 });

            var normalized = (tensorCHW - meanTensor) / stdTensor;

            // Add batch dimension [1, 3, H, W]
            return normalized.unsqueeze(0);
        }
    }
}
