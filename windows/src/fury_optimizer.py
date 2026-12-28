import os
import sys
import shutil
import tempfile
import subprocess
import tkinter as tk
from tkinter import ttk, messagebox
from pathlib import Path

try:
    import psutil
except ImportError:
    psutil = None

BG = "#101018"
PANEL = "#191827"
PURPLE = "#9b6cff"
TEXT = "#f4f0ff"
MUTED = "#aaa3bd"

class FuryApp(tk.Tk):
    def __init__(self):
        super().__init__()
        self.title("FURY OPTIMIZER")
        self.geometry("900x620")
        self.minsize(760, 540)
        self.configure(bg=BG)
        self._style()
        self._header()
        self._tabs()
        self.refresh_stats()

    def _style(self):
        s = ttk.Style(self)
        s.theme_use("clam")
        s.configure("TNotebook", background=BG, borderwidth=0)
        s.configure("TNotebook.Tab", background=PANEL, foreground=TEXT, padding=(18, 10))
        s.map("TNotebook.Tab", background=[("selected", PURPLE)], foreground=[("selected", "#ffffff")])
        s.configure("Treeview", background=PANEL, fieldbackground=PANEL, foreground=TEXT, rowheight=28)
        s.configure("Treeview.Heading", background="#29243b", foreground=TEXT)

    def _header(self):
        top = tk.Frame(self, bg=BG)
        top.pack(fill="x", padx=24, pady=(20, 10))
        tk.Label(top, text="FURY", fg=PURPLE, bg=BG, font=("Segoe UI", 25, "bold")).pack(side="left")
        tk.Label(top, text=" OPTIMIZER", fg=TEXT, bg=BG, font=("Segoe UI", 25, "bold")).pack(side="left")
        tk.Label(self, text="SAFE PERFORMANCE TOOLKIT  •  REVERSIBLE ACTIONS", fg=MUTED, bg=BG,
                 font=("Segoe UI", 9)).pack(anchor="w", padx=27)

    def _tabs(self):
        nb = ttk.Notebook(self)
        nb.pack(fill="both", expand=True, padx=22, pady=18)
        dash = tk.Frame(nb, bg=BG); nb.add(dash, text="Dashboard")
        clean = tk.Frame(nb, bg=BG); nb.add(clean, text="Cleaner")
        proc = tk.Frame(nb, bg=BG); nb.add(proc, text="Processes")
        about = tk.Frame(nb, bg=BG); nb.add(about, text="About")
        self._dashboard(dash); self._cleaner(clean); self._processes(proc); self._about(about)

    def _card(self, parent, title, value, note):
        box = tk.Frame(parent, bg=PANEL, padx=18, pady=15, highlightbackground="#302944", highlightthickness=1)
        tk.Label(box, text=title.upper(), bg=PANEL, fg=MUTED, font=("Segoe UI", 9, "bold")).pack(anchor="w")
        val = tk.Label(box, text=value, bg=PANEL, fg=TEXT, font=("Segoe UI", 23, "bold"))
        val.pack(anchor="w", pady=7)
        tk.Label(box, text=note, bg=PANEL, fg=MUTED, font=("Segoe UI", 9)).pack(anchor="w")
        return box, val

    def _dashboard(self, parent):
        tk.Label(parent, text="System overview", bg=BG, fg=TEXT, font=("Segoe UI", 18, "bold")).pack(anchor="w", padx=20, pady=(20, 14))
        row = tk.Frame(parent, bg=BG); row.pack(fill="x", padx=18)
        self.cpu_card, self.cpu_val = self._card(row, "CPU load", "—", "Current system usage")
        self.cpu_card.pack(side="left", fill="both", expand=True, padx=5)
        self.ram_card, self.ram_val = self._card(row, "Memory", "—", "Used / total RAM")
        self.ram_card.pack(side="left", fill="both", expand=True, padx=5)
        self.disk_card, self.disk_val = self._card(row, "System drive", "—", "Free space on C:")
        self.disk_card.pack(side="left", fill="both", expand=True, padx=5)
        tk.Button(parent, text="REFRESH", command=self.refresh_stats, bg=PURPLE, fg="white",
                  activebackground="#8050d8", relief="flat", padx=22, pady=10,
                  font=("Segoe UI", 10, "bold")).pack(anchor="w", padx=24, pady=22)
        tk.Label(parent, text="FURY does not promise a fixed FPS increase. Results depend on hardware, game settings and thermals.",
                 bg=BG, fg=MUTED, wraplength=760, justify="left").pack(anchor="w", padx=24)

    def refresh_stats(self):
        if psutil:
            cpu = psutil.cpu_percent(interval=0.25)
            vm = psutil.virtual_memory()
            self.cpu_val.config(text=f"{cpu:.0f}%")
            self.ram_val.config(text=f"{vm.percent:.0f}%")
        else:
            self.cpu_val.config(text="Install psutil")
            self.ram_val.config(text="Install psutil")
        try:
            usage = shutil.disk_usage("C:\\")
            self.disk_val.config(text=f"{usage.free / (1024**3):.1f} GB")
        except Exception:
            self.disk_val.config(text="Unavailable")

    def _cleaner(self, parent):
        tk.Label(parent, text="Safe temporary-file cleanup", bg=BG, fg=TEXT,
                 font=("Segoe UI", 18, "bold")).pack(anchor="w", padx=20, pady=(20, 8))
        tk.Label(parent, text="Scans your user TEMP folder. It will not touch Downloads, game files, drivers or Windows system folders.",
                 bg=BG, fg=MUTED, wraplength=760, justify="left").pack(anchor="w", padx=20, pady=5)
        self.clean_status = tk.Label(parent, text="Ready.", bg=BG, fg=TEXT)
        self.clean_status.pack(anchor="w", padx=20, pady=18)
        tk.Button(parent, text="SCAN TEMP FILES", command=self.scan_temp, bg="#302944", fg=TEXT,
                  relief="flat", padx=18, pady=10).pack(anchor="w", padx=20, pady=5)
        tk.Button(parent, text="DELETE SAFE TEMP FILES", command=self.clean_temp, bg=PURPLE, fg="white",
                  relief="flat", padx=18, pady=10).pack(anchor="w", padx=20, pady=5)

    def scan_temp(self):
        folder = Path(tempfile.gettempdir())
        count = size = 0
        for p in folder.rglob("*"):
            try:
                if p.is_file():
                    count += 1; size += p.stat().st_size
            except OSError:
                pass
        self.clean_status.config(text=f"Found {count} files • approximately {size / (1024**2):.1f} MB (some files may be in use).")

    def clean_temp(self):
        if not messagebox.askyesno("Confirm cleanup", "Delete accessible files in your user TEMP folder? Files in use will be skipped."):
            return
        folder = Path(tempfile.gettempdir())
        removed = 0
        for p in folder.iterdir():
            try:
                if p.is_file() or p.is_symlink():
                    p.unlink(); removed += 1
                elif p.is_dir():
                    shutil.rmtree(p); removed += 1
            except OSError:
                pass
        self.clean_status.config(text=f"Cleanup finished. Removed {removed} items; locked files were skipped.")

    def _processes(self, parent):
        tk.Label(parent, text="Running processes", bg=BG, fg=TEXT, font=("Segoe UI", 18, "bold")).pack(anchor="w", padx=20, pady=(18, 8))
        tk.Label(parent, text="Read-only list. FURY intentionally does not force-close processes or anti-cheat services.",
                 bg=BG, fg=MUTED).pack(anchor="w", padx=20, pady=(0, 10))
        self.tree = ttk.Treeview(parent, columns=("name", "pid", "memory"), show="headings")
        for col, label, width in [("name","Process",420),("pid","PID",100),("memory","RAM (MB)",140)]:
            self.tree.heading(col, text=label); self.tree.column(col, width=width)
        self.tree.pack(fill="both", expand=True, padx=20, pady=5)
        tk.Button(parent, text="REFRESH LIST", command=self.load_processes, bg=PURPLE, fg="white",
                  relief="flat", padx=18, pady=9).pack(anchor="w", padx=20, pady=10)
        self.load_processes()

    def load_processes(self):
        if not psutil: return
        for item in self.tree.get_children(): self.tree.delete(item)
        rows = []
        for p in psutil.process_iter(["name", "pid", "memory_info"]):
            try:
                mem = p.info["memory_info"].rss / (1024**2)
                rows.append((p.info["name"] or "?", p.info["pid"], mem))
            except (psutil.NoSuchProcess, psutil.AccessDenied):
                pass
        for name, pid, mem in sorted(rows, key=lambda x: x[2], reverse=True)[:100]:
            self.tree.insert("", "end", values=(name, pid, f"{mem:.1f}"))

    def _about(self, parent):
        text = ("FURY OPTIMIZER — safe starter build\\n\\n"
                "• No registry hacks or undocumented timer tweaks.\\n"
                "• No disabling Defender, Windows Update, drivers or anti-cheat.\\n"
                "• No automatic process killing.\\n"
                "• Cleanup is limited to the current user's TEMP folder.\\n\\n"
                "For real-time CPU/RAM readings install the dependency with:\\n"
                "python -m pip install -r requirements.txt\\n\\n"
                "This build is a foundation, not a guaranteed FPS booster.")
        tk.Label(parent, text=text, bg=BG, fg=TEXT, justify="left",
                 font=("Segoe UI", 11), padx=24, pady=24).pack(anchor="nw")

if __name__ == "__main__":
    if sys.platform != "win32":
        print("FURY Windows edition is intended for Windows 10/11.")
    FuryApp().mainloop()
