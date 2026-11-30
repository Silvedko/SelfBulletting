#!/usr/bin/env bash
# Builds the web version in batch mode and publishes it to the gh-pages branch (GitHub Pages).
# Close the Unity Editor with this project first: batch mode can't open a project that is already open.
#   ./tools/build-and-deploy.sh            build, push main, deploy
#   ./tools/build-and-deploy.sh --no-build deploy the existing Builds/WebGL
# Set UNITY=/path/to/Unity to use an Editor outside the default Hub folder.
set -euo pipefail
cd "$(dirname "$0")/.."

BUILD=Builds/WebGL
BRANCH=gh-pages
REMOTE=origin

if [[ "${1:-}" != "--no-build" ]]; then
    VERSION=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)
    UNITY="${UNITY:-/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/MacOS/Unity}"
    [[ -x "$UNITY" ]] || { echo "Unity $VERSION not found at $UNITY (set UNITY=...)" >&2; exit 1; }
    if [[ -f Temp/UnityLockfile ]] && lsof Temp/UnityLockfile >/dev/null 2>&1; then
        echo "The project is open in Unity. Close the Editor and run again." >&2; exit 1
    fi

    echo "Building with Unity $VERSION (log: Logs/web-build.log)..."
    if ! "$UNITY" -batchmode -nographics -projectPath "$PWD" -buildTarget WebGL \
        -executeMethod SelfBulletting.Editor.Build.WebBuild.BuildFromCommandLine \
        -buildOutput "$BUILD" -logFile Logs/web-build.log; then
        grep -E "error CS|\[WebBuild\]" Logs/web-build.log | tail -20 >&2 || true
        echo "Build failed, see Logs/web-build.log" >&2; exit 1
    fi
fi
[[ -f "$BUILD/index.html" ]] || { echo "No build in $BUILD" >&2; exit 1; }

git push "$REMOTE" HEAD
SOURCE=$(git rev-parse --short HEAD)

WORKTREE="$(mktemp -d)/$BRANCH"
cleanup() { git worktree remove --force "$WORKTREE" 2>/dev/null || true; }
trap cleanup EXIT

if git ls-remote --exit-code --heads "$REMOTE" "$BRANCH" >/dev/null; then
    git fetch -q "$REMOTE" "$BRANCH"
    git worktree add -q -B "$BRANCH" "$WORKTREE" "$REMOTE/$BRANCH"
else
    # First deploy: an orphan branch with no history from main.
    git worktree add -q --detach "$WORKTREE"
    git -C "$WORKTREE" checkout -q --orphan "$BRANCH"
    git -C "$WORKTREE" rm -rfq .
fi

# Replace the whole site so hashed files from older builds don't pile up.
find "$WORKTREE" -mindepth 1 -maxdepth 1 ! -name .git -exec rm -rf {} +
cp -R "$BUILD"/. "$WORKTREE"/
touch "$WORKTREE/.nojekyll"   # serve files as they are, no Jekyll

git -C "$WORKTREE" add --all
if git -C "$WORKTREE" diff --cached --quiet; then
    echo "The build is the same as on $BRANCH, nothing to deploy."; exit 0
fi
git -C "$WORKTREE" commit -qm "Deploy web build from $SOURCE"
git -C "$WORKTREE" push "$REMOTE" "$BRANCH"
echo "Deployed $SOURCE to $BRANCH. GitHub Pages updates in a minute or two."
