#!/usr/bin/env bash
# ============================================
# Last Link - Back-end E2E Tests
# ============================================
# Testa o fluxo completo das APIs com autenticação.
# Requer: Identity API (5029) + Receivables API (5028) rodando

set -euo pipefail

RECEIVABLES="http://localhost:5028/api/v1"
IDENTITY="http://localhost:5029/api/v1"

# Admin padrão do sistema
ADMIN_EMAIL="admin@lastlink.com"
ADMIN_PASSWORD="Admin123!"
ADMIN_NAME="Super Admin"

# Creator único por execução
CODE=$(printf "%03d" $((RANDOM % 1000)))
CREATOR_EMAIL="creator-e2e-${CODE}@lastlink.com"
CREATOR_PASSWORD="Creator123!"
CREATOR_NAME="Cliente - Creator E2E - ${CODE}"

PASSED=0
FAILED=0
ADMIN_TOKEN=""
CREATOR_TOKEN=""
CREATOR_ID=""

if [ -t 1 ]; then
    RED='\033[0;31m' GREEN='\033[0;32m' YELLOW='\033[1;33m' BLUE='\033[0;34m' NC='\033[0m'
else
    RED='' GREEN='' YELLOW='' BLUE='' NC=''
fi

assert_status() {
    local test_name=$1
    local expected=$2
    local actual=$3

    if [ "$actual" = "$expected" ]; then
        echo -e "${GREEN}[PASS]${NC} $test_name (HTTP $actual)"
        PASSED=$((PASSED + 1))
    else
        echo -e "${RED}[FAIL]${NC} $test_name (esperado HTTP $expected, recebeu HTTP $actual)"
        FAILED=$((FAILED + 1))
    fi
}

assert_json_field() {
    local test_name=$1
    local json=$2
    local field=$3
    local expected=$4

    local actual
    actual=$(echo "$json" | python3 -c "import sys,json; print(json.load(sys.stdin).get('$field',''))" 2>/dev/null || echo "PARSE_ERROR")

    if [ "$actual" = "$expected" ]; then
        echo -e "${GREEN}[PASS]${NC} $test_name ($field = $expected)"
        PASSED=$((PASSED + 1))
    else
        echo -e "${RED}[FAIL]${NC} $test_name ($field esperado '$expected', recebeu '$actual')"
        FAILED=$((FAILED + 1))
    fi
}

assert_json_count() {
    local test_name=$1
    local json=$2
    local expected=$3

    local actual
    actual=$(echo "$json" | python3 -c "import sys,json; print(len(json.load(sys.stdin)))" 2>/dev/null || echo "0")

    if [ "$actual" = "$expected" ]; then
        echo -e "${GREEN}[PASS]${NC} $test_name ($actual itens)"
        PASSED=$((PASSED + 1))
    else
        echo -e "${RED}[FAIL]${NC} $test_name (esperado $expected itens, recebeu $actual)"
        FAILED=$((FAILED + 1))
    fi
}

# Chamada autenticada para o Receivables API
call() {
    local method=$1
    local url=$2
    local token=$3
    local data=${4:-}

    if [ -n "$data" ]; then
        curl -s -w "\n%{http_code}" -X "$method" "$RECEIVABLES/$url" \
          -H "Content-Type: application/json" \
          -H "Authorization: Bearer $token" \
          -d "$data"
    else
        curl -s -w "\n%{http_code}" -X "$method" "$RECEIVABLES/$url" \
          -H "Authorization: Bearer $token"
    fi
}

# Chamada sem autenticação
call_public() {
    local method=$1
    local url=$2
    curl -s -w "\n%{http_code}" -X "$method" "$RECEIVABLES/$url"
}

parse_response() {
    HTTP=$(echo "$RESPONSE" | tail -1)
    JSON=$(echo "$RESPONSE" | sed '$d')
}

