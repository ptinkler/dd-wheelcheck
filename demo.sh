#!/bin/bash
# Runs demo.ps1 from WSL: ./demo.sh [--check|--leds|--sim]
case "$1" in
  "") option=() ;;
  --check) option=(-Check) ;;
  --leds) option=(-Leds) ;;
  --sim) option=(-Sim) ;;
  *) echo "usage: demo.sh [--check|--leds|--sim]"; exit 1 ;;
esac
script=$(wslpath -w "$(dirname "$(readlink -f "$0")")/demo.ps1")
exec powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$script" "${option[@]}"
