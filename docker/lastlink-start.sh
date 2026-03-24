#!/usr/bin/env bash
# ============================================
# Last Link - Docker Environment Startup
# ============================================
# Sobe todos os servicos e aguarda ficarem healthy.

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
TIMEOUT=300

if [ -t 1 ]; then
    RED='\033[0;31m' GREEN='\033[0;32m' YELLOW='\033[1;33m' BLUE='\033[0;34m' NC='\033[0m'
else
    RED='' GREEN='' YELLOW='' BLUE='' NC=''
fi

log_info()    { echo -e "${BLUE}[INFO]${NC}  $1"; }
log_success() { echo -e "${GREEN}[OK]${NC}    $1"; }
log_warn()    { echo -e "${YELLOW}[WARN]${NC}  $1"; }
log_error()   { echo -e "${RED}[ERROR]${NC} $1"; }

echo ""
echo "============================================"
echo " Last Link - Starting Environment"
echo "============================================"
echo ""

cd "$SCRIPT_DIR"

if ! command -v docker &>/dev/null; then
    log_error "Docker nao encontrado. Instale o Docker Desktop."
    exit 1
fi

if ! docker info &>/dev/null 2>&1; then
    log_error "Docker daemon nao esta rodando. Inicie o Docker Desktop."
    exit 1
fi

log_info "Subindo docker compose..."
docker compose up -d

EMULATOR_HTTP_PORT="${EMULATOR_HTTP_PORT:-5300}"
HEALTH_URL="http://localhost:${EMULATOR_HTTP_PORT}/health"

log_info "Aguardando Service Bus Emulator ficar healthy (timeout: ${TIMEOUT}s)..."
log_info "Health URL: ${HEALTH_URL}"
echo ""

elapsed=0
while true; do
    if [ $elapsed -ge "$TIMEOUT" ]; then
        log_error "Timeout de ${TIMEOUT}s atingido."
        echo ""
        docker compose ps
        echo ""
        log_error "Verifique os logs: docker compose logs servicebus-emulator"
        exit 1
    fi

    http_code=$(curl -s -o /dev/null -w "%{http_code}" "$HEALTH_URL" 2>/dev/null || echo "000")

    if [ "$http_code" = "200" ]; then
        echo ""
        break
    fi

    sleep 5
    elapsed=$((elapsed + 5))
    printf "\r  Aguardando: %ds / %ds (HTTP: %s)" "$elapsed" "$TIMEOUT" "$http_code"
done

echo ""
echo "============================================"
echo -e "${GREEN} Todos os servicos estao UP${NC}"
echo "============================================"
echo ""

docker compose ps

echo ""
log_success "Ambiente pronto!"

echo ""
log_info "Para parar: docker compose down"
log_info "Para ver logs: docker compose logs -f"
