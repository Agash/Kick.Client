#!/usr/bin/env bash
# Downloads the published Kick API contract and regenerates Kick.Client.Generated from it.
# Needs Node.js (npx) and the repository's .NET tools (dotnet tool restore).
# --offline generates from the contract already in openapi/.

set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."

if [[ "${1:-}" != "--offline" ]]; then
    curl --fail --silent --show-error --location \
        --output openapi/kick-swagger.yaml https://api.kick.com/swagger/doc.yaml
fi

# Kiota reads Swagger 2.0 too, but then asks for application/octet-stream on operations without a response body.
npx --yes swagger2openapi@7.0.8 openapi/kick-swagger.yaml --outfile openapi/kick-openapi3.json
node tools/patch-contract.mjs openapi/kick-openapi3.json

dotnet tool restore
dotnet kiota generate \
    --language csharp \
    --openapi openapi/kick-openapi3.json \
    --class-name KickApiClient \
    --namespace-name Kick.Client.Generated \
    --output src/Kick.Client.Generated/Generated \
    --exclude-backward-compatible \
    --additional-data false \
    --clean-output
rm -f src/Kick.Client.Generated/Generated/.kiota.log
