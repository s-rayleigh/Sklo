#!/bin/sh
# Generates the UniTask and Awaitable flavours of the async code from the Task flavour, both the runtime
# (Runtime/Async/Tasks) and the tests (Tests/Runtime/Async/Tasks), by renaming Task to UniTask or Awaitable.
#
# Every .cs file of the Task flavour is generated except Flavour.cs, which holds the code that depends on the task
# type beyond its name. Each flavour writes its own Flavour.cs and asmdef by hand. Generated files start with a
# header that names their source; other files of a flavour, such as UniTaskFlavourTests.cs, are left alone.
# A generated file whose source no longer exists is deleted. A .meta file is created only for a new file or
# folder, so existing GUIDs never change.
#
# Usage: Tools/sync-flavours.sh          regenerate the flavours
#        Tools/sync-flavours.sh --check  exit with 1 if they are out of date
set -eu
export LC_ALL=C

root=$(cd "$(dirname "$0")/.." && pwd)
package="$root/Packages/com.rayleigh.sklo"
script="Tools/sync-flavours.sh"
check=false
[ "${1:-}" = "--check" ] && check=true
stale=0
tab=$(printf '\t')
using_directive='^using [A-Za-z0-9_.]+( = [A-Za-z0-9_.]+)?;$'

renamed=$(mktemp)
generated=$(mktemp)
trap 'rm -f "$renamed" "$generated"' EXIT

# rename <flavour> <file>: prints the file with Task renamed for the flavour.
rename() {
  case "$1" in
    UniTask)
      sed -e 's/Task/UniTask/g' -e 's/System\.Threading\.UniTasks/Cysharp.Threading.Tasks/g' "$2" ;;
    Awaitable)
      sed -e 's/Task/Awaitable/g' -e 's/System\.Threading\.Awaitables/UnityEngine/g' "$2" ;;
  esac
}

# generate <flavour> <source file> <source path for the header>: prints the generated file. The using directives
# are sorted (System first, aliases last), because renaming moves a namespace out of its place and can duplicate one.
generate() {
  rename "$1" "$2" > "$renamed"
  printf '// Generated from %s by %s.\n// Edit that file and rerun the script instead of this one.\n\n' "$3" "$script"
  grep -E "$using_directive" "$renamed" | awk '{
    name = $2; sub(/;$/, "", name)
    order = / = / ? 2 : (name == "System" || name ~ /^System\./) ? 0 : 1
    print order "\t" name "\t" $0
  }' | sort -u -t "$tab" -k1,1n -k2,2 | cut -f3
  grep -vE "$using_directive" "$renamed" || true
}

is_generated() {
  head -n 1 "$1" | grep -q "^// Generated from .* by Tools/sync-flavours\.sh\."
}

new_guid() {
  uuidgen | tr -d '-' | tr 'A-F' 'a-f'
}

# ensure_file_meta <file>
ensure_file_meta() {
  [ -f "$1.meta" ] && return 0
  printf 'fileFormatVersion: 2\nguid: %s\nMonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' \
    "$(new_guid)" > "$1.meta"
}

# ensure_dir <directory>: creates the directory and its parents, with their .meta files.
ensure_dir() {
  [ -d "$1" ] && return 0
  ensure_dir "$(dirname "$1")"
  mkdir "$1"
  printf 'fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' \
    "$(new_guid)" > "$1.meta"
}

# sync_flavour <flavour> <source directory> <destination directory>, both relative to the package.
sync_flavour() {
  src="$package/$2"
  dst="$package/$3"

  for f in $(cd "$src" && find . -name '*.cs' ! -name Flavour.cs | sed 's|^\./||' | sort); do
    generate "$1" "$src/$f" "$2/$f" > "$generated"
    if $check; then
      if ! cmp -s "$generated" "$dst/$f"; then
        echo "out of date: $3/$f"
        stale=1
      elif [ ! -f "$dst/$f.meta" ]; then
        echo "missing meta: $3/$f.meta"
        stale=1
      fi
    else
      ensure_dir "$(dirname "$dst/$f")"
      cp "$generated" "$dst/$f"
      ensure_file_meta "$dst/$f"
    fi
  done

  [ -d "$dst" ] || return 0
  for f in $(cd "$dst" && find . -name '*.cs' | sed 's|^\./||' | sort); do
    [ -f "$src/$f" ] && continue
    is_generated "$dst/$f" || continue
    if $check; then
      echo "source removed: $3/$f"
      stale=1
    else
      rm -f "$dst/$f" "$dst/$f.meta"
    fi
  done
}

for flavour in UniTask Awaitable; do
  sync_flavour "$flavour" Runtime/Async/Tasks "Runtime/Async/${flavour}s"
  sync_flavour "$flavour" Tests/Runtime/Async/Tasks "Tests/Runtime/Async/${flavour}s"
done

if [ "$stale" = 1 ]; then
  echo "Run $script to regenerate the flavours."
  exit 1
fi
