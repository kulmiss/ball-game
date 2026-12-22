#!/bin/sh
# Builds the browser viewer into /tmp/webout.
cd "$(dirname "$0")/web" && dotnet publish -c Release -v q -o /tmp/webout 2>&1 | grep -E " error " | sort -u
