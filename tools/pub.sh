#!/bin/sh
# Builds the browser viewer into /tmp/webout.
cd "$(dirname "$0")/web" || exit 1
# Small copies of the game's sounds.
mkdir -p wwwroot/audio; for f in ../../Assets/Game/Resources/Audio/*.ogg ../../Assets/Game/Resources/Audio/*.wav; do o="wwwroot/audio/$(basename "${f%.*}").mp3"; [ "$o" -nt "$f" ] || ffmpeg -loglevel error -y -i "$f" -ac 1 -b:a 64k "$o"; done
 dotnet publish -c Release -v q -o /tmp/webout 2>&1 | grep -E " error " | sort -u
# The host does not allow folder names that start with an underscore.
rm -rf /tmp/webout/wwwroot/framework && mv /tmp/webout/wwwroot/_framework /tmp/webout/wwwroot/framework
P="$(cd ../../.. && pwd)/preview"; mkdir -p "$P" && cp -r /tmp/webout/wwwroot/index.html /tmp/webout/wwwroot/view.js /tmp/webout/wwwroot/three.module.min.js /tmp/webout/wwwroot/framework /tmp/webout/wwwroot/audio "$P/"
