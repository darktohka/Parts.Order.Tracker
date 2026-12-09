#!/bin/sh
set -e

# Browser configuration comes from the container environment instead of the baked file.
cat > /usr/share/nginx/html/appsettings.json <<EOF
{
  "ApiBaseUrl": "${API_BASE_URL}"
}
EOF
