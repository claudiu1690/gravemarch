@echo off
rem Gravemarch hall sandbox, character select state: The Knight-Marshal on the march (a real march on Rimebound), back on step 1.
rem Saves go to Saves\knightmarch beside this file (reset on every launch). Never the player's own save folder.
cd /d "%~dp0"
if exist "%~dp0Saves\knightmarch" rmdir /s /q "%~dp0Saves\knightmarch"
start "" "%~dp0Gravemarch.exe" -savedir "%~dp0Saves\knightmarch" -deedsmock -charselstate knightmarch
