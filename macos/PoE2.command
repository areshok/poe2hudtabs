#!/bin/zsh
cd "${0:A:h}"
if [[ -d PoE2HUD.app ]]; then exec open ./PoE2HUD.app; fi
exec open "$HOME/Applications/PoE2HUD.app"
