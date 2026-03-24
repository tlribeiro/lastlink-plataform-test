#!/usr/bin/env bash
# ============================================
# Last Link - Stop Environment
# ============================================
# Para todos os servicos mantendo volumes e dados.

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"

if [ -t 1 ]; then
    GREEN='\033[0;32m' BLUE='\033[0;34m' NC='\033[0m'
else
    GREEN='' BLUE='' NC=''
fi

echo ""
echo "============================================"
echo " Last Link - Stopping Environment"
echo "============================================"
echo ""

cd "$SCRIPT_DIR"

docker compose down

echo ""
echo -e "${GREEN}[OK]${NC}    Servicos parados."
echo -e "${BLUE}[INFO]${NC}  Volumes e dados mantidos."
echo -e "${BLUE}[INFO]${NC}  Para reiniciar: ./lastlink-start.sh"
