#!/usr/bin/env bash
# Builds self-contained packages of the Avalonia IDE (with the Slang middleware next to it).
# Usage: ./publish.sh [rid ...]      default: win-x64 linux-x64 osx-arm64
# Output: artifacts/<rid>/ and artifacts/slangide-<rid>.zip|.tar.gz
set -euo pipefail
cd "$(dirname "$0")"

rids=("$@")
if [ ${#rids[@]} -eq 0 ]; then rids=(win-x64 linux-x64 osx-arm64); fi

for rid in "${rids[@]}"; do
  out="artifacts/$rid"
  rm -rf "$out"
  echo "== $rid =="
  dotnet publish Slang.IDE.Avalonia -c Release -r "$rid" --self-contained -o "$out"
  # The middleware goes into the same folder; the IDE looks for it next to itself.
  dotnet publish SlangMiddleware -c Release -r "$rid" --self-contained -o "$out"
  case "$rid" in
    win-*) (cd "$out" && powershell -NoProfile -Command "Compress-Archive -Force -Path * -DestinationPath ../slangide-$rid.zip" 2>/dev/null || zip -qr "../slangide-$rid.zip" .) ;;
    *)     tar -C "$out" -czf "artifacts/slangide-$rid.tar.gz" . ;;
  esac
done
