@echo off
rem Gravemarch hall sandbox, character select state: All Loadouts open, the Storm open for both heroes (held in memory).
rem Saves go to Saves\all beside this file (reset on every launch). Never the player's own save folder.
cd /d "%~dp0"
if exist "%~dp0Saves\all" rmdir /s /q "%~dp0Saves\all"
start "" "%~dp0Gravemarch.exe" -savedir "%~dp0Saves\all" -deedsmock all -charselstate all
