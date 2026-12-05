#!/usr/bin/env bash
# Publishes Build/WebGL to the gh-pages branch (GitHub Pages), without versioning Build/ on main.
# Usage: bash Tools/publish_gh_pages.sh    (requires a remote named "origin")
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
BUILD="$ROOT/Build/WebGL"
[ -f "$BUILD/index.html" ] || { echo "No build found: run Versailles > 4. Build WebGL first"; exit 1; }
TMP="$(mktemp -d)"
cd "$ROOT"
git fetch origin gh-pages 2>/dev/null || true
if git show-ref --quiet refs/remotes/origin/gh-pages; then
  git worktree add -B gh-pages "$TMP" origin/gh-pages
else
  git worktree add --detach "$TMP"
  (cd "$TMP" && git checkout --orphan gh-pages && git rm -rfq .)
fi
(cd "$TMP" && find . -mindepth 1 -maxdepth 1 ! -name .git -exec rm -rf {} + \
  && cp -r "$BUILD"/. . && touch .nojekyll \
  && git add -A && git commit -qm "Publish WebGL build $(date +%Y-%m-%d)" && git push origin gh-pages)
git worktree remove --force "$TMP"
echo "Published. Enable Settings > Pages > Branch: gh-pages / (root)."
