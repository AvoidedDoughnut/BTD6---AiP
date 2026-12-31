@echo off
setlocal
pushd "%~dp0" || exit /b 1
dotnet run --project AiP.csproj
set "result=%errorlevel%"
popd
pause
exit /b %result%
