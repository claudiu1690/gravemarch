#!/bin/bash
# usage: render.sh name [name...]   (renders <name>.html -> <name>.png at 1920x1080)
D="E:/Projects/Gravemarch/docs/briefs/charsel_redesign"
for n in "$@"; do "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --allow-file-access-from-files --hide-scrollbars --force-device-scale-factor=1 --window-size=1920,1080 --screenshot="$D/$n.png" "file:///$D/$n.html" >/dev/null 2>&1; done
