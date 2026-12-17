@echo off
setlocal
cd /d "%~dp0"
set "PYTHONHOME="
set "PYTHONPATH="
set "PYTHONNOUSERSITE=1"
set "PY=%USERPROFILE%\.local\share\retcomm\toolchains\cmake-clang-v1\latest\python\python.exe"
if not exist "%PY%" set "PY=C:\Recomp Library\crash2recomp\toolchain\python\python.exe"
if defined RE2_TOOLCHAIN set "PY=%RE2_TOOLCHAIN%\python\python.exe"
if not "%~1"=="" set "RE2_SOURCE=%~f1"
if not exist "%PY%" (
    echo Missing local RetComm CMake-Clang toolchain. See Guide.txt
    if not defined RE2_BATCH pause
    exit /b 1
)
"%PY%" -B "%~dp0build.py"
if errorlevel 1 (
    echo Build failed. Your original discs have not been modified.
    if not defined RE2_BATCH pause
    exit /b 1
)
echo Both discs are ready.
if not defined RE2_BATCH pause
