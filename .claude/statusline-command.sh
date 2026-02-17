#!/bin/bash

# OPTIX Claude Code status line
# Shows: project name | git branch* | context % | service health dots

input=$(cat)

# Use script location to find project root (script is at .claude/statusline-command.sh)
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(dirname "$SCRIPT_DIR")"

# Extract context percentage from JSON via jq (field: context_window.used_percentage)
used_pct=$(echo "$input" | jq -r '.context_window.used_percentage // empty' 2>/dev/null)
# Fallback: grep for used_percentage (first occurrence, inside context_window object)
if [ -z "$used_pct" ]; then
  used_pct=$(echo "$input" | grep -o '"used_percentage" *: *[0-9.]*' | head -1 | grep -o '[0-9.]*$')
fi

# Colors
RST='\033[0m'
BOLD='\033[1m'
CYAN='\033[36m'
YELLOW='\033[33m'
GREEN='\033[32m'
RED='\033[31m'
LILAC='\033[38;5;183m'
DIM='\033[2m'

# --- Project name ---
project="${BOLD}${CYAN}cuba-tees${RST}"

# --- Git branch ---
branch_part=""
if git -C "$PROJECT_DIR" rev-parse --git-dir > /dev/null 2>&1; then
  branch=$(git -C "$PROJECT_DIR" --no-optional-locks rev-parse --abbrev-ref HEAD 2>/dev/null)
  if [ -n "$branch" ]; then
    dirty=""
    if ! git -C "$PROJECT_DIR" --no-optional-locks diff-index --quiet HEAD -- 2>/dev/null; then
      dirty="${YELLOW}*${RST}"
    fi
    branch_part="${LILAC}${branch}${RST}${dirty}"
  fi
fi

# --- Context usage (color-coded) ---
ctx_part=""
if [ -n "$used_pct" ]; then
  used_int=$(printf "%.0f" "$used_pct" 2>/dev/null || echo "0")
  if [ -z "$used_int" ] || [ "$used_int" = "0" ] && [ "$used_pct" != "0" ]; then
    used_int="0"
  fi
  if [ "$used_int" -lt 50 ] 2>/dev/null; then
    ctx_color="$GREEN"
  elif [ "$used_int" -lt 80 ] 2>/dev/null; then
    ctx_color="$YELLOW"
  else
    ctx_color="$RED"
  fi
  ctx_part="${ctx_color}${used_int}%${RST}"
else
  ctx_part="${DIM}-%${RST}"
fi

# --- Assemble ---
sep="${DIM}│${RST}"
printf "%b %b %b %b %b %b %b" "$project" "$sep" "$branch_part" "$sep" "$ctx_part"
