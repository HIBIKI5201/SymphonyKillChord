@echo off
rem Gets the project for the first time without the large Unity project, then opens KillChord Conductor.
rem This file works alone: it downloads the script body unless Get-SymphonyKillChord.ps1 is next to it.
set "KILLCHORD_GET_SCRIPT=%~dp0Get-SymphonyKillChord.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -Command "[Net.ServicePointManager]::SecurityProtocol = 'Tls12'; if (Test-Path -LiteralPath $env:KILLCHORD_GET_SCRIPT) { $body = [IO.File]::ReadAllText($env:KILLCHORD_GET_SCRIPT) } else { $body = Invoke-RestMethod 'https://raw.githubusercontent.com/HIBIKI5201/SymphonyKillChord/develop/KillChordConductor/Tools/Bootstrap/Get-SymphonyKillChord.ps1' }; & ([scriptblock]::Create($body))"
pause
