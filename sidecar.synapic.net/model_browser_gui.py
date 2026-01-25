"""
HuggingFace Model Browser GUI
Main application window with model browsing, downloading, and settings management
"""
import tkinter as tk
from tkinter import ttk, messagebox, filedialog
import threading
from pathlib import Path
from typing import List, Optional
import subprocess
import sys

from settings_manager import SettingsManager
from hf_api_client import HFModelClient, ModelInfo
from utils import cleanup_hf_cache, format_bytes

class ModelBrowserGUI:
    """Main GUI application for browsing and downloading HuggingFace models"""
    
    def __init__(self, root):
        self.root = root
        self.root.title("HuggingFace Model Browser - Synapic .NET")
        
        # Load settings
        self.settings = SettingsManager()
        
        # Initialize HF client
        self.hf_client = HFModelClient(api_key=self.settings.hf_api_key)
        
        # State
        self.current_models: List[ModelInfo] = []
        self.selected_model: Optional[ModelInfo] = None
        self.cached_models: List[str] = []
        self.download_thread: Optional[threading.Thread] = None
        
        # Setup GUI
        self._setup_window()
        self._create_widgets()
        self._load_cached_models()
        self.search_models() # Initial model load
    
    def _setup_window(self):
        """Configure main window"""
        width = self.settings.get("window_width", 900)
        height = self.settings.get("window_height", 700)
        self.root.geometry(f"{width}x{height}")
        self.root.minsize(800, 600)
    
    def _create_widgets(self):
        """Create all GUI widgets"""
        # Create notebook (tabs)
        self.notebook = ttk.Notebook(self.root)
        self.notebook.pack(fill=tk.BOTH, expand=True, padx=5, pady=5)
        
        # Create tabs
        self.browser_tab = ttk.Frame(self.notebook)
        self.downloads_tab = ttk.Frame(self.notebook)
        self.settings_tab = ttk.Frame(self.notebook)
        
        self.notebook.add(self.browser_tab, text="Browse Models")
        self.notebook.add(self.downloads_tab, text="Downloads")
        self.notebook.add(self.settings_tab, text="Settings")
        
        # Setup each tab
        self._create_browser_tab()
        self._create_downloads_tab()
        self._create_settings_tab()
    
    def _create_browser_tab(self):
        """Create model browser tab"""
        # Search frame
        search_frame = ttk.Frame(self.browser_tab)
        search_frame.pack(fill=tk.X, padx=10, pady=10)
        
        ttk.Label(search_frame, text="Search:").pack(side=tk.LEFT, padx=(0, 5))
        self.search_entry = ttk.Entry(search_frame, width=40)
        self.search_entry.pack(side=tk.LEFT, padx=(0, 5))
        self.search_entry.bind('<Return>', lambda e: self.search_models())
        
        ttk.Button(search_frame, text="Search", command=self.search_models).pack(side=tk.LEFT)
        
        # Filter frame
        filter_frame = ttk.Frame(self.browser_tab)
        filter_frame.pack(fill=tk.X, padx=10, pady=(0, 10))
        
        ttk.Label(filter_frame, text="Filter:").pack(side=tk.LEFT, padx=(0, 10))
        
        self.filter_var = tk.StringVar(value="all")
        filters = [
            ("All", "all"),
            ("BLIP", "blip"),
            ("CLIP", "clip"),
            ("ViT", "vit"),
            ("LLaVA", "llava"),
            ("ResNet", "resnet"),
            ("EfficientNet", "efficientnet")
        ]
        
        for text, value in filters:
            ttk.Radiobutton(
                filter_frame,
                text=text,
                variable=self.filter_var,
                value=value,
                command=self.search_models
            ).pack(side=tk.LEFT, padx=5)
        
        # Sort frame
        sort_frame = ttk.Frame(self.browser_tab)
        sort_frame.pack(fill=tk.X, padx=10, pady=(0, 10))
        
        ttk.Label(sort_frame, text="Sort by:").pack(side=tk.LEFT, padx=(0, 5))
        self.sort_var = tk.StringVar(value="downloads")
        sort_combo = ttk.Combobox(
            sort_frame,
            textvariable=self.sort_var,
            values=["downloads", "likes", "trending"],
            state="readonly",
            width=15
        )
        sort_combo.pack(side=tk.LEFT)
        sort_combo.bind('<<ComboboxSelected>>', lambda e: self.search_models())
        
        # Models list frame
        list_frame = ttk.Frame(self.browser_tab)
        list_frame.pack(fill=tk.BOTH, expand=True, padx=10, pady=(0, 10))
        
        # Create treeview for models
        columns = ("model", "downloads", "size", "status")
        self.models_tree = ttk.Treeview(list_frame, columns=columns, show="headings", height=15)
        
        self.models_tree.heading("model", text="Model Name")
        self.models_tree.heading("downloads", text="Downloads")
        self.models_tree.heading("size", text="Size")
        self.models_tree.heading("status", text="Status")
        
        self.models_tree.column("model", width=400)
        self.models_tree.column("downloads", width=100)
        self.models_tree.column("size", width=100)
        self.models_tree.column("status", width=150)
        
        # Scrollbar
        scrollbar = ttk.Scrollbar(list_frame, orient=tk.VERTICAL, command=self.models_tree.yview)
        self.models_tree.configure(yscrollcommand=scrollbar.set)
        
        self.models_tree.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)
        scrollbar.pack(side=tk.RIGHT, fill=tk.Y)
        
        self.models_tree.bind('<<TreeviewSelect>>', self.on_model_select)
        
        # Model details frame
        details_frame = ttk.LabelFrame(self.browser_tab, text="Model Details", padding=10)
        details_frame.pack(fill=tk.X, padx=10, pady=(0, 10))
        
        self.details_text = tk.Text(details_frame, height=6, wrap=tk.WORD, state=tk.DISABLED)
        self.details_text.pack(fill=tk.BOTH, expand=True)
        
        # Action buttons
        button_frame = ttk.Frame(self.browser_tab)
        button_frame.pack(fill=tk.X, padx=10, pady=(0, 10))
        
        self.download_btn = ttk.Button(
            button_frame,
            text="Download Selected Model",
            command=self.download_selected_model,
            state=tk.DISABLED
        )
        self.download_btn.pack(side=tk.RIGHT)
        
        self.convert_btn = ttk.Button(
            button_frame,
            text="Convert to TorchScript",
            command=self.convert_selected_model,
            state=tk.DISABLED
        )
        self.convert_btn.pack(side=tk.RIGHT, padx=(0, 5))

        # Progress frame
        progress_frame = ttk.Frame(self.browser_tab)
        progress_frame.pack(fill=tk.X, padx=10, pady=(0, 10))
        
        self.progress_label = ttk.Label(progress_frame, text="")
        self.progress_label.pack(fill=tk.X)
        
        self.progress_bar = ttk.Progressbar(progress_frame, mode='determinate', maximum=100)
        self.progress_bar.pack(fill=tk.X, pady=(5, 0))
    
    def _create_downloads_tab(self):
        """Create downloads management tab"""
        # Downloaded models list
        list_frame = ttk.Frame(self.downloads_tab)
        list_frame.pack(fill=tk.BOTH, expand=True, padx=10, pady=10)
        
        ttk.Label(list_frame, text="Downloaded Models:", font=('', 10, 'bold')).pack(anchor=tk.W, pady=(0, 5))
        
        columns = ("model", "path", "size")
        self.downloads_tree = ttk.Treeview(list_frame, columns=columns, show="headings", height=20)
        
        self.downloads_tree.heading("model", text="Model Name")
        self.downloads_tree.heading("path", text="Local Path")
        self.downloads_tree.heading("size", text="Size")
        
        self.downloads_tree.column("model", width=300)
        self.downloads_tree.column("path", width=400)
        self.downloads_tree.column("size", width=100)
        
        scrollbar = ttk.Scrollbar(list_frame, orient=tk.VERTICAL, command=self.downloads_tree.yview)
        self.downloads_tree.configure(yscrollcommand=scrollbar.set)
        
        self.downloads_tree.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)
        scrollbar.pack(side=tk.RIGHT, fill=tk.Y)
        
        # Action buttons
        button_frame = ttk.Frame(self.downloads_tab)
        button_frame.pack(fill=tk.X, padx=10, pady=(0, 10))
        
        ttk.Button(button_frame, text="Refresh List", command=self._load_cached_models).pack(side=tk.LEFT)
        ttk.Button(button_frame, text="Open Folder", command=self.open_models_folder).pack(side=tk.LEFT, padx=5)
        ttk.Button(button_frame, text="Delete Selected", command=self.delete_selected_download).pack(side=tk.RIGHT)
    
    def _create_settings_tab(self):
        """Create settings tab"""
        settings_frame = ttk.Frame(self.settings_tab, padding=20)
        settings_frame.pack(fill=tk.BOTH, expand=True)
        
        # HF API Key
        ttk.Label(settings_frame, text="HuggingFace API Key:", font=('', 10, 'bold')).grid(row=0, column=0, sticky=tk.W, pady=(0, 5))
        self.api_key_entry = ttk.Entry(settings_frame, width=50, show="*")
        self.api_key_entry.grid(row=1, column=0, sticky=tk.EW, pady=(0, 15))
        self.api_key_entry.insert(0, self.settings.hf_api_key)
        
        # Model Root
        ttk.Label(settings_frame, text="Model Root Directory:", font=('', 10, 'bold')).grid(row=2, column=0, sticky=tk.W, pady=(0, 5))
        model_root_frame = ttk.Frame(settings_frame)
        model_root_frame.grid(row=3, column=0, sticky=tk.EW, pady=(0, 15))
        
        self.model_root_entry = ttk.Entry(model_root_frame, width=40)
        self.model_root_entry.pack(side=tk.LEFT, fill=tk.X, expand=True)
        self.model_root_entry.insert(0, self.settings.model_root)
        
        ttk.Button(model_root_frame, text="Browse...", command=self.browse_model_root).pack(side=tk.LEFT, padx=(5, 0))
        
        # Auto-convert option
        self.auto_convert_var = tk.BooleanVar(value=self.settings.auto_convert_torchscript)
        ttk.Checkbutton(
            settings_frame,
            text="Automatically convert models to TorchScript after download",
            variable=self.auto_convert_var
        ).grid(row=4, column=0, sticky=tk.W, pady=(0, 20))

        # Cleanup HF cache option
        self.cleanup_cache_var = tk.BooleanVar(value=self.settings.cleanup_hf_cache)
        ttk.Checkbutton(
            settings_frame,
            text="Delete HuggingFace cache files after conversion (keep only .pt)",
            variable=self.cleanup_cache_var
        ).grid(row=5, column=0, sticky=tk.W, pady=(0, 20))
        
        # Save button
        ttk.Button(settings_frame, text="Save Settings", command=self.save_settings).grid(row=6, column=0, sticky=tk.E)
        
        settings_frame.columnconfigure(0, weight=1)
    
    def search_models(self):
        """Search for models based on current filters"""
        query = self.search_entry.get()
        filter_type = self.filter_var.get()
        sort_by = self.sort_var.get()
        
        # Show loading message
        self.models_tree.delete(*self.models_tree.get_children())
        self.models_tree.insert("", tk.END, values=("Loading...", "", "", ""))
        
        # Search in background thread
        def search_thread():
            models = self.hf_client.search_models(query, filter_type, sort_by, limit=50)
            self.root.after(0, lambda: self._display_models(models))
        
        threading.Thread(target=search_thread, daemon=True).start()
    
    def _display_models(self, models: List[ModelInfo]):
        """Display models in the treeview"""
        self.current_models = models
        self.models_tree.delete(*self.models_tree.get_children())
        
        for model in models:
            # Check if downloaded
            is_downloaded = model.folder_name in self.cached_models
            status = "✓ Downloaded" if is_downloaded else "Not Downloaded"
            
            # Format downloads
            downloads_str = f"{model.downloads:,}" if model.downloads else "N/A"
            
            self.models_tree.insert(
                "",
                tk.END,
                values=(model.display_name, downloads_str, model.size_mb, status),
                tags=("downloaded",) if is_downloaded else ()
            )
        
        # Style downloaded models
        self.models_tree.tag_configure("downloaded", background="#d4edda")
    
    def on_model_select(self, event):
        """Handle model selection"""
        selection = self.models_tree.selection()
        if not selection:
            return
        
        item = self.models_tree.item(selection[0])
        model_name = item['values'][0]
        
        # Find model in current_models
        self.selected_model = next((m for m in self.current_models if m.display_name == model_name), None)
        
        if self.selected_model:
            self._update_model_details(self.selected_model)
            self.download_btn.config(state=tk.NORMAL)
            
            # Enable convert button if downloaded
            if self.selected_model.folder_name in self.cached_models:
                self.convert_btn.config(state=tk.NORMAL)
            else:
                self.convert_btn.config(state=tk.DISABLED)
            
            # Fetch accurate size if not known (and not already downloaded)
            if self.selected_model.model_size is None and self.selected_model.folder_name not in self.cached_models:
                self.progress_label.config(text="Fetching accurate model size...")
                self.hf_client.get_model_size_async(
                    self.selected_model.model_id,
                    lambda size: self.root.after(0, lambda: self._update_model_size(size))
                )

    def _update_model_size(self, size: int):
        """Update model size in UI after fetching"""
        # Ensure the currently selected model is still the same one
        if self.selected_model and size > 0:
             self.selected_model.model_size = size
             self._update_model_details(self.selected_model)
             self.progress_label.config(text="")
             
             # Also update in treeview
             for item_id in self.models_tree.get_children():
                 vals = self.models_tree.item(item_id)['values']
                 if vals[0] == self.selected_model.display_name:
                     new_vals = list(vals)
                     new_vals[2] = self.selected_model.size_mb
                     self.models_tree.item(item_id, values=new_vals)
                     break
    
    def _update_model_details(self, model: ModelInfo):
        """Update model details panel"""
        self.details_text.config(state=tk.NORMAL)
        self.details_text.delete(1.0, tk.END)
        
        details = f"""Name: {model.display_name}
Task: {model.task}
Downloads: {model.downloads:,}
Likes: {model.likes:,}
Size: {model.size_mb}
Library: {model.library_name or 'N/A'}
Pipeline: {model.pipeline_tag or 'N/A'}"""
        
        self.details_text.insert(1.0, details)
        self.details_text.config(state=tk.DISABLED)
    
    def download_selected_model(self):
        """Download the selected model"""
        if not self.selected_model:
            return
        
        # Create output directory
        model_root = self.settings.get_model_root_path()
        output_dir = model_root / self.selected_model.folder_name
        
        if output_dir.exists():
            if not messagebox.askyesno("Model Exists", f"Model '{self.selected_model.display_name}' already exists. Re-download?"):
                return
        
        # Disable button during download
        self.download_btn.config(state=tk.DISABLED, text="Downloading...")
        self.progress_bar.config(value=0)
        self.progress_label.config(text="Starting download...")
        
        def download_thread():
            def progress_callback(message, current, total):
                def update_ui():
                    self.progress_label.config(text=message)
                    if total > 0:
                        self.progress_bar.config(mode='determinate', maximum=total, value=current)
                    else:
                        self.progress_bar.config(mode='indeterminate')
                        self.progress_bar.start(10)

                self.root.after(0, update_ui)
            
            success = self.hf_client.download_model(
                self.selected_model.model_id,
                str(output_dir),
                progress_callback
            )
            
            self.root.after(0, lambda: self._on_download_complete(success))
        
        threading.Thread(target=download_thread, daemon=True).start()
    
    def _on_download_complete(self, success: bool):
        """Handle download completion"""
        self.download_btn.config(state=tk.NORMAL, text="Download Selected Model")
        self.progress_bar.stop()
        self.progress_bar.config(value=100, mode='determinate')
        
        if success:
            self.progress_label.config(text="Download complete!")
            messagebox.showinfo("Success", "Model downloaded successfully!")
            self._load_cached_models()
            self.search_models()  # Refresh to show downloaded status
            
            # Auto-convert if enabled
            if self.settings.auto_convert_torchscript:
                self.convert_selected_model()
        else:
            self.progress_label.config(text="Download failed.")
            messagebox.showerror("Error", "Failed to download model. Check console for details.")
    
    def convert_selected_model(self):
        """Convert selected model to TorchScript"""
        if not self.selected_model:
            return
        
        model_root = self.settings.get_model_root_path()
        model_dir = model_root / self.selected_model.folder_name
        
        if not model_dir.exists():
            messagebox.showerror("Error", "Model not downloaded yet!")
            return
        
        # Determine task type
        task_map = {
            "Image Classification": "classification",
            "Zero-Shot Classification": "clip",
            "Image to Text": "captioning",
            "Image-Text to Text (VLM)": "captioning"
        }
        task = task_map.get(self.selected_model.task, "classification")
        
        # Run sidecar.py to convert
        sidecar_path = Path(__file__).parent / "sidecar.py"
        
        cmd = [
            sys.executable,
            str(sidecar_path),
            "--model_id", self.selected_model.model_id,
            "--output_dir", str(model_dir),
            "--task", task
        ]
        
        self.progress_label.config(text="Converting to TorchScript... This may take several minutes.")
        self.progress_bar.config(mode='indeterminate')
        self.progress_bar.start(10)
        
        # Disable buttons
        self.convert_btn.config(state=tk.DISABLED)
        self.download_btn.config(state=tk.DISABLED)

        def convert_thread():
            try:
                result = subprocess.run(cmd, capture_output=True, text=True)
                success = result.returncode == 0
                
                # Cleanup if enabled and conversion enabled
                cleanup_result = None
                if success and self.settings.cleanup_hf_cache:
                    cleanup_result = cleanup_hf_cache(model_dir)

                self.root.after(0, lambda: self._on_convert_complete(success, result.stdout, result.stderr, cleanup_result))
            except Exception as e:
                self.root.after(0, lambda: self._on_convert_error(str(e)))
        
        threading.Thread(target=convert_thread, daemon=True).start()
    
    def _on_convert_complete(self, success: bool, stdout: str, stderr: str, cleanup_result: tuple = None):
        """Handle conversion completion"""
        self.progress_bar.stop()
        self.progress_bar.config(mode='determinate', value=100)
        self.convert_btn.config(state=tk.NORMAL)
        self.download_btn.config(state=tk.NORMAL)
        
        if success:
            msg = "Model converted to TorchScript successfully!"
            if cleanup_result:
                bytes_freed, deleted_files = cleanup_result
                msg += f"\n\nCleaned up {len(deleted_files)} files.\nFreed {format_bytes(bytes_freed)}."
            
            self.progress_label.config(text="Conversion complete!")
            messagebox.showinfo("Success", msg)
        else:
            self.progress_label.config(text="Conversion failed.")
            messagebox.showerror("Error", f"Conversion failed:\n{stderr}")
            
    def _on_convert_error(self, error_msg: str):
         self.progress_bar.stop()
         self.convert_btn.config(state=tk.NORMAL)
         self.download_btn.config(state=tk.NORMAL)
         self.progress_label.config(text="Conversion Error")
         messagebox.showerror("Error", f"Conversion failed: {error_msg}")
    
    def _load_cached_models(self):
        """Load list of cached/downloaded models"""
        model_root = self.settings.get_model_root_path()
        self.cached_models = self.hf_client.list_cached_models(str(model_root))
        
        # Update downloads tab
        self.downloads_tree.delete(*self.downloads_tree.get_children())
        
        for model_folder in self.cached_models:
            model_path = model_root / model_folder
            
            # Calculate size
            size = sum(f.stat().st_size for f in model_path.rglob('*') if f.is_file())
            size_mb = format_bytes(size)
            
            # Convert folder name back to model ID
            model_id = model_folder.replace('--', '/')
            
            self.downloads_tree.insert(
                "",
                tk.END,
                values=(model_id, str(model_path), size_mb)
            )
    
    def browse_model_root(self):
        """Browse for model root directory"""
        directory = filedialog.askdirectory(initialdir=self.settings.model_root)
        if directory:
            self.model_root_entry.delete(0, tk.END)
            self.model_root_entry.insert(0, directory)
    
    def save_settings(self):
        """Save settings"""
        self.settings.hf_api_key = self.api_key_entry.get()
        self.settings.model_root = self.model_root_entry.get()
        self.settings.auto_convert_torchscript = self.auto_convert_var.get()
        self.settings.cleanup_hf_cache = self.cleanup_cache_var.get()
        
        # Reinitialize HF client with new API key
        self.hf_client = HFModelClient(api_key=self.settings.hf_api_key)
        
        messagebox.showinfo("Success", "Settings saved successfully!")
    
    def open_models_folder(self):
        """Open models folder in file explorer"""
        model_root = self.settings.get_model_root_path()
        
        import platform
        if platform.system() == "Windows":
            subprocess.run(["explorer", str(model_root)])
        elif platform.system() == "Darwin":  # macOS
            subprocess.run(["open", str(model_root)])
        else:  # Linux
            subprocess.run(["xdg-open", str(model_root)])
    
    def delete_selected_download(self):
        """Delete selected downloaded model"""
        selection = self.downloads_tree.selection()
        if not selection:
            return
        
        item = self.downloads_tree.item(selection[0])
        model_path = item['values'][1]
        
        if messagebox.askyesno("Confirm Delete", f"Delete model at:\n{model_path}?"):
            import shutil
            try:
                shutil.rmtree(model_path)
                messagebox.showinfo("Success", "Model deleted successfully!")
                self._load_cached_models()
                self.search_models()  # Refresh browser
            except Exception as e:
                messagebox.showerror("Error", f"Failed to delete model: {str(e)}")

def main():
    root = tk.Tk()
    app = ModelBrowserGUI(root)
    root.mainloop()

if __name__ == "__main__":
    main()
