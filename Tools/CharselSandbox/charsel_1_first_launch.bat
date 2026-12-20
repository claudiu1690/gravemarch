@echo off
rem Gravemarch hall sandbox, character select state: First launch: no Deeds, no Lord wins, no campaign.
rem Saves go to Saves\first beside this file (reset on every launch). Never the player's own save folder.
cd /d "%~dp0"
if exist "%~dp0Saves\first" rmdir /s /q "%~dp0Saves\first"
start "" "%~dp0Gravemarch.exe" -savedir "%~dp0Saves\first" -hallwins 0 -charselstate first
