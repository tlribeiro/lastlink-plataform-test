#!/usr/bin/env bash
# ============================================
# Last Link - Identity API E2E Tests
# ============================================
# Testa o fluxo completo da API de identidade.
# Gera emails únicos a cada execução.
# Requer: API rodando na porta 5029

set -euo pipefail

BASE="http://localhost:5029/api/v1"
UNIQUE=$(date +%s)
CODE=$(printf "%03d" $((RANDOM % 1000)))
CREATOR_NAME="Cliente - Creator E2E - ${CODE}"
ADMIN_NAME="Cliente - Admin E2E - ${CODE}"
PASSED=0
FAILED=0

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

assert_json_not_empty() {
    local test_name=$1
    local json=$2
    local field=$3

    local actual
    actual=$(echo "$json" | python3 -c "import sys,json; v=json.load(sys.stdin).get('$field',''); print('OK' if v else 'EMPTY')" 2>/dev/null || echo "PARSE_ERROR")

    if [ "$actual" = "OK" ]; then
        echo -e "${GREEN}[PASS]${NC} $test_name ($field presente)"
        PASSED=$((PASSED + 1))
    else
        echo -e "${RED}[FAIL]${NC} $test_name ($field vazio ou ausente)"
        FAILED=$((FAILED + 1))
    fi
}

call() {
    local method=$1
    local url=$2
    local data=${3:-}

    if [ -n "$data" ]; then
        curl -s -w "\n%{http_code}" -X "$method" "$BASE/$url" \
          -H "Content-Type: application/json" \
          -d "$data"
    else
        curl -s -w "\n%{http_code}" -X "$method" "$BASE/$url"
    fi
}

parse_response() {
    HTTP=$(echo "$RESPONSE" | tail -1)
    JSON=$(echo "$RESPONSE" | sed '$d')
}

echo ""
echo "============================================"
echo " Last Link - Identity API E2E Tests"
echo "============================================"
echo ""
echo -e "${BLUE}[INFO]${NC}  Base URL: $BASE"
echo -e "${BLUE}[INFO]${NC}  Unique: $UNIQUE"
echo ""

# Verificar se API esta rodando
HTTP=$(curl -s -o /dev/null -w "%{http_code}" "$BASE/health" 2>/dev/null || echo "000")
if [ "$HTTP" != "200" ]; then
    echo -e "${RED}[ERROR]${NC} API nao esta rodando em $BASE"
    echo "         Inicie a Identity API na porta 5029"
    exit 1
fi

# ------------------------------------------
echo -e "${YELLOW}--- Saúde da API ---${NC}"
# ------------------------------------------

RESPONSE=$(call GET "health")
parse_response
assert_status "Health check" "200" "$HTTP"
assert_json_field "Health status" "$JSON" "status" "Healthy"

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Registro: Creator ---${NC}"
# ------------------------------------------

CREATOR_EMAIL="creator-${UNIQUE}@test.com"

RESPONSE=$(call POST "auth/register" "{\"name\":\"$CREATOR_NAME\",\"email\":\"$CREATOR_EMAIL\",\"password\":\"Senha123!\",\"role\":\"Creator\"}")
parse_response
assert_status "Registrar creator" "201" "$HTTP"
assert_json_field "Nome do creator" "$JSON" "name" "$CREATOR_NAME"
assert_json_field "Email do creator" "$JSON" "email" "$CREATOR_EMAIL"
assert_json_field "Role creator" "$JSON" "role" "Creator"
assert_json_not_empty "Id do creator" "$JSON" "id"

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Registro: Admin ---${NC}"
# ------------------------------------------

ADMIN_EMAIL="admin-${UNIQUE}@test.com"

RESPONSE=$(call POST "auth/register" "{\"name\":\"$ADMIN_NAME\",\"email\":\"$ADMIN_EMAIL\",\"password\":\"Senha123!\",\"role\":\"Admin\"}")
parse_response
assert_status "Registrar admin" "201" "$HTTP"
assert_json_field "Role admin" "$JSON" "role" "Admin"

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Registro: validações ---${NC}"
# ------------------------------------------

RESPONSE=$(call POST "auth/register" "{\"name\":\"Duplicado\",\"email\":\"$CREATOR_EMAIL\",\"password\":\"123456\",\"role\":\"Creator\"}")
parse_response
assert_status "Bloquear email duplicado" "400" "$HTTP"
assert_json_field "Mensagem duplicado" "$JSON" "detail" "E-mail já está em uso."

