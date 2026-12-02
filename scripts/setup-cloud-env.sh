#!/usr/bin/env bash
set -euo pipefail

# Idempotent, non-interactive cloud environment setup for the Nōsu monorepo.
# Invoked by .agents/environment.json from the repository root.

NODE_VERSION="26"
if [ -f .nvmrc ]; then
  NODE_VERSION="$(tr -d '[:space:]' < .nvmrc)"
fi

# Allow non-interactive shells that source ~/.bashrc via BASH_ENV to pick up PATH updates.
if [ -f "$HOME/.bashrc" ]; then
  sed -i '/case \$- in/,/esac/d' "$HOME/.bashrc" 2>/dev/null || true
fi

# Ensure Node.js matches .nvmrc via nvm when available.
NVM_SH=""
for candidate in "${NVM_DIR:-}" /opt/nvm "$HOME/.nvm"; do
  if [ -n "$candidate" ] && [ -s "$candidate/nvm.sh" ]; then
    NVM_SH="$candidate/nvm.sh"
    NVM_DIR="$candidate"
    break
  fi
done

if [ -n "$NVM_SH" ]; then
  export NVM_DIR
  # nvm.sh is not always `set -u` clean across versions; guard sourcing safely.
  set +u
  # shellcheck source=/dev/null
  . "$NVM_SH"
  if nvm which "$NODE_VERSION" >/dev/null 2>&1; then
    nvm use "$NODE_VERSION"
  else
    nvm install "$NODE_VERSION"
  fi
  nvm alias default "$NODE_VERSION"
  NODE_BIN_PATH="$(nvm which "$NODE_VERSION")"
  set -u

  NODE_DIR="$(dirname "$(dirname "$NODE_BIN_PATH")")"
  if [ -w "$NVM_DIR" ]; then
    ln -sfn "$NODE_DIR" "$NVM_DIR/current"
  fi

  export PATH="$NODE_DIR/bin:$PATH"
  PATH_EXPORT="export PATH=\"$NODE_DIR/bin:\$PATH\""
  touch "$HOME/.bashrc"
  grep -qxF "$PATH_EXPORT" "$HOME/.bashrc" || echo "$PATH_EXPORT" >> "$HOME/.bashrc"
fi

# Ensure pnpm is available for the active Node.js runtime.
if ! command -v pnpm >/dev/null 2>&1; then
  npm install -g --no-audit --no-fund pnpm
fi

# Install workspace JS/TS dependencies and Lefthook git hooks.
pnpm install --frozen-lockfile

# Restore local .NET tools (dotnet-ef) and NuGet dependencies for API and MCP tools.
dotnet tool restore
dotnet restore apps/api/Nosu.slnx
dotnet restore tools/Nosu.Tools.slnx
