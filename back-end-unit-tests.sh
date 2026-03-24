#!/usr/bin/env bash
# ============================================
# Last Link - Back-end Unit Tests
# ============================================

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT="$SCRIPT_DIR/last-link-receivables-api/tests/LastLink.Receivables.UnitTests"

if [ -z "${DOTNET_ROOT:-}" ]; then
    DOTNET_PATH=$(command -v dotnet 2>/dev/null || true)
    if [ -n "$DOTNET_PATH" ]; then
        export DOTNET_ROOT=$(dirname "$(readlink -f "$DOTNET_PATH" 2>/dev/null || realpath "$DOTNET_PATH" 2>/dev/null || echo "$DOTNET_PATH")")
    fi
fi

if [ -t 1 ]; then
    GREEN='\033[0;32m' RED='\033[0;31m' BLUE='\033[0;34m' NC='\033[0m'
else
    GREEN='' RED='' BLUE='' NC=''
fi

echo ""
echo "============================================"
echo " Last Link - Back-end Unit Tests"
echo "============================================"
echo ""

if ! command -v dotnet &>/dev/null; then
    echo -e "${RED}[ERROR]${NC} dotnet nao encontrado."
    exit 1
fi

dotnet test "$PROJECT" --verbosity normal

echo ""
echo -e "${GREEN}[OK]${NC}    Testes finalizados."
