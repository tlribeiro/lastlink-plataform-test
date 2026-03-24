#!/usr/bin/env bash
# ============================================
# Last Link - Easy Start
# ============================================
# Sobe os containers Docker, inicia as APIs .NET e o portal React

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"

if [ -t 1 ]; then
    RED='\033[0;31m' GREEN='\033[0;32m' BLUE='\033[0;34m' NC='\033[0m'
else
    RED='' GREEN='' YELLOW='' BLUE='' NC=''
fi

log_info()    { echo -e "${BLUE}[INFO]${NC}  $1"; }
log_success() { echo -e "${GREEN}[OK]${NC}    $1"; }
log_error()   { echo -e "${RED}[ERROR]${NC} $1"; }

if [ -z "${DOTNET_ROOT:-}" ]; then
    DOTNET_PATH=$(command -v dotnet 2>/dev/null || true)
    if [ -n "$DOTNET_PATH" ]; then
        export DOTNET_ROOT=$(dirname "$(readlink -f "$DOTNET_PATH" 2>/dev/null || realpath "$DOTNET_PATH" 2>/dev/null || echo "$DOTNET_PATH")")
    fi
fi

echo ""
echo "============================================"
echo " Last Link - Easy Start"
echo "============================================"
echo ""

log_info "Subindo containers Docker..."
"$SCRIPT_DIR/docker/lastlink-start.sh"

if ! command -v dotnet &>/dev/null; then
    log_error "dotnet nao encontrado. Instale o .NET 9 SDK."
    exit 1
fi

if ! command -v node &>/dev/null; then
    log_error "node nao encontrado. Instale o Node.js 18+."
    exit 1
fi

echo ""
echo "============================================"
echo " Iniciando APIs"
echo "============================================"
echo ""

LOGS_DIR="$SCRIPT_DIR/logs"
mkdir -p "$LOGS_DIR"

log_info "Iniciando Receivables API (porta 5028)..."
dotnet run --project "$SCRIPT_DIR/last-link-receivables-api/src/LastLink.Receivables.Api" --launch-profile http > "$LOGS_DIR/receivables-api.log" 2>&1 &
RECEIVABLES_PID=$!

log_info "Iniciando Identity API (porta 5029)..."
dotnet run --project "$SCRIPT_DIR/last-link-identity-api/src/LastLink.Identity.Api" --launch-profile http > "$LOGS_DIR/identity-api.log" 2>&1 &
IDENTITY_PID=$!

log_info "Aguardando APIs ficarem prontas..."
sleep 12

RECV_OK=$(curl -s -o /dev/null -w "%{http_code}" http://localhost:5028/api/v1/health 2>/dev/null || echo "000")
IDENT_OK=$(curl -s -o /dev/null -w "%{http_code}" http://localhost:5029/api/v1/health 2>/dev/null || echo "000")

echo ""
if [ "$RECV_OK" = "200" ]; then
    log_success "Receivables API  http://localhost:5028"
    log_info "  Swagger: http://localhost:5028/swagger/index.html"
else
    log_error "Receivables API nao subiu (HTTP $RECV_OK)"
fi

if [ "$IDENT_OK" = "200" ]; then
    log_success "Identity API     http://localhost:5029"
    log_info "  Swagger: http://localhost:5029/swagger/index.html"
else
    log_error "Identity API nao subiu (HTTP $IDENT_OK)"
fi

echo ""
echo "============================================"
echo " Iniciando Portal"
echo "============================================"
echo ""

PORTAL_DIR="$SCRIPT_DIR/last-link-portal"

if [ ! -d "$PORTAL_DIR/node_modules" ]; then
    log_info "Instalando dependências do portal..."
    (cd "$PORTAL_DIR" && npm install --silent) > "$LOGS_DIR/portal-install.log" 2>&1
fi

log_info "Iniciando Portal (porta 3000)..."
(cd "$PORTAL_DIR" && npm run dev) > "$LOGS_DIR/portal.log" 2>&1 &
PORTAL_PID=$!

sleep 3

PORTAL_OK=$(curl -s -o /dev/null -w "%{http_code}" http://localhost:3000 2>/dev/null || echo "000")
if [ "$PORTAL_OK" = "200" ]; then
    log_success "Portal           http://localhost:3000"
else
    log_info "Portal iniciando... (verifique em alguns segundos)"
fi

echo ""
log_info "PIDs: Receivables=$RECEIVABLES_PID, Identity=$IDENTITY_PID, Portal=$PORTAL_PID"
log_info "Para parar: ./easy-stop.sh"
log_info "Logs: tail -f logs/receivables-api.log"
log_info "Logs: tail -f logs/identity-api.log"
log_info "Logs: tail -f logs/portal.log"
echo ""

trap "kill $RECEIVABLES_PID $IDENTITY_PID $PORTAL_PID 2>/dev/null; echo ''; log_info 'Serviços parados.'; exit 0" INT TERM

wait $RECEIVABLES_PID $IDENTITY_PID $PORTAL_PID
