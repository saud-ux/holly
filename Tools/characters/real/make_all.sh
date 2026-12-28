#!/bin/bash
# Makes the 64 lifelike figures, a few at a time (about two minutes).
#   ./make_all.sh <blender.exe> <Rocketbox avatars> <MakeHuman assets> <MPFB targets> <out folder>
# MPFB has to be installed in the Blender profile that BLENDER_USER_RESOURCES points to.
B="$1"; R="$2"; H="$3"; T="$4"; O="$5"; cd "$(dirname "$0")" || exit 1; mkdir -p "$O"
say() { grep -E "Error|Traceback|line [0-9]+|RESULT"; }
rocket() { "$B" -b -P rocket.py -- "$R" "$O" "$@" 2>&1 | say; }
human() { "$B" -b -P human.py -- "$H" "$T" "$O" "$@" 2>&1 | say; }
rocket 0_{0..7} & rocket 0_{8..15} & rocket 1_{0..7} & rocket 1_{8..15} & wait
# MPFB writes one log file for everybody, so they must not all start at once
human 0_{0..7} & sleep 2; human 0_{8..15} & sleep 2; human 1_{0..7} & sleep 2; human 1_{8..15} & wait
