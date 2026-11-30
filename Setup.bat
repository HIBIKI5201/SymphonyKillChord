@echo off
rem Double-click this file after cloning to set up the project (git submodules, git config, Unity check).
rem It also moves files left in the old layout (before the Unity project moved to KillChordUnity) to the new places.
rem Pass -Check to only verify without changing anything.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0KillChordConductor\Tools\ProjectSetup\Setup-Project.ps1" %*
pause
