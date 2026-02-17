#!/bin/bash
# start.sh - Launch all CubaTees services
# Manages: PostgreSQL (Docker), CubaTee.API (.NET), CubaTee.UI (Vite)

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"
LOG_DIR="$PROJECT_ROOT/logs"

# Load workspace port config (if present), then apply defaults
if [ -f "$PROJECT_ROOT/ports.env" ]; then
    source "$PROJECT_ROOT/ports.env"
fi
DB_PORT=${DB_PORT:-5434}
API_PORT=${API_PORT:-5026}
FRONTEND_PORT=${FRONTEND_PORT:-8080}

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
NC='\033[0m'

# PID tracking for cleanup
PIDS=()
SERVICES=()

cleanup() {
    echo ""
    echo -e "${YELLOW}Shutting down services...${NC}"

    # Kill tracked background processes in reverse order
    for ((i=${#PIDS[@]}-1; i>=0; i--)); do
        local pid="${PIDS[$i]}"
        local svc="${SERVICES[$i]}"
        if kill -0 "$pid" 2>/dev/null; then
            echo "  Stopping $svc (PID $pid)..."
            kill "$pid" 2>/dev/null || true
            # Wait briefly for graceful shutdown
            for j in $(seq 1 5); do
                kill -0 "$pid" 2>/dev/null || break
                sleep 1
            done
            # Force kill if still running
            kill -9 "$pid" 2>/dev/null || true
        fi
    done

    # Stop Docker containers
    echo "  Stopping PostgreSQL..."
    docker compose -f "$PROJECT_ROOT/docker-compose.yml" down 2>/dev/null || true

    # Wait for all processes
    for pid in "${PIDS[@]}"; do
        wait "$pid" 2>/dev/null || true
    done

    echo -e "${GREEN}All services stopped.${NC}"
    exit 0
}

trap cleanup SIGINT SIGTERM

log_step() {
    echo -e "\n${CYAN}[$1]${NC} $2"
}

log_ok() {
    echo -e "  ${GREEN}✓${NC} $1"
}

log_warn() {
    echo -e "  ${YELLOW}!${NC} $1"
}

log_fail() {
    echo -e "  ${RED}✗${NC} $1"
}

# Check if a port is listening (Git Bash on Windows / WSL2)
port_listening() {
    local port=$1
    if netstat -an 2>/dev/null | grep -q ":${port} .*LISTENING"; then
        return 0
    fi
    if ss -tln 2>/dev/null | grep -q ":${port} "; then
        return 0
    fi
    # Also check Windows side for processes bound to Windows localhost
    if command -v netstat.exe > /dev/null 2>&1 && netstat.exe -an 2>/dev/null | grep -q ":${port} .*LISTENING"; then
        return 0
    fi
    return 1
}

wait_for_port() {
    local port=$1
    local name=$2
    local max_wait=${3:-30}
    local elapsed=0

    while ! port_listening "$port"; do
        if [ $elapsed -ge $max_wait ]; then
            log_fail "$name did not start within ${max_wait}s on port $port"
            return 1
        fi
        sleep 1
        elapsed=$((elapsed + 1))
    done
    log_ok "$name is listening on port $port (${elapsed}s)"
    return 0
}

wait_for_http() {
    local url=$1
    local name=$2
    local max_wait=${3:-30}
    local elapsed=0

    while true; do
        # Try WSL curl first, then Windows curl.exe for cross-boundary reach
        if curl -sf -o /dev/null -k "$url" 2>/dev/null; then
            break
        elif command -v curl.exe > /dev/null 2>&1 && curl.exe -sf -o NUL -k "$url" 2>/dev/null; then
            break
        fi
        if [ $elapsed -ge $max_wait ]; then
            log_fail "$name not responding at $url within ${max_wait}s"
            return 1
        fi
        sleep 1
        elapsed=$((elapsed + 1))
    done
    log_ok "$name responding at $url (${elapsed}s)"
    return 0
}

find_available_port() {
    local port=$1
    local max_port=$((port + 10))
    while [ $port -le $max_port ]; do
        if ! port_listening "$port"; then
            echo "$port"
            return 0
        fi
        port=$((port + 1))
    done
    return 1
}

# Check if Docker daemon is fully operational
docker_ready() {
    docker version --format '{{.Server.Version}}' > /dev/null 2>&1
}

# Ensure Docker Desktop is running (Windows + Git Bash / WSL2)
ensure_docker() {
    if docker_ready; then
        log_ok "Docker Desktop is already running"
        return 0
    fi

    echo "  Docker Desktop is not running. Launching..."

    local docker_exe="/c/Program Files/Docker/Docker/Docker Desktop.exe"
    if [ ! -f "$docker_exe" ]; then
        log_fail "Docker Desktop not found at: $docker_exe"
        echo "    Install from: https://docs.docker.com/desktop/install/windows-install/"
        return 1
    fi

    "$docker_exe" &
    disown 2>/dev/null || true

    local max_wait=180
    local elapsed=0
    echo "  Waiting for Docker engine to be ready (up to ${max_wait}s)..."

    while ! docker_ready; do
        if [ $elapsed -ge $max_wait ]; then
            log_fail "Docker Desktop did not start within ${max_wait}s"
            echo "    Try launching Docker Desktop manually and re-run this script."
            return 1
        fi
        sleep 3
        elapsed=$((elapsed + 3))
        if (( elapsed % 15 == 0 )); then
            echo "  ... waiting (${elapsed}s)"
        fi
    done

    log_ok "Docker Desktop is ready (${elapsed}s)"
    return 0
}

mkdir -p "$LOG_DIR"

echo ""
echo "========================================="
echo "  CubaTees - Starting Up"
echo "========================================="

# ─────────────────────────────────────────────
# Step 1/3: Docker Desktop + PostgreSQL
# ─────────────────────────────────────────────
log_step "1/3" "Ensuring Docker Desktop is running..."

if ! ensure_docker; then
    exit 1
fi

echo ""
log_step "1/3" "Starting PostgreSQL..."

if port_listening "$DB_PORT"; then
    log_ok "PostgreSQL is already running on port $DB_PORT"
else
    export DB_PORT
    docker compose -f "$PROJECT_ROOT/docker-compose.yml" up -d postgres 2>&1 | tail -1

    if ! wait_for_port "$DB_PORT" "PostgreSQL" 30; then
        log_fail "PostgreSQL failed to start. Check: docker compose logs postgres"
        exit 1
    fi
fi

# Wait for Docker healthcheck to pass
echo "  Running PostgreSQL healthchecks..."
local_max=30
local_elapsed=0
while true; do
    health=$(docker inspect --format='{{.State.Health.Status}}' cubatee-postgres 2>/dev/null || echo "unknown")
    if [ "$health" = "healthy" ]; then
        log_ok "Container healthcheck passed (pg_isready)"
        break
    fi
    if [ $local_elapsed -ge $local_max ]; then
        log_fail "PostgreSQL container did not become healthy within ${local_max}s (status: $health)"
        echo "    Check: docker compose -f $PROJECT_ROOT/docker-compose.yml logs postgres"
        exit 1
    fi
    sleep 2
    local_elapsed=$((local_elapsed + 2))
done

# ─────────────────────────────────────────────
# Step 2/3: CubaTee.API
# ─────────────────────────────────────────────
log_step "2/3" "Starting CubaTee.API..."

if port_listening "$API_PORT"; then
    log_ok "CubaTee.API is already running on port $API_PORT"
else
    # Use dotnet.exe on WSL since .NET SDK is installed on Windows side
    DOTNET_CMD="dotnet"
    API_PROJECT="$PROJECT_ROOT/app/server/CubaTee.API.csproj"
    if [ ! -x "$(command -v dotnet 2>/dev/null)" ] && command -v dotnet.exe > /dev/null 2>&1; then
        DOTNET_CMD="dotnet.exe"
        # Convert WSL path to Windows path for dotnet.exe
        API_PROJECT="$(wslpath -w "$API_PROJECT")"
    fi
    $DOTNET_CMD run --project "$API_PROJECT" --urls "http://localhost:$API_PORT" \
        > "$LOG_DIR/api.log" 2>&1 &
    PIDS+=($!)
    SERVICES+=("CubaTee.API")

    if wait_for_http "http://localhost:$API_PORT/swagger/index.html" "CubaTee.API" 120; then
        log_ok "CubaTee.API ready"
    else
        log_fail "CubaTee.API failed. Check: $LOG_DIR/api.log"
        exit 1
    fi
fi

# ─────────────────────────────────────────────
# Step 3/3: CubaTee.UI
# ─────────────────────────────────────────────
log_step "3/3" "Starting CubaTee.UI..."

UI_DIR="$PROJECT_ROOT/app/client"
UI_PREFERRED_PORT=$FRONTEND_PORT
UI_PORT=$UI_PREFERRED_PORT

# Check if UI is already running on one of our ports
UI_ALREADY_RUNNING=false
for check_port in $(seq $UI_PREFERRED_PORT $((UI_PREFERRED_PORT + 10))); do
    if port_listening "$check_port"; then
        if [ -f "$LOG_DIR/ui.log" ] && grep -q "localhost:${check_port}" "$LOG_DIR/ui.log" 2>/dev/null; then
            UI_PORT=$check_port
            UI_ALREADY_RUNNING=true
            log_ok "CubaTee.UI is already running on port $UI_PORT"
            break
        fi
    fi
done

if [ "$UI_ALREADY_RUNNING" = false ]; then
    UI_PORT=$(find_available_port $UI_PREFERRED_PORT) || {
        log_fail "No available port in range ${UI_PREFERRED_PORT}-$((UI_PREFERRED_PORT + 10))"
        exit 1
    }

    if [ "$UI_PORT" != "$UI_PREFERRED_PORT" ]; then
        log_warn "Port $UI_PREFERRED_PORT is in use — using port $UI_PORT instead"
    fi

    # Install deps if needed
    if [ ! -d "$UI_DIR/node_modules" ]; then
        echo "  Installing npm dependencies..."
        (cd "$UI_DIR" && npm install --silent) > "$LOG_DIR/npm-install.log" 2>&1
    fi

    (cd "$UI_DIR" && npm run dev -- --port "$UI_PORT") > "$LOG_DIR/ui.log" 2>&1 &
    PIDS+=($!)
    SERVICES+=("CubaTee.UI")

    if wait_for_port "$UI_PORT" "CubaTee.UI" 20; then
        log_ok "CubaTee.UI ready"
    else
        log_fail "CubaTee.UI failed. Check: $LOG_DIR/ui.log"
        exit 1
    fi
fi

# ─────────────────────────────────────────────
# Open CubaTees in browser
# ─────────────────────────────────────────────
UI_URL="http://localhost:${UI_PORT}"
echo ""
echo "  Opening CubaTees at ${UI_URL}..."
if command -v powershell.exe > /dev/null 2>&1; then
    powershell.exe -NoProfile -Command "Start-Process '${UI_URL}'" 2>/dev/null &
elif command -v xdg-open > /dev/null 2>&1; then
    xdg-open "${UI_URL}" 2>/dev/null &
elif command -v start > /dev/null 2>&1; then
    start "${UI_URL}" 2>/dev/null &
fi

# ─────────────────────────────────────────────
# Summary
# ─────────────────────────────────────────────
echo ""
echo "========================================="
echo "  CubaTees - All Running"
echo "========================================="
echo ""
echo "  Service          URL                              Port"
echo "  ───────────────  ───────────────────────────────  ────"
printf "  PostgreSQL       localhost                         %s\n" "$DB_PORT"
printf "  CubaTee.API      http://localhost:%s/swagger     %s\n" "$API_PORT" "$API_PORT"
printf "  CubaTee.UI       %-32s %s\n" "${UI_URL}" "${UI_PORT}"
echo ""
echo "  Logs: $LOG_DIR/"
echo ""
echo "  Press Ctrl+C to stop all services."
echo ""

# Keep running until interrupted
wait
