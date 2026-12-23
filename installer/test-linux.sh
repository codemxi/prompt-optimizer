#!/usr/bin/env bash
set -euo pipefail

source_dir=$(cd -- "$1" && pwd -P)
tmp=$(mktemp -d)
trap 'rm -rf -- "$tmp"' EXIT
export HOME="$tmp/home" XDG_DATA_HOME="$tmp/data"
mkdir -p "$HOME" "$tmp/occupied/PromptOptimizer"
cp -R "$source_dir" "$tmp/source"
printf unchanged > "$tmp/occupied/PromptOptimizer/PromptOptimizer"
printf unrelated > "$tmp/source/extra.txt"

if bash "$tmp/source/install.sh" "$tmp/occupied"; then exit 1; fi
[[ $(cat "$tmp/occupied/PromptOptimizer/PromptOptimizer") == unchanged ]]
bash "$tmp/source/install.sh" "$tmp/Chosen folder"
app="$tmp/Chosen folder/PromptOptimizer"
[[ -x $app/PromptOptimizer && ! -e $app/extra.txt ]]
cmp "$app/update-files.json" "$source_dir/update-files.json"
cmp "$app/wwwroot/index.html" "$source_dir/wwwroot/index.html"
[[ $(stat -c %a "$app/PromptOptimizer") == 700 ]]
[[ $(stat -c %a "$app/wwwroot/index.html") == 600 ]]
[[ $(stat -c %a "$app/PromptOptimizer.dll") == "$(stat -c %a "$source_dir/PromptOptimizer.dll")" ]]
launcher="$XDG_DATA_HOME/applications/io.github.codemxi.promptoptimizer.desktop"
grep -Fxq "Exec=\"$app/PromptOptimizer\"" "$launcher"
if bash "$tmp/source/install.sh" "$tmp/other"; then exit 1; fi
[[ ! -e $tmp/other/PromptOptimizer ]]
echo "Linux installer checks passed."
