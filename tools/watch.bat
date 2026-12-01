@echo off
rem Watch the bot play on Windows (the same as tools/watch.sh). Double-click it, or run from the project folder:
rem   tools\watch.bat                 the first hour and on to Act 2, at 3x speed
rem   set UNTIL=act3 & tools\watch.bat     further;   set SPEED=1 for the game's own speed
rem Set GODOT to the Godot 4.7 .NET exe if it isn't on the PATH, e.g.  set GODOT=C:\Godot\Godot_v4.7.1-stable_mono_win64.exe
rem The bot's log and snapshots go in builds\watch\: send that folder back afterwards.
setlocal
cd /d "%~dp0.."
if "%GODOT%"=="" set GODOT=godot
if "%SPEED%"=="" set SPEED=3
if "%UNTIL%"=="" set UNTIL=act2
if "%MINUTES%"=="" set MINUTES=180
set OUT=%CD%\builds\watch\latest
if not exist "%OUT%" mkdir "%OUT%"
echo Building the game scripts...
dotnet build game\Telo.Game.csproj --nologo -v q || goto :eof
if not exist game\.godot "%GODOT%" --headless --path game --import
echo Playing: speed %SPEED%x until %UNTIL%. Log and snapshots: %OUT%
"%GODOT%" --path game -- --autoplay="%OUT%" --autoplay-speed=%SPEED% --autoplay-until=%UNTIL% --autoplay-minutes=%MINUTES% %*
echo Done. Send back the folder: %OUT%
pause
