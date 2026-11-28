#!/bin/sh
set -eu
: "${TRADING_API_HOST:?TRADING_API_HOST must be the internal API ingress hostname}"
envsubst '${TRADING_API_HOST}' < /etc/nginx/templates/default.conf.template > /etc/nginx/conf.d/default.conf
exec nginx -g 'daemon off;'