get_field() {
    echo "$JSON" | python3 -c "import sys,json; print(json.load(sys.stdin).get('$1',''))" 2>/dev/null || echo ""
}

get_token() {
    echo "$1" | python3 -c "import sys,json; print(json.load(sys.stdin).get('token',''))" 2>/dev/null || echo ""
}

echo ""
echo "============================================"
echo " Last Link - Back-end E2E Tests"
echo "============================================"
echo ""
echo -e "${BLUE}[INFO]${NC}  Receivables: $RECEIVABLES"
echo -e "${BLUE}[INFO]${NC}  Identity:    $IDENTITY"
echo -e "${BLUE}[INFO]${NC}  Creator:     $CREATOR_NAME ($CREATOR_EMAIL)"
echo ""

# Verificar se as duas APIs estao rodando
HTTP_R=$(curl -s -o /dev/null -w "%{http_code}" "$RECEIVABLES/health" 2>/dev/null || echo "000")
HTTP_I=$(curl -s -o /dev/null -w "%{http_code}" "$IDENTITY/health" 2>/dev/null || echo "000")
if [ "$HTTP_R" != "200" ] || [ "$HTTP_I" != "200" ]; then
    [ "$HTTP_R" != "200" ] && echo -e "${RED}[ERROR]${NC} Receivables API nao esta rodando ($RECEIVABLES)"
    [ "$HTTP_I" != "200" ] && echo -e "${RED}[ERROR]${NC} Identity API nao esta rodando ($IDENTITY)"
    echo "         Execute: ./easy-start.sh"
    exit 1
fi

# ------------------------------------------
echo -e "${YELLOW}--- Autenticação: setup ---${NC}"
# ------------------------------------------

# Registrar admin padrão (ignora se já existe)
curl -s -X POST "$IDENTITY/auth/register" \
  -H "Content-Type: application/json" \
  -d "{\"name\":\"$ADMIN_NAME\",\"email\":\"$ADMIN_EMAIL\",\"password\":\"$ADMIN_PASSWORD\",\"role\":\"Admin\"}" > /dev/null 2>&1

# Login admin
RESPONSE=$(curl -s -w "\n%{http_code}" -X POST "$IDENTITY/auth/login" \
  -H "Content-Type: application/json" \
  -d "{\"email\":\"$ADMIN_EMAIL\",\"password\":\"$ADMIN_PASSWORD\"}")
parse_response
assert_status "Login admin" "200" "$HTTP"
ADMIN_TOKEN=$(get_token "$JSON")

# Registrar creator
RESPONSE=$(curl -s -w "\n%{http_code}" -X POST "$IDENTITY/auth/register" \
  -H "Content-Type: application/json" \
  -d "{\"name\":\"$CREATOR_NAME\",\"email\":\"$CREATOR_EMAIL\",\"password\":\"$CREATOR_PASSWORD\",\"role\":\"Creator\"}")
parse_response
assert_status "Registrar creator" "201" "$HTTP"
CREATOR_ID=$(get_field "id")

# Aguardar consumer processar evento (criar CreatorReference)
echo -e "${BLUE}[INFO]${NC}  Aguardando evento UserCreated (3s)..."
sleep 3

# Login creator
RESPONSE=$(curl -s -w "\n%{http_code}" -X POST "$IDENTITY/auth/login" \
  -H "Content-Type: application/json" \
  -d "{\"email\":\"$CREATOR_EMAIL\",\"password\":\"$CREATOR_PASSWORD\"}")
parse_response
assert_status "Login creator" "200" "$HTTP"
CREATOR_TOKEN=$(get_token "$JSON")

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Autenticação: validações ---${NC}"
# ------------------------------------------

# Sem token deve retornar 401
RESPONSE=$(call_public GET "balance/$CREATOR_ID")
parse_response
assert_status "Sem token retorna 401" "401" "$HTTP"

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Saldo ---${NC}"
# ------------------------------------------

