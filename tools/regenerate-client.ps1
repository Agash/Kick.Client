#!/usr/bin/env pwsh
# Downloads the published Kick API contract and regenerates Kick.Client.Generated from it.
# Needs Node.js (npx) and the repository's .NET tools (dotnet tool restore).
# -Offline generates from the contract already in openapi/.
param([switch]$Offline)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Push-Location "$PSScriptRoot/.."
try {
    if (-not $Offline) {
        Invoke-WebRequest https://api.kick.com/swagger/doc.yaml -OutFile openapi/kick-swagger.yaml
    }

    # Kiota reads Swagger 2.0 too, but then asks for application/octet-stream on operations without a response body.
    npx --yes swagger2openapi@7.0.8 openapi/kick-swagger.yaml --outfile openapi/kick-openapi3.json
    node tools/patch-contract.mjs openapi/kick-openapi3.json

    dotnet tool restore
    dotnet kiota generate `
        --language csharp `
        --openapi openapi/kick-openapi3.json `
        --class-name KickApiClient `
        --namespace-name Kick.Client.Generated `
        --output src/Kick.Client.Generated/Generated `
        --exclude-backward-compatible `
        --additional-data false `
        --clean-output
    Remove-Item src/Kick.Client.Generated/Generated/.kiota.log -ErrorAction Ignore
}
finally {
    Pop-Location
}
