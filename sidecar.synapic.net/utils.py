"""
Utility functions for model browser
"""
import os
import shutil
from pathlib import Path
from typing import List

def cleanup_hf_cache(model_dir: Path) -> tuple[int, List[str]]:
    """
    Clean up HuggingFace cache files after TorchScript conversion.
    Keeps only essential files: .pt, config.json, labels.json, vocab.txt
    
    Args:
        model_dir: Path to model directory
    
    Returns:
        Tuple of (bytes_freed, list of deleted files)
    """
    # Files to keep
    keep_extensions = {'.pt', '.json'}
    keep_files = {'config.json', 'labels.json', 'vocab.txt', 'tokenizer.json'}
    
    # Track what we delete
    deleted_files = []
    bytes_freed = 0
    
    try:
        for item in model_dir.iterdir():
            should_delete = False
            
            if item.is_file():
                # Keep .pt files, config.json, labels.json, vocab.txt
                if item.suffix not in keep_extensions and item.name not in keep_files:
                    should_delete = True
                # Delete large model files (.bin, .safetensors, etc.)
                elif item.suffix in {'.bin', '.safetensors', '.h5', '.ckpt', '.pth'}:
                    should_delete = True
            elif item.is_dir():
                # Delete cache directories
                if item.name in {'.git', '__pycache__', '.cache'}:
                    should_delete = True
            
            if should_delete:
                size = item.stat().st_size if item.is_file() else sum(
                    f.stat().st_size for f in item.rglob('*') if f.is_file()
                )
                bytes_freed += size
                deleted_files.append(item.name)
                
                if item.is_file():
                    item.unlink()
                else:
                    shutil.rmtree(item)
        
        return bytes_freed, deleted_files
    
    except Exception as e:
        print(f"Error during cleanup: {e}")
        return bytes_freed, deleted_files

def format_bytes(bytes_count: int) -> str:
    """Format bytes as human-readable string"""
    for unit in ['B', 'KB', 'MB', 'GB']:
        if bytes_count < 1024.0:
            return f"{bytes_count:.1f} {unit}"
        bytes_count /= 1024.0
    return f"{bytes_count:.1f} TB"