# Admin cria saldo com pending balance
RESPONSE=$(call POST "balance" "$ADMIN_TOKEN" "{\"creator_id\":\"$CREATOR_ID\",\"creator_name\":\"$CREATOR_NAME\",\"pending_balance\":5000}")
parse_response
assert_status "Admin cria saldo" "201" "$HTTP"
assert_json_field "Saldo pendente" "$JSON" "pending_balance" "5000"
assert_json_field "Moeda BRL" "$JSON" "currency" "BRL"

# Creator consulta próprio saldo
RESPONSE=$(call GET "balance/$CREATOR_ID" "$CREATOR_TOKEN")
parse_response
assert_status "Creator consulta próprio saldo" "200" "$HTTP"
assert_json_field "Creator name" "$JSON" "creator_name" "$CREATOR_NAME"

# Creator tenta consultar saldo de outro (403)
RESPONSE=$(call GET "balance/00000000-0000-0000-0000-000000000001" "$CREATOR_TOKEN")
parse_response
assert_status "Creator nao acessa saldo de outro" "403" "$HTTP"

# Admin consulta saldo de qualquer creator
RESPONSE=$(call GET "balance/$CREATOR_ID" "$ADMIN_TOKEN")
parse_response
assert_status "Admin acessa saldo de qualquer creator" "200" "$HTTP"

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Antecipação: validações ---${NC}"
# ------------------------------------------

RESPONSE=$(call POST "advance" "$CREATOR_TOKEN" "{\"creator_id\":\"$CREATOR_ID\",\"amount\":50}")
parse_response
assert_status "Bloquear valor abaixo de R\$ 100" "400" "$HTTP"

# Creator tenta criar antecipação para outro creator (403)
RESPONSE=$(call POST "advance" "$CREATOR_TOKEN" "{\"creator_id\":\"00000000-0000-0000-0000-000000000001\",\"amount\":500}")
parse_response
assert_status "Creator nao cria antecipacao para outro" "403" "$HTTP"

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Antecipação: criar e cancelar ---${NC}"
# ------------------------------------------

RESPONSE=$(call POST "advance" "$CREATOR_TOKEN" "{\"creator_id\":\"$CREATOR_ID\",\"amount\":1000}")
parse_response
assert_status "Creator cria antecipação" "200" "$HTTP"
assert_json_field "Status pendente" "$JSON" "status" "Pending"
assert_json_field "Taxa 5%" "$JSON" "fee_amount" "50.0"
assert_json_field "Valor liquido" "$JSON" "net_amount" "950.0"
ADV_ID=$(get_field "id")

# Cancelar
RESPONSE=$(call POST "advance/$ADV_ID/cancel" "$CREATOR_TOKEN" '{"reason":"Mudei de ideia"}')
parse_response
assert_status "Creator cancela antecipação" "200" "$HTTP"
assert_json_field "Status cancelado" "$JSON" "status" "Cancelled"

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Antecipação: aprovar e recusar ---${NC}"
# ------------------------------------------

# Criar nova antecipação
RESPONSE=$(call POST "advance" "$CREATOR_TOKEN" "{\"creator_id\":\"$CREATOR_ID\",\"amount\":500}")
parse_response
ADV_APPROVE=$(get_field "id")

# Creator tenta aprovar (403)
RESPONSE=$(call POST "advance/$ADV_APPROVE/approve" "$CREATOR_TOKEN")
parse_response
assert_status "Creator nao pode aprovar" "403" "$HTTP"

# Admin aprova
RESPONSE=$(call POST "advance/$ADV_APPROVE/approve" "$ADMIN_TOKEN")
parse_response
assert_status "Admin aprova antecipação" "200" "$HTTP"
assert_json_field "Status aprovado" "$JSON" "status" "Approved"

