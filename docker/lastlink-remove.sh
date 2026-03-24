#!/usr/bin/env bash
# ============================================
# Last Link - Remove Environment
# ============================================
# Para todos os servicos e remove containers,
# volumes, networks e imagens baixadas.
# Use para recriar o ambiente do zero.

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"

if [ -t 1 ]; then
    RED='\033[0;31m' GREEN='\033[0;32m' YELLOW='\033[1;33m' NC='\033[0m'
else
    RED='' GREEN='' YELLOW='' NC=''
fi

echo ""
echo "============================================"
echo -e " Last Link - ${RED}Remove Environment${NC}"
echo "============================================"
echo ""
echo -e "${YELLOW}[WARN]${NC}  Isso vai remover:"
echo "         - Todos os containers"
echo "         - Todos os volumes (dados do PostgreSQL, SQL Edge)"
echo "         - Networks criadas"
echo ""

read -r -p "Tem certeza? (y/N): " confirm
if [[ ! "$confirm" =~ ^[yY]$ ]]; then
    echo "Cancelado."
    exit 0
fi

cd "$SCRIPT_DIR"

echo ""
docker compose down -v --rmi local --remove-orphans 2>/dev/null

for name in servicebus-sqledge servicebus-mssql servicebus-emulator lastlink-postgres; do
    docker rm -f "$name" 2>/dev/null || true
done

docker volume prune -f 2>/dev/null || true

echo ""
echo -e "${GREEN}[OK]${NC}    Ambiente removido."
echo -e "${GREEN}[OK]${NC}    Para recriar: ./lastlink-start.sh"
