"""
HuggingFace API Client for Model Browser
Handles searching, downloading, and managing HuggingFace models with accurate size retrieval
"""
import os
from pathlib import Path
from typing import List, Dict, Optional, Callable
from dataclasses import dataclass
from huggingface_hub import HfApi, hf_hub_download, snapshot_download, list_repo_files
from huggingface_hub.utils import RepositoryNotFoundError, HfHubHTTPError
import requests
from concurrent.futures import ThreadPoolExecutor, as_completed

@dataclass
class ModelInfo:
    """Model information from HuggingFace"""
    model_id: str
    author: str
    model_name: str
    downloads: int
    likes: int
    task: str
    pipeline_tag: Optional[str]
    library_name: Optional[str]
    model_size: Optional[int]  # in bytes
    is_downloaded: bool = False
    local_path: Optional[str] = None
    
    @property
    def display_name(self) -> str:
        """Friendly display name"""
        return self.model_id
    
    @property
    def folder_name(self) -> str:
        """Folder name for local storage: {author}--{model_name}"""
        return self.model_id.replace('/', '--')
    
    @property
    def size_mb(self) -> str:
        """Human-readable size"""
        if self.model_size:
            mb = self.model_size / (1024 * 1024)
            if mb < 1024:
                return f"{mb:.0f} MB"
            else:
                gb = mb / 1024
                return f"{gb:.1f} GB"
        return "Unknown"

