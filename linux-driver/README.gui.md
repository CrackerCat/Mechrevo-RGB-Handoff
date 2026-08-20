# Mechrevo X6DR55 GUI / niri 插件

`mechrevo_gui.py` — PyQt5 结构化控制面板，`niri_mechrevo.py` — niri 快捷动作。均只经 `inou_ec` 解码 sysfs，无裸 EC。

## 依赖
```bash
sudo pacman -S python-pyqt5 libnotify  # notify-send 可选
cd linux-driver && make && sudo insmod ./inou_ec.ko
```

## GUI
```bash
sudo -E python3 ./mechrevo_gui.py
# 或 pkexec 弹窗提权
pkexec python3 ./mechrevo_gui.py
```
功能：Keyboard (RGB 0-255→level, brightness, rainbow, power) / Power (battery_health, shutdown_usb, ac_recovery 互斥, quiet 0x07A5, smart 0x07AC) / Fan (mode 0x0751 0x00/0x10/0xA0/0x80, duty, curve 96B, slot 1/2/3, RPM)

## niri 集成
```bash
# 复制示例绑定
cp ./niri_integration.kdl ~/.config/niri/mechrevo.kdl
# 在 ~/.config/niri/config.kdl 末尾加入
echo 'include "mechrevo.kdl"' >> ~/.config/niri/config.kdl
niri msg action load-config-file
```
默认绑定：
- `Mod+M` 打开 GUI（浮动窗口）
- `Mod+Shift+F` 狂暴/均衡切换 `fanboost-toggle` `0xA0`
- `Mod+Ctrl+F` 循环 `normal→turbo→fanboost→custom`
- `Mod+Ctrl+Q/S` 静音/智能均衡切换

窗口规则已使 `app-id=mechrevo-gui` 浮动居中，可在 `rules.kdl` 调整。

## niri 动作 CLI
```bash
python3 ./niri_mechrevo.py status --json
python3 ./niri_mechrevo.py fanboost-toggle
python3 ./niri_mechrevo.py quiet-toggle
```

## 无 PyQt5 时
改用 `GTK` 分支（`gi` 已可用）或 `web` 后备：`python3 -m http.server` + 浏览器；当前 `tk` 未安装，`PyQt5` 为首选。