# Criar outra para recusar
RESPONSE=$(call POST "advance" "$CREATOR_TOKEN" "{\"creator_id\":\"$CREATOR_ID\",\"amount\":200}")
parse_response
ADV_REJECT=$(get_field "id")

# Creator tenta recusar (403)
RESPONSE=$(call POST "advance/$ADV_REJECT/reject" "$CREATOR_TOKEN" '{"reason":"Motivo"}')
parse_response
assert_status "Creator nao pode recusar" "403" "$HTTP"

# Admin recusa
RESPONSE=$(call POST "advance/$ADV_REJECT/reject" "$ADMIN_TOKEN" '{"reason":"Documentação insuficiente"}')
parse_response
assert_status "Admin recusa antecipação" "200" "$HTTP"
assert_json_field "Status recusado" "$JSON" "status" "Rejected"

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Antecipação: histórico ---${NC}"
# ------------------------------------------

RESPONSE=$(call GET "advance/$ADV_APPROVE/histories" "$CREATOR_TOKEN")
parse_response
assert_status "Consultar histórico" "200" "$HTTP"

HIST_COUNT=$(echo "$JSON" | python3 -c "import sys,json; print(len(json.load(sys.stdin)))" 2>/dev/null || echo "0")
if [ "$HIST_COUNT" -ge 2 ]; then
    echo -e "${GREEN}[PASS]${NC} Histórico com pelo menos 2 entradas ($HIST_COUNT)"
    PASSED=$((PASSED + 1))
else
    echo -e "${RED}[FAIL]${NC} Histórico (esperado >= 2, recebeu $HIST_COUNT)"
    FAILED=$((FAILED + 1))
fi

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Antecipação: listagem paginada ---${NC}"
# ------------------------------------------

# Creator só vê as próprias
RESPONSE=$(call GET "advance?page=1&page_size=10" "$CREATOR_TOKEN")
parse_response
assert_status "Creator lista próprias antecipações" "200" "$HTTP"
assert_json_field "Pagina 1" "$JSON" "page" "1"

# Admin vê todas
RESPONSE=$(call GET "advance?page=1&page_size=5" "$ADMIN_TOKEN")
parse_response
assert_status "Admin lista todas antecipações" "200" "$HTTP"
assert_json_field "Page size 5" "$JSON" "page_size" "5"

RESPONSE=$(call GET "advance?page_size=200" "$ADMIN_TOKEN")
parse_response
assert_status "Page size acima de 100 limita" "200" "$HTTP"
assert_json_field "Page size limitado a 100" "$JSON" "page_size" "100"

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Taxas ---${NC}"
# ------------------------------------------

# Creator consulta própria taxa
RESPONSE=$(call GET "tax/$CREATOR_ID" "$CREATOR_TOKEN")
parse_response
assert_status "Creator consulta própria taxa" "200" "$HTTP"

# Creator tenta listar todas as taxas (403)
RESPONSE=$(call GET "tax" "$CREATOR_TOKEN")
parse_response
assert_status "Creator nao lista todas as taxas" "403" "$HTTP"

# Admin lista todas
RESPONSE=$(call GET "tax" "$ADMIN_TOKEN")
parse_response
assert_status "Admin lista todas as taxas" "200" "$HTTP"

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Saúde da API ---${NC}"
# ------------------------------------------

RESPONSE=$(call_public GET "health")
parse_response
assert_status "Health check público" "200" "$HTTP"
assert_json_field "Health status" "$JSON" "status" "Healthy"

# ------------------------------------------
echo ""
echo "============================================"
TOTAL=$((PASSED + FAILED))
if [ "$FAILED" -eq 0 ]; then
    echo -e " ${GREEN}$PASSED/$TOTAL testes passaram${NC}"
else
    echo -e " ${GREEN}$PASSED passaram${NC}, ${RED}$FAILED falharam${NC} (total: $TOTAL)"
fi
echo "============================================"
echo ""

[ "$FAILED" -eq 0 ] && exit 0 || exit 1
