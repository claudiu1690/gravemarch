@echo off
rem Gravemarch hall sandbox, character select state: Both heroes on the march (Knight on Rimebound, Sorcerer on Tide-Caller), back on step 1.
rem Saves go to Saves\bothmarch beside this file (reset on every launch). Never the player's own save folder.
cd /d "%~dp0"
if exist "%~dp0Saves\bothmarch" rmdir /s /q "%~dp0Saves\bothmarch"
start "" "%~dp0Gravemarch.exe" -savedir "%~dp0Saves\bothmarch" -deedsmock -charselstate bothmarch
