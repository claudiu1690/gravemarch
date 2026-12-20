@echo off
rem Gravemarch hall sandbox, character select state: Mid: the Knight-Marshal has 4 of 7 Loadouts open (mock Deeds held in memory).
rem Saves go to Saves\mid beside this file (reset on every launch). Never the player's own save folder.
cd /d "%~dp0"
if exist "%~dp0Saves\mid" rmdir /s /q "%~dp0Saves\mid"
start "" "%~dp0Gravemarch.exe" -savedir "%~dp0Saves\mid" -deedsmock -charselstate mid
