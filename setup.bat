@echo off
setlocal
chcp 65001 >nul

echo ===================================================
echo   Configurando ambiente do CollisionSIM (Windows)
echo ===================================================
echo.

:: Verifica se o .NET SDK 10.0 ja esta instalado
where dotnet >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    dotnet --list-sdks | findstr /B "10\." >nul 2>&1
    if %ERRORLEVEL% EQU 0 (
        echo [OK] .NET SDK 10.0 ja esta instalado.
        goto :restore_deps
    )
)

echo [INFO] .NET SDK 10.0 nao encontrado. Instalando via winget...
where winget >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    echo [ERRO] O winget nao foi encontrado neste sistema.
    echo Baixe e instale o .NET 10.0 manualmente em: https://dotnet.microsoft.com/download/dotnet/10.0
    exit /b 1
)

winget install Microsoft.DotNet.SDK.10 --accept-package-agreements --accept-source-agreements
if %ERRORLEVEL% NEQ 0 (
    echo [ERRO] Falha ao instalar o .NET SDK 10.0 via winget.
    exit /b 1
)

:: Garante que o dotnet recem-instalado esteja acessivel nesta sessao
if exist "%ProgramFiles%\dotnet\dotnet.exe" (
    set "PATH=%ProgramFiles%\dotnet;%PATH%"
)

:restore_deps
echo.
echo [INFO] Baixando dependencias NuGet (Raylib-cs e ImGui.NET)...
dotnet restore "%~dp0CollisionSIM.csproj"
if %ERRORLEVEL% NEQ 0 (
    echo [ERRO] Falha ao restaurar os pacotes do projeto.
    exit /b 1
)

echo.
echo [INFO] Compilando o projeto para validar a instalacao...
dotnet build "%~dp0CollisionSIM.csproj" --no-restore
if %ERRORLEVEL% NEQ 0 (
    echo [ERRO] Falha ao compilar o projeto.
    exit /b 1
)

echo.
echo ===================================================
echo   Instalacao concluida com sucesso!
echo   Para executar o simulador, rode: dotnet run
echo ===================================================
endlocal
pause
