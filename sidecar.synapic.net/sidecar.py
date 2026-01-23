import argparse
import json
import os
import sys
import torch
from transformers import (
    AutoModelForImageClassification, 
    AutoConfig, 
    AutoImageProcessor,
    CLIPModel,
    CLIPProcessor,
    BlipForConditionalGeneration,
    BlipProcessor
)

def log_progress(message):
    print(f"PROGRESS:{message}")
    sys.stdout.flush()

def main():
    parser = argparse.ArgumentParser(description='Synapic Sidecar')
    parser.add_argument('--model_id', type=str, required=True, help='Hugging Face model ID')
    parser.add_argument('--output_dir', type=str, required=True, help='Output directory')
    parser.add_argument('--task', type=str, default='classification', help='Task type: classification, clip, captioning')
    
    args = parser.parse_args()
    
    model_id = args.model_id
    output_dir = args.output_dir
    task = args.task.lower()
    
    if not os.path.exists(output_dir):
        os.makedirs(output_dir)
        
    print(f"Starting processing for {model_id} (Task: {task})...")
    log_progress("10:Initializing...")

    try:
        # 1. Download/Load Model & Processor
        log_progress("20:Downloading model configuration...")
        config = AutoConfig.from_pretrained(model_id)
        
        model = None
        processor = None
        
        log_progress("40:Downloading processor...")
        
        if task == 'clip':
            model = CLIPModel.from_pretrained(model_id, config=config, torch_dtype=torch.float32)
            processor = CLIPProcessor.from_pretrained(model_id)
            # Save Tokenizer
            processor.tokenizer.save_pretrained(output_dir)
            
        elif task == 'captioning':
             model = BlipForConditionalGeneration.from_pretrained(model_id, config=config, torch_dtype=torch.float32)
             processor = BlipProcessor.from_pretrained(model_id)
             # Save Tokenizer
             processor.tokenizer.save_pretrained(output_dir)
             
        else: # classification
            model = AutoModelForImageClassification.from_pretrained(model_id, config=config, torch_dtype=torch.float32)
            processor = AutoImageProcessor.from_pretrained(model_id)

        model.eval()
        
        # 2. Extract Metadata
        log_progress("50:Extracting metadata...")
        
        # Labels (mostly for classification)
        if hasattr(config, 'id2label') and config.id2label:
            labels = config.id2label
            # Ensure keys are integers
            labels = {int(k): v for k, v in labels.items()}
            
            # Save labels
            labels_path = os.path.join(output_dir, "labels.json")
            with open(labels_path, "w") as f:
                json.dump(labels, f, indent=2)
        
        # Extract normalization stats and size
        # Processor attributes vary by type
        image_mean = [0.5, 0.5, 0.5]
        image_std = [0.5, 0.5, 0.5]
        size = {"height": 224, "width": 224}

        if hasattr(processor, 'image_mean'):
            image_mean = processor.image_mean
        elif hasattr(processor, 'feature_extractor') and hasattr(processor.feature_extractor, 'image_mean'):
             image_mean = processor.feature_extractor.image_mean

        if hasattr(processor, 'image_std'):
            image_std = processor.image_std
        elif hasattr(processor, 'feature_extractor') and hasattr(processor.feature_extractor, 'image_std'):
             image_std = processor.feature_extractor.image_std
             
        if hasattr(processor, 'size'):
             size = processor.size
        elif hasattr(processor, 'feature_extractor') and hasattr(processor.feature_extractor, 'size'):
             size = processor.feature_extractor.size
        
        # Check if size is dict or int
        if isinstance(size, int):
            height = width = size
        else:
            height = size.get("height", 224)
            width = size.get("width", 224)
            
        model_config = {
            "model_id": model_id,
            "task": task,
            "image_mean": image_mean,
            "image_std": image_std,
            "input_size": [3, height, width]
        }
        
        config_path = os.path.join(output_dir, "config.json")
        with open(config_path, "w") as f:
            json.dump(model_config, f, indent=2)
            
        # 3. Trace Model
        log_progress("70:Tracing model (JIT)...")
        
        traced_model = None
        
        if task == 'clip':
             # For CLIP, we trace the image encoder to get features
             class ClipImageWrapper(torch.nn.Module):
                def __init__(self, model):
                    super().__init__()
                    self.model = model
                def forward(self, x):
                    return self.model.get_image_features(pixel_values=x)
             
             wrapped_model = ClipImageWrapper(model).eval()
             dummy_input = torch.randn(1, 3, height, width)
             traced_model = torch.jit.trace(wrapped_model, dummy_input)

        elif task == 'captioning':
             log_progress("70:Tracing BLIP components...")
             
             # 1. Trace Vision Model
             # Wraps the visual encoder
             class VisionWrapper(torch.nn.Module):
                 def __init__(self, model):
                     super().__init__()
                     self.model = model.vision_model
                 def forward(self, pixel_values):
                     # Returns last_hidden_state
                     return self.model(pixel_values)[0]

             vision_wrapper = VisionWrapper(model).eval()
             dummy_image = torch.randn(1, 3, height, width)
             
             # Trace Vision
             log_progress("75:Tracing Vision Encoder...")
             traced_vision = torch.jit.trace(vision_wrapper, dummy_image)
             traced_vision.save(os.path.join(output_dir, "vision_model.pt"))
             
             # Get shape for Text Decoder input
             with torch.no_grad():
                image_embeds = vision_wrapper(dummy_image)
             
             # 2. Trace Text Decoder
             # Wraps the text generation decoder
             class TextDecoderWrapper(torch.nn.Module):
                 def __init__(self, model):
                     super().__init__()
                     self.model = model.text_decoder
                 def forward(self, input_ids, encoder_hidden_states):
                     # We only need logits for the next token prediction
                     # Using dummy attention mask (all 1s) implicitly or letting model handle it
                     return self.model(input_ids=input_ids, encoder_hidden_states=encoder_hidden_states).logits
            
             text_wrapper = TextDecoderWrapper(model).eval()
             
             # Dummy text input: Batch=1, Seq=5 (variable length simulation)
             # BERT vocab is ~30522, using small integers
             dummy_input_ids = torch.randint(0, 1000, (1, 5), dtype=torch.long)
             
             log_progress("85:Tracing Text Decoder...")
             # Tracing with tuple of inputs
             traced_decoder = torch.jit.trace(text_wrapper, (dummy_input_ids, image_embeds))
             traced_decoder.save(os.path.join(output_dir, "text_decoder.pt"))
             
             # Set to None so we don't try to save 'model.pt' at the end
             traced_model = None 

        else: # Classification
            class TracingWrapper(torch.nn.Module):
                def __init__(self, model):
                    super().__init__()
                    self.model = model
                def forward(self, x):
                    # Ensure we only get logits
                    return self.model(x).logits

            wrapped_model = TracingWrapper(model).eval()
            dummy_input = torch.randn(1, 3, height, width)
            traced_model = torch.jit.trace(wrapped_model, dummy_input)
        
        if traced_model:
            model_path = os.path.join(output_dir, "model.pt")
            log_progress("90:Saving TorchScript model...")
            traced_model.save(model_path)
        else:
             log_progress("90:Skipped Tracing (or failed)...")
        
        log_progress("100:Done")
        print(f"Successfully finished for {output_dir}")
        
    except Exception as e:
        print(f"ERROR: {str(e)}", file=sys.stderr)
        # sys.exit(1) # Don't exit on error so we can see output? No, standard practice is exit 1.
        sys.exit(1)

if __name__ == "__main__":
    main()
