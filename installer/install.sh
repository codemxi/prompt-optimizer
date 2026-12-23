#!/usr/bin/env bash
# The release build embeds the exact payload so files next to the extracted archive are never copied.
set -euo pipefail
umask 077
source_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)
default="$HOME/.local/opt"
title="Prompt Optimizer — Choose the parent folder"
fail() {
    printf '%s\n' "$1" >&2
    exit 1
}

if (( $# > 1 )); then fail "Usage: ./install.sh [absolute-parent-folder]"; fi
if (( $# == 1 )); then
    parent=$1
elif [[ -n ${DISPLAY:-}${WAYLAND_DISPLAY:-} ]] && command -v zenity >/dev/null; then
    parent=$(zenity --file-selection --directory --title="$title" --filename="$HOME/") || exit 1
elif [[ -n ${DISPLAY:-}${WAYLAND_DISPLAY:-} ]] && command -v kdialog >/dev/null; then
    parent=$(kdialog --title "$title" --getexistingdirectory "$HOME") || exit 1
else
    read -r -p "Install PromptOptimizer under [$default] " parent
    parent=${parent:-$default}
fi

[[ $parent == /* ]] || fail "An absolute folder path is required."
target="${parent%/}/PromptOptimizer"
[[ ! $target =~ [[:cntrl:]=] ]] || fail "Choose a folder without control characters or an equals sign."
applications="${XDG_DATA_HOME:-$HOME/.local/share}/applications"
launcher="$applications/io.github.codemxi.promptoptimizer.desktop"
[[ ! -e $target && ! -L $target ]] || fail "The destination already exists. Choose another folder or use Settings to update."
[[ ! -e $launcher && ! -L $launcher ]] || fail "The application launcher already exists. Use Settings to update."

mapfile -t files <<'PUBLISHED_FILES'
@FILES@
PUBLISHED_FILES

mkdir -p -- "$parent" "$applications"
stage=$(mktemp -d -- "$parent/.prompt-optimizer.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT
(
    cd -- "$source_dir"
    cp --parents -- "${files[@]}" "$stage"
)
chmod +x -- "$stage/PromptOptimizer"

# Freedesktop Exec uses both argument quoting and string escaping.
program="$target/PromptOptimizer"
program=${program//%/%%}
program=${program//\\/\\\\}
program=${program//\"/\\\"}
program=${program//\$/\\\$}
program=${program//\`/\\\`}
program=${program//\\/\\\\}

mv -nT -- "$stage" "$target"
[[ ! -d $stage ]] || fail "Could not install to the chosen folder."
trap - EXIT
(
    set -o noclobber
    printf '%s\n' '[Desktop Entry]' 'Type=Application' 'Name=Prompt Optimizer' \
        "Exec=\"$program\"" 'Terminal=false' 'Categories=Utility;' > "$launcher"
)
printf 'Installed Prompt Optimizer in %s\n' "$target"
