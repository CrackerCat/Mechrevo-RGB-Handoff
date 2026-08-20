#!/usr/bin/env python3
"""
Mechrevo X6DR55 Control Center — PyQt5 GUI for inou_ec (structured EC only)

- No raw EC address is ever exposed. All writes go via decoded sysfs
  attributes provided by inou_ec (inou_ec.h). See JIAOLONG_EC_MEMORY_MAP.md
- Requires inou_ec.ko loaded and sysfs at /sys/bus/acpi/devices/INOU0000:*/
  GUI runs as user; writes escalate via sudo -n (if /etc/sudoers.d/mechrevo
  installed) or pkexec dialog. No need for sudo -E which breaks Wayland.
- Niri integration: add to ~/.config/niri/binds.kdl:
    Mod+M { spawn "python3" "/path/to/mechrevo_gui.py"; }

Tested on niri 26.04 + PyQt5 + CachyOS.
"""
import sys
import os
import subprocess
from pathlib import Path

# Ensure Wayland for niri if not set
os.environ.setdefault("QT_QPA_PLATFORM", "wayland;xcb")

try:
    from PyQt5.QtWidgets import (
        QApplication, QMainWindow, QWidget, QVBoxLayout, QHBoxLayout,
        QTabWidget, QLabel, QPushButton, QSlider, QComboBox, QSpinBox,
        QGroupBox, QGridLayout, QCheckBox, QTextEdit, QMessageBox,
        QColorDialog, QFrame
    )
    from PyQt5.QtCore import Qt, QTimer, pyqtSignal
    from PyQt5.QtGui import QColor, QPalette
except ImportError as e:
    print(f"PyQt5 required: {e}\n  sudo pacman -S python-pyqt5", file=sys.stderr)
    sys.exit(1)

SYSFS_ROOT = Path("/sys/bus/acpi/devices")
INOU_GLOB = "INOU0000:*/"

def find_sysfs():
    for p in sorted(SYSFS_ROOT.glob(INOU_GLOB + "rgb")):
        parent = p.parent
        if all((parent / n).exists() for n in ("fan_mode", "fan_rpm", "brightness")):
            return parent
    return None

def read_attr(dev, name):
    try:
        return (dev / name).read_text().strip()
    except Exception as e:
        return f"ERR: {e}"

def write_attr(dev, name, value):
    try:
        (dev / name).write_text(str(value) + "\n")
        return None
    except PermissionError:
        # Escalate via sudo -n (passwordless if sudoers installed) or pkexec
        for cmd in (["sudo","-n","tee",str(dev / name)], ["pkexec","tee",str(dev / name)]):
            try:
                proc = subprocess.run(cmd, input=str(value)+"\n", text=True,
                                      capture_output=True, timeout=10)
                if proc.returncode == 0:
                    return None
            except Exception:
                continue
        return "Permission denied — install /etc/sudoers.d/mechrevo or run via pkexec"
    except Exception as e:
        return str(e)

