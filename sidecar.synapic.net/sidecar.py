import argparse
import json
import os
import sys
import torch
from transformers import AutoModelForImageClassification, AutoConfig, ViTImageProcessor

def log_progress(message):
    print(f"PROGRESS:{message}")
    sys.stdout.flush()

def main():
    parser = argparse.ArgumentParser(description='Synapic Sidecar')
    parser.add_argument('--model_id', type=str, required=True, help='Hugging Face model ID')
    parser.add_argument('--output_dir', type=str, required=True, help='Output directory')
    parser.add_argument('--task', type=str, default='classification', help='Task type')
    
    args = parser.parse_args()
    
    model_id = args.model_id
    output_dir = args.output_dir
    
    if not os.path.exists(output_dir):
        os.makedirs(output_dir)
        
    print(f"Starting processing for {model_id}...")
    log_progress("10:Initializing...")

    try:
        # 1. Download/Load Model
        log_progress("20:Downloading model configuration...")
        config = AutoConfig.from_pretrained(model_id)
        
        log_progress("30:Downloading model weights...")
        model = AutoModelForImageClassification.from_pretrained(model_id, config=config, torch_dtype=torch.float32)
        model.eval()
        
        log_progress("40:Downloading processor...")
        processor = ViTImageProcessor.from_pretrained(model_id)
        
        # 2. Extract Metadata
        log_progress("50:Extracting metadata...")
        labels = config.id2label
        # Ensure keys are integers
        labels = {int(k): v for k, v in labels.items()}
        
        # Save labels
        labels_path = os.path.join(output_dir, "labels.json")
        with open(labels_path, "w") as f:
            json.dump(labels, f, indent=2)
            
        # Extract normalization stats
        # Default to standard ImageNet stats if not present (common for ViT)
        image_mean = getattr(processor, 'image_mean', [0.5, 0.5, 0.5])
        image_std = getattr(processor, 'image_std', [0.5, 0.5, 0.5])
        size = getattr(processor, 'size', {"height": 224, "width": 224})
        
        # Check if size is dict or int
        if isinstance(size, int):
            height = width = size
        else:
            height = size.get("height", 224)
            width = size.get("width", 224)
            
        model_config = {
            "model_id": model_id,
            "image_mean": image_mean,
            "image_std": image_std,
            "input_size": [3, height, width]
        }
        
        config_path = os.path.join(output_dir, "config.json")
        with open(config_path, "w") as f:
            json.dump(model_config, f, indent=2)
            
        # 3. Trace Model
        log_progress("70:Tracing model (JIT)...")
        
        # Wrapper to return value instead of dict
        class TracingWrapper(torch.nn.Module):
            def __init__(self, model):
                super().__init__()
                self.model = model
            def forward(self, x):
                # Ensure we only get logits
                return self.model(x).logits

        wrapped_model = TracingWrapper(model).eval()

        # Create dummy input
        dummy_input = torch.randn(1, 3, height, width)
        
        # Trace
        traced_model = torch.jit.trace(wrapped_model, dummy_input)
        
        # Optimize for mobile/desktop (optional but good)
        # traced_model = torch.utils.mobile_optimizer.optimize_for_mobile(traced_model) 
        # Note: torch.jit.trace is usually enough for TorchSharp loading.
        
        model_path = os.path.join(output_dir, "model.pt")
        log_progress("90:Saving TorchScript model...")
        traced_model.save(model_path)
        
        log_progress("100:Done")
        print(f"Successfully saved to {output_dir}")
        
    except Exception as e:
        print(f"ERROR: {str(e)}", file=sys.stderr)
        sys.exit(1)

if __name__ == "__main__":
    main()
