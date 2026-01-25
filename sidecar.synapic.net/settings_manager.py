"""
Settings Manager for HuggingFace Model Browser
Handles persistent storage using Windows Registry (like the main .NET app)
"""
import winreg
from pathlib import Path
from typing import Optional

class SettingsManager:
    """Manages application settings with Windows Registry persistence"""
    
    REGISTRY_PATH = r"Software\Synapic.NET\Sidecar"
    
    DEFAULT_SETTINGS = {
        "hf_api_key": "",
        "model_root": "./models",
        "cache_dir": "",  # Empty = use HF default
        "default_task_filter": "all",
        "auto_convert_torchscript": True,
        "cleanup_hf_cache": True,  # Delete HF files after conversion
        "sort_by": "downloads",
        "window_width": 900,
        "window_height": 700
    }
    
    def __init__(self):
        self.settings = self.DEFAULT_SETTINGS.copy()
        self.load()
    
    def load(self) -> None:
        """Load settings from Windows Registry"""
        try:
            key = winreg.OpenKey(winreg.HKEY_CURRENT_USER, self.REGISTRY_PATH, 0, winreg.KEY_READ)
            
            # Load each setting
            for setting_name in self.settings.keys():
                try:
                    value, _ = winreg.QueryValueEx(key, setting_name)
                    # Convert boolean strings back to bool
                    if isinstance(self.settings[setting_name], bool):
                        self.settings[setting_name] = value == "True" or value == 1
                    elif isinstance(self.settings[setting_name], int):
                        self.settings[setting_name] = int(value)
                    else:
                        self.settings[setting_name] = value
                except FileNotFoundError:
                    # Setting doesn't exist, use default
                    pass
            
            winreg.CloseKey(key)
        except FileNotFoundError:
            # Registry key doesn't exist yet, will be created on first save
            pass
        except Exception as e:
            print(f"Warning: Could not load settings from registry: {e}")
    
    def save(self) -> None:
        """Save settings to Windows Registry"""
        try:
            # Create or open the key
            key = winreg.CreateKey(winreg.HKEY_CURRENT_USER, self.REGISTRY_PATH)
            
            # Save each setting
            for setting_name, value in self.settings.items():
                if isinstance(value, bool):
                    # Store booleans as DWORD (0 or 1)
                    winreg.SetValueEx(key, setting_name, 0, winreg.REG_DWORD, 1 if value else 0)
                elif isinstance(value, int):
                    winreg.SetValueEx(key, setting_name, 0, winreg.REG_DWORD, value)
                else:
                    winreg.SetValueEx(key, setting_name, 0, winreg.REG_SZ, str(value))
            
            winreg.CloseKey(key)
        except Exception as e:
            print(f"Error saving settings to registry: {e}")
    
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
    
    @property
    def cleanup_hf_cache(self) -> bool:
        return self.settings.get("cleanup_hf_cache", True)
    
    @cleanup_hf_cache.setter
    def cleanup_hf_cache(self, value: bool):
        self.set("cleanup_hf_cache", value)
    
    def get_model_root_path(self) -> Path:
        """Get model root as Path object, create if doesn't exist"""
        path = Path(self.model_root)
        path.mkdir(parents=True, exist_ok=True)
        return path