def rgb_to_level(v):
    if v <= 0:
        return 0
    return min(50, max(1, (v + 4)//5))

class FanCurveWidget(QWidget):
    def __init__(self, dev):
        super().__init__()
        self.dev = dev
        self.text = QTextEdit()
        self.text.setFontFamily("monospace")
        self.text.setPlaceholderText("CPU Up / Down / Duty + GPU Up / Down / Duty (6x16)")
        lay = QVBoxLayout(self)
        lay.addWidget(QLabel("Fan curve 96B (0x0F00-0x0F5F) — Duty shown as % (×2 raw)"))
        lay.addWidget(self.text)
        btns = QHBoxLayout()
        b_load = QPushButton("Load")
        b_save = QPushButton("Save")
        b_slot1 = QPushButton("Slot 1")
        b_slot2 = QPushButton("Slot 2")
        b_slot3 = QPushButton("Slot 3")
        for b in (b_load, b_save, b_slot1, b_slot2, b_slot3):
            btns.addWidget(b)
        lay.addLayout(btns)
        b_load.clicked.connect(self.load)
        b_save.clicked.connect(self.save)
        b_slot1.clicked.connect(lambda: self.load_slot(1))
        b_slot2.clicked.connect(lambda: self.load_slot(2))
        b_slot3.clicked.connect(lambda: self.load_slot(3))
        self.load()

    def load(self):
        txt = read_attr(self.dev, "fan_curve")
        self.text.setPlainText(txt)

    def save(self):
        txt = self.text.toPlainText()
        err = write_attr(self.dev, "fan_curve", txt)
        if err:
            QMessageBox.warning(self, "fan_curve", err)
        else:
            QMessageBox.information(self, "fan_curve", "Saved (96 ints → EC)")
            self.load()

    def load_slot(self, slot):
        err = write_attr(self.dev, "fan_table_slot", str(slot))
        if err:
            QMessageBox.warning(self, "slot", err)
        else:
            QTimer.singleShot(600, self.load)

class MainWindow(QMainWindow):
    def __init__(self):
        super().__init__()
        self.dev = find_sysfs()
        self.setWindowTitle("Mechrevo X6DR55 — Control Center (inou_ec 0.7)")
        self.resize(820, 620)
        if not self.dev:
            lab = QLabel("inou_ec not loaded\n\nsudo insmod ./inou_ec.ko\nsudo python3 mechrevo_gui.py")
            lab.setAlignment(Qt.AlignCenter)
            self.setCentralWidget(lab)
            return

        central = QWidget()
        self.setCentralWidget(central)
        main = QVBoxLayout(central)

        # Header status bar
        hdr = QHBoxLayout()
        self.lbl_status = QLabel()
        self.lbl_status.setStyleSheet("font-family: monospace; background:#1e1e2e; color:#cdd6f4; padding:6px; border-radius:6px;")
        hdr.addWidget(self.lbl_status, 1)
        btn_refresh = QPushButton("⟳ Refresh")
        btn_refresh.clicked.connect(self.refresh_status)
        hdr.addWidget(btn_refresh)
        main.addLayout(hdr)

        tabs = QTabWidget()
        main.addWidget(tabs, 1)

        tabs.addTab(self.make_kb_tab(), "Keyboard")
        tabs.addTab(self.make_power_tab(), "Power")
        tabs.addTab(self.make_fan_tab(), "Fan")

        # Auto refresh 2s for RPM
        self.timer = QTimer(self)
        self.timer.timeout.connect(self.refresh_status)
        self.timer.start(2000)
        self.refresh_status()

    def make_kb_tab(self):
        w = QWidget()
        lay = QVBoxLayout(w)

        # Color preview
        self.kb_preview = QFrame()
        self.kb_preview.setFixedHeight(56)
        self.kb_preview.setStyleSheet("background:#323232; border-radius:8px;")
        lay.addWidget(self.kb_preview)

        # RGB sliders 0-255 -> level 0-50
        grid = QGridLayout()
        self.sliders = {}
        self.spin = {}
        for i, c in enumerate(("R","G","B")):
            lab = QLabel(c)
            lab.setStyleSheet("font-weight:bold;")
            grid.addWidget(lab, i, 0)
            sld = QSlider(Qt.Horizontal)
            sld.setRange(0, 255)
            sld.setValue(0)
            sp = QSpinBox()
            sp.setRange(0, 255)
            grid.addWidget(sld, i, 1)
            grid.addWidget(sp, i, 2)
            sld.valueChanged.connect(lambda v, cc=c, sp=sp: sp.setValue(v))
            sp.valueChanged.connect(lambda v, s=sld: s.setValue(v))
            sld.valueChanged.connect(lambda v: self.update_preview())
            self.sliders[c] = sld
            self.spin[c] = sp
        # init from EC
        try:
            r,g,b = map(int, read_attr(self.dev, "rgb").split())
            # r,g,b are levels 0-50 -> map back approx *5
            for c, lvl in zip(("R","G","B"), (r,g,b)):
                val = min(255, lvl*5)
                self.sliders[c].setValue(val)
        except: pass
        lay.addLayout(grid)

        h = QHBoxLayout()
        btn_apply = QPushButton("Apply RGB")
        btn_apply.clicked.connect(self.apply_rgb)
        btn_rainbow = QPushButton("Rainbow")
        btn_rainbow.clicked.connect(self.apply_rainbow)
        h.addWidget(btn_apply); h.addWidget(btn_rainbow)
        lay.addLayout(h)

        # Brightness + power
        grp = QGroupBox("Brightness / Power")
        gl = QGridLayout(grp)
        gl.addWidget(QLabel("Brightness 0-4"), 0, 0)
        self.cb_bright = QComboBox()
        self.cb_bright.addItems(["0","1","2","3","4"])
        try: self.cb_bright.setCurrentText(read_attr(self.dev,"brightness"))
        except: pass
        btn_b = QPushButton("Set")
        btn_b.clicked.connect(lambda: self.write_simple("brightness", self.cb_bright.currentText()))
        gl.addWidget(self.cb_bright,0,1); gl.addWidget(btn_b,0,2)
        gl.addWidget(QLabel("Keyboard power"),1,0)
        self.cb_kbpower = QComboBox(); self.cb_kbpower.addItems(["on","off"])
        try:
            v = read_attr(self.dev,"keyboard_power")
            self.cb_kbpower.setCurrentText("on" if v=="1" else "off")
        except: pass
        btn_kb = QPushButton("Set")
        btn_kb.clicked.connect(lambda: self.write_simple("keyboard_power", "1" if self.cb_kbpower.currentText()=="on" else "0"))
        gl.addWidget(self.cb_kbpower,1,1); gl.addWidget(btn_kb,1,2)
        lay.addWidget(grp)
        lay.addStretch()
        return w

    def make_power_tab(self):
        w = QWidget()
        lay = QVBoxLayout(w)
        # Battery health
        g = QGroupBox("Battery health 0x07A6")
        hl = QHBoxLayout(g)
        self.cb_bat = QComboBox()
        self.cb_bat.addItems(["long-life","balanced","workstation"])
        try: self.cb_bat.setCurrentText(read_attr(self.dev,"battery_health"))
        except: pass
        btn = QPushButton("Apply")
        btn.clicked.connect(lambda: self.write_simple("battery_health", self.cb_bat.currentText()))
        hl.addWidget(QLabel("Preset")); hl.addWidget(self.cb_bat,1); hl.addWidget(btn)
        lay.addWidget(g)

        # USB / AC
        g2 = QGroupBox("Shutdown USB / AC Recovery (mutual exclusion)")
        gl = QGridLayout(g2)
        for i, (lbl, attr) in enumerate([("Shutdown USB 0x0767", "shutdown_usb_power"), ("AC Recovery 0x0726", "ac_recovery")]):
            gl.addWidget(QLabel(lbl), i, 0)
            cb = QComboBox(); cb.addItems(["0","1"])
            try: cb.setCurrentText(read_attr(self.dev, attr))
            except: pass
            btn = QPushButton("Set")
            # capture
            btn.clicked.connect(lambda _, a=attr, c=cb: self.write_simple(a, c.currentText()))
            gl.addWidget(cb, i, 1); gl.addWidget(btn, i, 2)
            setattr(self, f"cb_{attr}", cb)
        lay.addWidget(g2)

        # Quiet / Smart
        g3 = QGroupBox("Quiet / SmartBalance")
        gl3 = QGridLayout(g3)
        for i, (lbl, attr) in enumerate([("Quiet mode 0x07A5 bit2", "quiet_mode"), ("Smart Balance 0x07AC bit1","smart_balance")]):
            gl3.addWidget(QLabel(lbl), i, 0)
            cb = QComboBox(); cb.addItems(["0","1"])
            try: cb.setCurrentText(read_attr(self.dev, attr))
            except: pass
            btn = QPushButton("Set")
            btn.clicked.connect(lambda _, a=attr, c=cb: self.write_simple(a, c.currentText()))
            gl3.addWidget(cb,i,1); gl3.addWidget(btn,i,2)
            setattr(self, f"cb_{attr}", cb)
        lay.addWidget(g3)
        lay.addStretch()
        return w

    def make_fan_tab(self):
        w = QWidget()
        lay = QVBoxLayout(w)
        # Fan mode + duty
        h = QHBoxLayout()
        h.addWidget(QLabel("Mode 0x0751"))
        self.cb_fanmode = QComboBox()
        self.cb_fanmode.addItems(["normal","turbo","fanboost","custom","user-level1","user-level2","user-level3","user-level4","user-level5"])
        try:
            m = read_attr(self.dev,"fan_mode").strip()
            # map file content like "normal" or "fanboost" etc
            idx = self.cb_fanmode.findText(m)
            if idx>=0: self.cb_fanmode.setCurrentIndex(idx)
        except: pass
        btn_m = QPushButton("Set")
        btn_m.clicked.connect(lambda: self.write_simple("fan_mode", self.cb_fanmode.currentText()))
        h.addWidget(self.cb_fanmode,1); h.addWidget(btn_m)
        lay.addLayout(h)

        # duty
        g = QGroupBox("Manual duty (implies custom 0x80) 0x075B/C")
        gl = QGridLayout(g)
        self.sp_left = QSpinBox(); self.sp_left.setRange(0,100)
        self.sp_right = QSpinBox(); self.sp_right.setRange(0,100)
        try:
            l,r = map(int, read_attr(self.dev,"fan_duty").split())
            self.sp_left.setValue(l); self.sp_right.setValue(r)
        except: pass
        gl.addWidget(QLabel("Left %"),0,0); gl.addWidget(self.sp_left,0,1)
        gl.addWidget(QLabel("Right %"),0,2); gl.addWidget(self.sp_right,0,3)
        btn_d = QPushButton("Apply 40 40")
        btn_d.clicked.connect(self.apply_duty)
        gl.addWidget(btn_d,0,4)
        lay.addWidget(g)

        # fan curve
        self.fan_curve = FanCurveWidget(self.dev)
        lay.addWidget(self.fan_curve, 1)

        # RPM + default
        h2 = QHBoxLayout()
        self.lbl_rpm = QLabel("RPM --")
        self.lbl_rpm.setStyleSheet("font-family: monospace;")
        h2.addWidget(self.lbl_rpm,1)
        lay.addLayout(h2)
        return w

    def update_preview(self):
        r = self.sliders["R"].value()
        g = self.sliders["G"].value()
        b = self.sliders["B"].value()
        self.kb_preview.setStyleSheet(f"background: rgb({r},{g},{b}); border-radius:8px; border:1px solid #555;")

    def apply_rgb(self):
        r = rgb_to_level(self.sliders["R"].value())
        g = rgb_to_level(self.sliders["G"].value())
        b = rgb_to_level(self.sliders["B"].value())
        err = write_attr(self.dev, "rgb", f"{r} {g} {b}")
        if err:
            QMessageBox.warning(self, "RGB", err)
            return
        # also set brightness 4 for visibility
        write_attr(self.dev, "brightness", "4")
        self.refresh_status()

    def apply_rainbow(self):
        err = write_attr(self.dev, "effect", "rainbow")
        if err:
            QMessageBox.warning(self, "effect", err)
        else:
            self.refresh_status()

    def apply_duty(self):
        l = self.sp_left.value(); r = self.sp_right.value()
        err = write_attr(self.dev, "fan_duty", f"{l} {r}")
        if err:
            QMessageBox.warning(self, "fan_duty", err)
        else:
            self.refresh_status()

    def write_simple(self, attr, val):
        err = write_attr(self.dev, attr, val)
        if err:
            QMessageBox.warning(self, attr, err)
        else:
            self.refresh_status()

    def refresh_status(self):
        if not self.dev:
            return
        try:
            proj = read_attr(self.dev,"project_id")
            kbd = read_attr(self.dev,"keyboard_id")
            mode = read_attr(self.dev,"fan_mode").strip()
            duty = read_attr(self.dev,"fan_duty")
            rpm = read_attr(self.dev,"fan_rpm")
            cpu = read_attr(self.dev,"cpu_power_limits")
            gpu = read_attr(self.dev,"gpu_power")
            quiet = read_attr(self.dev,"quiet_mode") if (self.dev/"quiet_mode").exists() else "-"
            smart = read_attr(self.dev,"smart_balance") if (self.dev/"smart_balance").exists() else "-"
            self.lbl_status.setText(f"INOU {proj}/{kbd}  fan:{mode} duty:{duty} rpm:{rpm}  CPU:{cpu} GPU:{gpu} quiet:{quiet} smart:{smart}")
            self.lbl_rpm.setText(f"RPM: {rpm}  Duty: {duty}  Mode: {mode}")
        except Exception as e:
            self.lbl_status.setText(f"refresh err: {e}")

if __name__ == "__main__":
    app = QApplication(sys.argv)
    app.setApplicationName("mechrevo-gui")
    app.setDesktopFileName("mechrevo-gui")
    # Use system theme
    app.setStyle("Fusion")
    win = MainWindow()
    win.show()
    sys.exit(app.exec_())
