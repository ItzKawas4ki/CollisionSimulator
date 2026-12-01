#!/usr/bin/env bash
set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

echo "==================================================="
echo "  Configurando ambiente do CollisionSIM (Linux/macOS)"
echo "==================================================="
echo ""

has_dotnet10() {
    command -v dotnet >/dev/null 2>&1 && dotnet --list-sdks 2>/dev/null | grep -q "^10\."
}

# 1. Instala bibliotecas graficas nativas necessarias para o Raylib no Linux
if [[ "$(uname -s)" == "Linux" ]]; then
    echo "[INFO] Verificando bibliotecas graficas nativas para o Raylib..."
    if command -v apt-get >/dev/null 2>&1; then
        sudo apt-get update
        sudo apt-get install -y curl libgl1 libx11-6 libxcursor1 libxrandr2 libxinerama1 libxi6
    elif command -v dnf >/dev/null 2>&1; then
        sudo dnf install -y curl mesa-libGL libX11 libXcursor libXrandr libXinerama libXi
    elif command -v pacman >/dev/null 2>&1; then
        sudo pacman -Sy --needed --noconfirm curl mesa libx11 libxcursor libxrandr libxinerama libxi
    fi
fi

# 2. Verifica ou instala o .NET SDK 10.0
if has_dotnet10; then
    echo "[OK] .NET SDK 10.0 ja esta instalado."
else
    echo "[INFO] .NET SDK 10.0 nao encontrado. Iniciando instalacao..."
    if [[ "$(uname -s)" == "Darwin" ]] && command -v brew >/dev/null 2>&1; then
        brew install --cask dotnet-sdk
    else
        echo "[INFO] Instalando .NET SDK 10.0 via script oficial da Microsoft..."
        curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
        chmod +x /tmp/dotnet-install.sh
        /tmp/dotnet-install.sh --channel 10.0
        rm -f /tmp/dotnet-install.sh

        export DOTNET_ROOT="$HOME/.dotnet"
        export PATH="$DOTNET_ROOT:$DOTNET_ROOT/tools:$PATH"

        echo ""
        echo "[AVISO] Caso o comando 'dotnet' nao seja reconhecido em novos terminais, adicione ao seu ~/.bashrc ou ~/.zshrc:"
        echo '  export DOTNET_ROOT="$HOME/.dotnet"'
        echo '  export PATH="$DOTNET_ROOT:$DOTNET_ROOT/tools:$PATH"'
    fi
fi

# 3. Restaura os pacotes NuGet (Raylib-cs e ImGui.NET) e compila
echo ""
echo "[INFO] Baixando dependencias NuGet (Raylib-cs e ImGui.NET)..."
dotnet restore "$SCRIPT_DIR/CollisionSIM.csproj"

echo ""
echo "[INFO] Compilando o projeto para validar a instalacao..."
dotnet build "$SCRIPT_DIR/CollisionSIM.csproj" --no-restore

echo ""
echo "==================================================="
echo "  Instalacao concluida com sucesso!"
echo "  Para executar o simulador, rode: dotnet run"
echo "==================================================="
