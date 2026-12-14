#!/bin/bash
# show dialog and objective tables for the given missions
for m in "$@"; do for f in dialog localization; do py -3.12 tools/show.py "${m}"'\scripting\'"${f}.dic"; done; done
