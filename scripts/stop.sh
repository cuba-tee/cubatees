#!/bin/bash
# stop.sh - Stop all CubaTees services
# Can be run independently of start.sh

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"

# Load workspace port config (if present), then apply defaults
if [ -f "$PROJECT_ROOT/ports.env" ]; then
    source "$PROJECT_ROOT/ports.env"
fi
DB_PORT=${DB_PORT:-5434}
API_PORT=${API_PORT:-5026}
FRONTEND_PORT=${FRONTEND_PORT:-8080}

GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m'

echo "Stopping CubaTees services..."
echo ""

# Helper to find PID listening on a port (Git Bash + WSL compatible)
pid_on_port() {
    local port=$1
    local line
    line=$(netstat -ano 2>/dev/null | grep ":${port} .*LISTENING" | head -1)
    if [ -n "$line" ]; then
        echo "$line" | awk '{print $NF}'
        return 0
    fi
    # Fallback: lsof for WSL/Linux
    lsof -ti :"$port" 2>/dev/null || true
}

# Helper to kill process on a port
stop_on_port() {
    local port=$1
    local name=$2
    local pid
    pid=$(pid_on_port "$port")
    if [ -n "$pid" ] && [ "$pid" != "0" ]; then
        taskkill //F //PID "$pid" > /dev/null 2>&1 || kill "$pid" 2>/dev/null || true
        echo -e "  ${GREEN}✓${NC} $name stopped (port $port, PID $pid)"
    else
        echo -e "  ${YELLOW}-${NC} $name was not running (port $port)"
    fi
}

# Stop in reverse dependency order

# 1. CubaTee.UI (port range starting from FRONTEND_PORT)
UI_STOPPED=false
for port in $(seq "$FRONTEND_PORT" "$((FRONTEND_PORT + 10))"); do
    pid=$(pid_on_port "$port")
    if [ -n "$pid" ] && [ "$pid" != "0" ]; then
        taskkill //F //PID "$pid" > /dev/null 2>&1 || kill "$pid" 2>/dev/null || true
        echo -e "  ${GREEN}✓${NC} CubaTee.UI stopped (port $port, PID $pid)"
        UI_STOPPED=true
        break
    fi
done
if [ "$UI_STOPPED" = false ]; then
    echo -e "  ${YELLOW}-${NC} CubaTee.UI was not running"
fi

# 2. CubaTee.API
stop_on_port "$API_PORT" "CubaTee.API"

# 3. PostgreSQL (Docker)
if docker info > /dev/null 2>&1; then
    if docker compose -f "$PROJECT_ROOT/docker-compose.yml" ps --status running 2>/dev/null | grep -q postgres; then
        docker compose -f "$PROJECT_ROOT/docker-compose.yml" down > /dev/null 2>&1
        echo -e "  ${GREEN}✓${NC} PostgreSQL stopped"
    else
        echo -e "  ${YELLOW}-${NC} PostgreSQL was not running"
    fi
else
    echo -e "  ${YELLOW}-${NC} Docker is not running (PostgreSQL skipped)"
fi

echo ""
echo "All services stopped."
