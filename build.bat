@echo off
echo Building Leo with tag: %~1
dotnet build -c Release -p:VersionTag=%~1
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:VersionTag=%~1 -o ./publish
echo Build complete! Check publish/leo.exe
pause