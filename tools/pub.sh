#!/bin/sh
# Builds the browser viewer into /tmp/webout.
cd "$(dirname "$0")/web" && dotnet publish -c Release -v q -o /tmp/webout 2>&1 | grep -E " error " | sort -u
# The host does not allow folder names that start with an underscore.
rm -rf /tmp/webout/wwwroot/framework && mv /tmp/webout/wwwroot/_framework /tmp/webout/wwwroot/framework
P="$(cd ../../.. && pwd)/preview"; mkdir -p "$P" && cp -r /tmp/webout/wwwroot/index.html /tmp/webout/wwwroot/view.js /tmp/webout/wwwroot/three.module.min.js /tmp/webout/wwwroot/framework "$P/"
