#!/usr/bin/env bash
# ============================================
# Last Link - Easy Stop
# ============================================
# Para as APIs .NET e depois os containers Docker.

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"

if [ -t 1 ]; then
    GREEN='\033[0;32m' BLUE='\033[0;34m' NC='\033[0m'
else
    GREEN='' BLUE='' NC=''
fi

log_info()    { echo -e "${BLUE}[INFO]${NC}  $1"; }
log_success() { echo -e "${GREEN}[OK]${NC}    $1"; }

echo ""
echo "============================================"
echo " Last Link - Easy Stop"
echo "============================================"
echo ""

log_info "Parando serviços..."
pkill -f "LastLink.Receivables.Api" 2>/dev/null && log_success "Receivables API parada." || log_success "Receivables API nao estava rodando."
pkill -f "LastLink.Identity.Api" 2>/dev/null && log_success "Identity API parada." || log_success "Identity API nao estava rodando."
pkill -f "vite" 2>/dev/null && log_success "Portal parado." || log_success "Portal nao estava rodando."

log_info "Parando containers Docker..."
"$SCRIPT_DIR/docker/lastlink-stop.sh"
