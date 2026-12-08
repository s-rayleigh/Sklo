#!/bin/sh
# Generates the UniTask flavour tests from the Tasks flavour tests by renaming Task to UniTask.
# Every .cs file in Tests/Runtime/Async/Tasks is copied except Flavour.cs; the UniTask Flavour.cs,
# UniTaskFlavourTests.cs and the asmdef are written by hand.
#
# Usage: Tools/sync-unitask-tests.sh          regenerate the UniTask sources
#        Tools/sync-unitask-tests.sh --check  exit with 1 if they are out of date
set -e

root=$(cd "$(dirname "$0")/.." && pwd)
src="$root/Packages/com.rayleigh.sklo/Tests/Runtime/Async/Tasks"
dst="$root/Packages/com.rayleigh.sklo/Tests/Runtime/Async/UniTasks"

convert() {
  sed -e 's/Task/UniTask/g' -e 's/System\.Threading\.UniTasks/Cysharp.Threading.Tasks/g' "$1"
}

cd "$src"
stale=0
for f in $(find . -name '*.cs' ! -name Flavour.cs | sort); do
  if [ "$1" = "--check" ]; then
    if ! convert "$f" | cmp -s - "$dst/$f"; then
      echo "out of date: ${f#./}"
      stale=1
    fi
  else
    mkdir -p "$dst/$(dirname "$f")"
    convert "$f" > "$dst/$f"
  fi
done

if [ "$stale" = 1 ]; then
  echo "Run Tools/sync-unitask-tests.sh to regenerate the UniTask tests."
  exit 1
fi
