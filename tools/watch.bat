@echo off
rem Watch the bot play on Windows (the same as tools/watch.sh). Double-click it, or run from the project folder:
rem   tools\watch.bat                 the first hour and on to Act 1, at the game's own speed
rem   set UNTIL=act3 & tools\watch.bat     further;   tools\watch.bat --from=act2   watch one part, starting further in
rem Set GODOT to the Godot 4.7 .NET exe if it isn't on the PATH, e.g.  set GODOT=C:\Godot\Godot_v4.7.1-stable_mono_win64.exe
rem While it plays: ] faster (2, 3, 4x), [ slower, H hides the words saying what it's doing and why (WATCH1).
rem The bot's log and snapshots go in builds\watch\: send that folder back afterwards.
setlocal
cd /d "%~dp0.."
if "%GODOT%"=="" set GODOT=godot
if "%UNTIL%"=="" set UNTIL=act1
if "%MINUTES%"=="" set MINUTES=180
set OUT=%CD%\builds\watch\latest
if not exist "%OUT%" mkdir "%OUT%"
echo Building the game scripts...
dotnet build game\Telo.Game.csproj --nologo -v q || goto :eof
if not exist game\.godot "%GODOT%" --headless --path game --import
echo Playing until %UNTIL%. Log and snapshots: %OUT%
"%GODOT%" --path game -- --autoplay="%OUT%" --watch --autoplay-until=%UNTIL% --autoplay-minutes=%MINUTES% %*
echo Done. Send back the folder: %OUT%
pause