RESPONSE=$(call POST "auth/register" "{\"name\":\"Role Errada\",\"email\":\"role-${UNIQUE}@test.com\",\"password\":\"123456\",\"role\":\"SuperAdmin\"}")
parse_response
assert_status "Bloquear role invalida" "400" "$HTTP"
assert_json_field "Mensagem role" "$JSON" "detail" "Role inválida. Use 'Creator' ou 'Admin'."

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Login: Creator ---${NC}"
# ------------------------------------------

RESPONSE=$(call POST "auth/login" "{\"email\":\"$CREATOR_EMAIL\",\"password\":\"Senha123!\"}")
parse_response
assert_status "Login creator" "200" "$HTTP"
assert_json_field "Nome no login" "$JSON" "name" "$CREATOR_NAME"
assert_json_field "Email no login" "$JSON" "email" "$CREATOR_EMAIL"
assert_json_field "Role no login" "$JSON" "role" "Creator"
assert_json_not_empty "Token JWT" "$JSON" "token"
assert_json_not_empty "Data expiração" "$JSON" "expires_at"

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Login: Admin ---${NC}"
# ------------------------------------------

RESPONSE=$(call POST "auth/login" "{\"email\":\"$ADMIN_EMAIL\",\"password\":\"Senha123!\"}")
parse_response
assert_status "Login admin" "200" "$HTTP"
assert_json_field "Role admin no login" "$JSON" "role" "Admin"
assert_json_not_empty "Token JWT admin" "$JSON" "token"

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Login: validações ---${NC}"
# ------------------------------------------

RESPONSE=$(call POST "auth/login" "{\"email\":\"$CREATOR_EMAIL\",\"password\":\"senhaerrada\"}")
parse_response
assert_status "Login senha errada" "401" "$HTTP"
assert_json_field "Mensagem senha errada" "$JSON" "detail" "E-mail ou senha inválidos."

RESPONSE=$(call POST "auth/login" "{\"email\":\"naoexiste@test.com\",\"password\":\"123456\"}")
parse_response
assert_status "Login email inexistente" "401" "$HTTP"
assert_json_field "Mensagem email inexistente" "$JSON" "detail" "E-mail ou senha inválidos."

# ------------------------------------------
echo ""
echo -e "${YELLOW}--- Token JWT: validação de claims ---${NC}"
# ------------------------------------------

RESPONSE=$(call POST "auth/login" "{\"email\":\"$CREATOR_EMAIL\",\"password\":\"Senha123!\"}")
parse_response
TOKEN=$(echo "$JSON" | python3 -c "import sys,json; print(json.load(sys.stdin).get('token',''))" 2>/dev/null)

# Decodificar payload do JWT (base64)
PAYLOAD=$(echo "$TOKEN" | cut -d'.' -f2 | python3 -c "
import sys, base64, json
payload = sys.stdin.read().strip()
padding = 4 - len(payload) % 4
payload += '=' * padding
decoded = base64.urlsafe_b64decode(payload)
claims = json.loads(decoded)
print(json.dumps(claims))
" 2>/dev/null)

JWT_NAME=$(echo "$PAYLOAD" | python3 -c "import sys,json; print(json.load(sys.stdin).get('name',''))" 2>/dev/null || echo "")
JWT_EMAIL=$(echo "$PAYLOAD" | python3 -c "import sys,json; print(json.load(sys.stdin).get('email',''))" 2>/dev/null || echo "")

if [ "$JWT_NAME" = "$CREATOR_NAME" ]; then
    echo -e "${GREEN}[PASS]${NC} Claim name no JWT ($CREATOR_NAME)"
    PASSED=$((PASSED + 1))
else
    echo -e "${RED}[FAIL]${NC} Claim name no JWT (esperado '$CREATOR_NAME', recebeu '$JWT_NAME')"
    FAILED=$((FAILED + 1))
fi

if [ "$JWT_EMAIL" = "$CREATOR_EMAIL" ]; then
    echo -e "${GREEN}[PASS]${NC} Claim email no JWT ($CREATOR_EMAIL)"
    PASSED=$((PASSED + 1))
else
    echo -e "${RED}[FAIL]${NC} Claim email no JWT (esperado '$CREATOR_EMAIL', recebeu '$JWT_EMAIL')"
    FAILED=$((FAILED + 1))
fi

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
