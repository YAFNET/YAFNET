#!/bin/bash
# The health check of the images: asks /health of the forum. The image has no curl or wget, so bash opens the connection.

# the address the forum listens on: ASPNETCORE_URLS (e.g. http://+:89), without it ASPNETCORE_HTTP_PORTS of the image
url=$(grep -oE 'http://[^;]+' <<< "$ASPNETCORE_URLS" | head -n 1)

if [ -n "$url" ]; then
    port=$(grep -oE '[0-9]+/?$' <<< "${url//[[:space:]]/}" | tr -d '/')
    port=${port:-80}
elif [ -n "$ASPNETCORE_URLS" ]; then
    # only https: bash can't ask it, the port has to be open
    port=$(grep -oE '[0-9]+' <<< "${ASPNETCORE_URLS%%;*}" | tail -n 1)

    exec 3<> "/dev/tcp/127.0.0.1/${port:-443}"
    exit $?
else
    port=${ASPNETCORE_HTTP_PORTS%%;*}
    port=${port:-8080}
fi

exec 3<> "/dev/tcp/127.0.0.1/$port" || exit 1

printf 'GET /health HTTP/1.1\r\nHost: localhost\r\nConnection: close\r\n\r\n' >&3

read -r _ status _ <&3

[ "$status" = "200" ] || { echo "/health: $status"; exit 1; }

echo "Healthy"
