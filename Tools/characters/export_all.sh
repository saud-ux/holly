#!/bin/bash
# Exports all 32 figures at once in a few groups, then the shared colours.   ./export_all.sh <blender.exe> <out folder>
B="$1"; O="$2"; cd "$(dirname "$0")" || exit 1
run() { "$B" -b -P export.py -- "$O" "$@" 2>&1 | grep -E "Error|Traceback|line [0-9]+|RESULT"; }
run 0_{0..5} & run 0_{6..11} & run 0_{12..15} 1_{0,1} & run 1_{2..8} & run 1_{9..15} & wait
"$B" -b -P palette.py -- "$O" 2>&1 | grep -E "Error|RESULT"