class HFModelClient:
    """Client for interacting with HuggingFace Hub"""
    
    # Model type filters mapped to pipeline tags and architectures
    MODEL_TYPE_FILTERS = {
        "all": None,
        "blip": ["image-to-text", "image-text-to-text"],
        "clip": ["zero-shot-image-classification", "feature-extraction"],
        "vit": ["image-classification"],
        "llava": ["image-text-to-text"],
        "resnet": ["image-classification"],
        "efficientnet": ["image-classification"]
    }
    
    def __init__(self, api_key: Optional[str] = None):
        self.api = HfApi(token=api_key)
        self.api_key = api_key
    
    def _fetch_remote_size(self, url: str) -> int:
        """Fetch file size using HEAD request"""
        try:
            resp = requests.head(url, timeout=10, allow_redirects=True)
            resp.raise_for_status()
            return int(resp.headers.get("content-length", 0))
        except Exception:
            return 0
    
    def _get_model_size(self, model_id: str) -> int:
        """Get total model size by listing all files and summing their sizes"""
        try:
            # List all files in the repository
            files = list_repo_files(repo_id=model_id, revision="main", token=self.api_key)
            
            # Get file info from HF API
            model_info = self.api.model_info(model_id)
            total_size = 0
            
            # Try to get sizes from siblings (file list with metadata)
            if hasattr(model_info, 'siblings') and model_info.siblings:
                for sibling in model_info.siblings:
                    if hasattr(sibling, 'size') and sibling.size:
                        total_size += sibling.size
                    elif hasattr(sibling, 'rfilename'):
                        # Fallback: construct URL and do HEAD request
                        url = f"https://huggingface.co/{model_id}/resolve/main/{sibling.rfilename}"
                        total_size += self._fetch_remote_size(url)
            else:
                # Fallback: use HEAD requests for each file
                urls = [f"https://huggingface.co/{model_id}/resolve/main/{fn}" for fn in files]
                # Parallel HEAD requests for speed
                with ThreadPoolExecutor(max_workers=8) as executor:
                    futures = {executor.submit(self._fetch_remote_size, url): url for url in urls}
                    for future in as_completed(futures):
                        total_size += future.result()
            
            return total_size
        except Exception as e:
            print(f"Error getting model size for {model_id}: {e}")
            return 0
    
    def search_models(
        self,
        query: str = "",
        filter_type: str = "all",
        sort_by: str = "downloads",
        limit: int = 100
    ) -> List[ModelInfo]:
        """
        Search for models on HuggingFace Hub
        
        Args:
            query: Search query string
            filter_type: Model type filter (all, blip, clip, vit, llava, etc.)
            sort_by: Sort criteria (downloads, likes, recent)
            limit: Maximum number of results
        
        Returns:
            List of ModelInfo objects
        """
        try:
            # Determine pipeline tags for filter
            pipeline_tags = self.MODEL_TYPE_FILTERS.get(filter_type)
            
            # Build search parameters
            search_params = {
                "limit": limit,
                "sort": sort_by if sort_by in ["downloads", "likes", "trending"] else "downloads",
                "direction": -1,  # Descending
                "task": "image-classification" if filter_type == "all" else None
            }
            
            # Add filter for specific model types
            if filter_type != "all" and pipeline_tags:
                search_params["pipeline_tag"] = pipeline_tags[0] if len(pipeline_tags) == 1 else None
            
            # Search with query if provided
            if query:
                search_params["search"] = query
            
            # Execute search
            models = self.api.list_models(**{k: v for k, v in search_params.items() if v is not None})
            
            # Convert to ModelInfo objects
            model_list = []
            for model in models:
                # Parse model ID
                parts = model.modelId.split('/')
                author = parts[0] if len(parts) > 1 else "unknown"
                model_name = parts[1] if len(parts) > 1 else parts[0]
                
                # Determine task
                task = self._determine_task(model)
                
                # Get model size (this will be slow, so we'll do it lazily)
                # For now, set to None and calculate on-demand
                model_size = None
                
                model_info = ModelInfo(
                    model_id=model.modelId,
                    author=author,
                    model_name=model_name,
                    downloads=getattr(model, 'downloads', 0) or 0,
                    likes=getattr(model, 'likes', 0) or 0,
                    task=task,
                    pipeline_tag=getattr(model, 'pipeline_tag', None),
                    library_name=getattr(model, 'library_name', None),
                    model_size=model_size
                )
                
                model_list.append(model_info)
            
            return model_list
            
        except Exception as e:
            print(f"Error searching models: {e}")
            return []
    
    def get_model_size_async(self, model_id: str, callback: Optional[Callable[[int], None]] = None) -> None:
        """Get model size asynchronously and call callback with result"""
        def _fetch():
            size = self._get_model_size(model_id)
            if callback:
                callback(size)
        
        import threading
        threading.Thread(target=_fetch, daemon=True).start()
    
    def _determine_task(self, model) -> str:
        """Determine task type from model metadata"""
        pipeline_tag = getattr(model, 'pipeline_tag', None)
        
        if pipeline_tag:
            task_map = {
                "image-classification": "Image Classification",
                "zero-shot-image-classification": "Zero-Shot Classification",
                "image-to-text": "Image to Text",
                "image-text-to-text": "Image-Text to Text (VLM)",
                "feature-extraction": "Feature Extraction"
            }
            return task_map.get(pipeline_tag, pipeline_tag.replace('-', ' ').title())
        
        return "Unknown"
    
    def download_model(
        self,
        model_id: str,
        output_dir: str,
        progress_callback: Optional[Callable[[str, int, int], None]] = None
    ) -> bool:
        """
        Download a model from HuggingFace Hub with progress tracking
        
        Args:
            model_id: HuggingFace model ID (e.g., "Salesforce/blip-image-captioning-base")
            output_dir: Local directory to save model
            progress_callback: Optional callback(message, current, total)
        
        Returns:
            True if successful, False otherwise
        """
        try:
            if progress_callback:
                progress_callback("Starting download...", 0, 100)
            
            # Create output directory
            os.makedirs(output_dir, exist_ok=True)
            
            if progress_callback:
                progress_callback("Downloading model files...", 30, 100)
            
            # Download entire model repository
            snapshot_download(
                repo_id=model_id,
                local_dir=output_dir,
                token=self.api_key,
                local_dir_use_symlinks=False
            )
            
            if progress_callback:
                progress_callback("Download complete!", 100, 100)
            
            return True
            
        except RepositoryNotFoundError:
            if progress_callback:
                progress_callback(f"Error: Model '{model_id}' not found", 0, 100)
            return False
        except HfHubHTTPError as e:
            if progress_callback:
                progress_callback(f"Error: HTTP error - {str(e)}", 0, 100)
            return False
        except Exception as e:
            if progress_callback:
                progress_callback(f"Error: {str(e)}", 0, 100)
            return False
    
    def list_cached_models(self, cache_dir: str) -> List[str]:
        """
        List models that have been downloaded to cache
        
        Args:
            cache_dir: Directory containing downloaded models
        
        Returns:
            List of model folder names
        """
        try:
            cache_path = Path(cache_dir)
            if not cache_path.exists():
                return []
            
            # List all subdirectories (model folders)
            model_folders = [
                d.name for d in cache_path.iterdir()
                if d.is_dir() and not d.name.startswith('.')
            ]
            
            return model_folders
            
        except Exception as e:
            print(f"Error listing cached models: {e}")
            return []
    
    def get_model_info(self, model_id: str) -> Optional[ModelInfo]:
        """Get detailed information about a specific model"""
        try:
            model = self.api.model_info(model_id)
            
            parts = model_id.split('/')
            author = parts[0] if len(parts) > 1 else "unknown"
            model_name = parts[1] if len(parts) > 1 else parts[0]
            
            # Get accurate size
            model_size = self._get_model_size(model_id)
            
            return ModelInfo(
                model_id=model_id,
                author=author,
                model_name=model_name,
                downloads=getattr(model, 'downloads', 0) or 0,
                likes=getattr(model, 'likes', 0) or 0,
                task=self._determine_task(model),
                pipeline_tag=getattr(model, 'pipeline_tag', None),
                library_name=getattr(model, 'library_name', None),
                model_size=model_size
            )
        except Exception as e:
            print(f"Error getting model info: {e}")
            return None
