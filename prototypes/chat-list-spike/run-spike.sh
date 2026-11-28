#!/usr/bin/env bash
# PROTOTYPE. Publishes both variants with NativeAOT and runs each Scenario three times, alternating A and B.
set -e
cd "$(dirname "$0")"
out=../../artifacts/spike
dotnet publish ChatListA -c Release -o $out/A >/dev/null
dotnet publish ChatListB -c Release -o $out/B >/dev/null
for speed in 3000 20000; do
  for run in 1 2 3; do
    $out/A/ChatListA.exe --seconds 30 --speed $speed "$@"
    $out/B/ChatListB.exe --seconds 30 --speed $speed "$@"
  done
done
