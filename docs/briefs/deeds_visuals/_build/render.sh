#!/bin/bash
# usage: render.sh [-s W,H] name [name...]   (renders <name>.html -> <name>.png; default 1920x1080)
D="E:/Projects/Gravemarch/docs/briefs/deeds_visuals"
SZ="1920,1080"
if [ "$1" = "-s" ]; then SZ="$2"; shift 2; fi
for n in "$@"; do "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --allow-file-access-from-files --hide-scrollbars --force-device-scale-factor=1 --virtual-time-budget=4000 --window-size=$SZ --screenshot="$D/$n.png" "file:///$D/$n.html?t=$RANDOM$RANDOM" >/dev/null 2>&1; done
