"""
Settings Manager for HuggingFace Model Browser
Handles persistent storage of user preferences and configuration
"""
import json
import os
from pathlib import Path
from typing import Optional

class SettingsManager:
    """Manages application settings with JSON persistence"""
    
    DEFAULT_SETTINGS = {
        "hf_api_key": "",
        "model_root": "./models",
        "cache_dir": "",  # Empty = use HF default
        "default_task_filter": "all",
        "auto_convert_torchscript": True,
        "sort_by": "downloads",
        "window_width": 900,
        "window_height": 700
    }
    
    def __init__(self, settings_file: str = "settings.json"):
        self.settings_file = Path(settings_file)
        self.settings = self.DEFAULT_SETTINGS.copy()
        self.load()
    
    def load(self) -> None:
        """Load settings from JSON file"""
        if self.settings_file.exists():
            try:
                with open(self.settings_file, 'r') as f:
                    loaded = json.load(f)
                    self.settings.update(loaded)
            except Exception as e:
                print(f"Warning: Could not load settings: {e}")
    
    def save(self) -> None:
        """Save settings to JSON file"""
        try:
            with open(self.settings_file, 'w') as f:
                json.dump(self.settings, f, indent=2)
        except Exception as e:
            print(f"Error saving settings: {e}")
    
    def get(self, key: str, default=None):
        """Get a setting value"""
        return self.settings.get(key, default)
    
    def set(self, key: str, value) -> None:
        """Set a setting value and save"""
        self.settings[key] = value
        self.save()
    
    @property
    def hf_api_key(self) -> str:
        return self.settings.get("hf_api_key", "")
    
    @hf_api_key.setter
    def hf_api_key(self, value: str):
        self.set("hf_api_key", value)
    
    @property
    def model_root(self) -> str:
        return self.settings.get("model_root", "./models")
    
    @model_root.setter
    def model_root(self, value: str):
        self.set("model_root", value)
    
    @property
    def cache_dir(self) -> str:
        return self.settings.get("cache_dir", "")
    
    @cache_dir.setter
    def cache_dir(self, value: str):
        self.set("cache_dir", value)
    
    @property
    def auto_convert_torchscript(self) -> bool:
        return self.settings.get("auto_convert_torchscript", True)
    
    @auto_convert_torchscript.setter
    def auto_convert_torchscript(self, value: bool):
        self.set("auto_convert_torchscript", value)
    
    def get_model_root_path(self) -> Path:
        """Get model root as Path object, create if doesn't exist"""
        path = Path(self.model_root)
        path.mkdir(parents=True, exist_ok=True)
        return path
