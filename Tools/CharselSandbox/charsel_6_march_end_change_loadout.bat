@echo off
rem Gravemarch hall sandbox, character select state: A real march, battle 1 lost at once, then Change Loadout opens on the march end.
rem Saves go to Saves\marchend beside this file (reset on every launch). Never the player's own save folder.
cd /d "%~dp0"
if exist "%~dp0Saves\marchend" rmdir /s /q "%~dp0Saves\marchend"
start "" "%~dp0Gravemarch.exe" -savedir "%~dp0Saves\marchend" -deedsmock -charselstate marchend
