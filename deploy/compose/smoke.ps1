#!/usr/bin/env pwsh
# Smoke test of the generated Compose file: builds the images, starts everything, checks the realm, the services and the
# OpenBao seed, and removes what it started. It runs as its own Compose project ("rotamo-smoke") with the values of
# .env.example, so it never touches the .env file or the volumes of your "docker compose up".
#
# Needs Docker, the .NET SDK and the host ports of the local platform free (stop "aspire run" and its containers).

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$envFile = Join-Path $PSScriptRoot '.env.example'
$compose = @(
    'compose'
    '--project-name', 'rotamo-smoke'
    '--file', (Join-Path $PSScriptRoot 'docker-compose.yaml')
    '--env-file', $envFile
)

$settings = Get-Content $envFile -Raw | ConvertFrom-StringData

function Assert-Equal($Name, $Expected, $Actual) {
    if ($Expected -ne $Actual) {
        throw "$Name`: expected '$Expected', got '$Actual'."
    }

    Write-Host "ok  $Name"
}

# A name that docker-compose.yaml uses and .env.example lacks would silently become an empty value.
$PSNativeCommandUseErrorActionPreference = $false
$warnings = docker @compose config --quiet 2>&1 | Out-String
$configExitCode = $LASTEXITCODE
$PSNativeCommandUseErrorActionPreference = $true

if ($configExitCode -ne 0 -or $warnings -match 'variable is not set') {
    throw "docker-compose.yaml and .env.example do not match:`n$warnings"
}

$projects = @(
    'src/Platform/Rotamo.Setup'
    'src/Services/Accounts/Rotamo.Accounts.API'
    'src/Services/Files/Rotamo.Files.API'
    'src/Services/Fleet/Rotamo.Fleet.API'
    'src/Services/Rides/Rotamo.Rides.API'
    'src/Gateway/Rotamo.Gateway.API'
    'src/Web/Rotamo.Backoffice'
)

# Without LocalRegistry the SDK may pick another container runtime of the machine, which Compose cannot see.
foreach ($project in $projects) {
    dotnet publish (Join-Path $root $project) --configuration Release /t:PublishContainer -p:LocalRegistry=Docker
}

try {
    docker @compose up --detach --build --wait --wait-timeout 300

    $token = (Invoke-RestMethod -Method Post `
            -Uri 'http://localhost:18080/realms/rotamo/protocol/openid-connect/token' `
            -Body @{
            grant_type    = 'client_credentials'
            client_id     = 'rotamo-rides'
            client_secret = $settings.KEYCLOAK_CLIENT_RIDES_SECRET
            scope         = 'rotamo-fleet-api fleet.reservations.write fleet.telemetry.read'
        }).access_token

    $payload = $token.Split('.')[1].Replace('-', '+').Replace('_', '/')
    $payload = $payload.PadRight($payload.Length + (4 - $payload.Length % 4) % 4, '=')
    $claims = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($payload)) | ConvertFrom-Json
    Assert-Equal 'Keycloak token issuer' 'http://localhost:18080/realms/rotamo' $claims.iss
    Assert-Equal 'Keycloak token audience' 'rotamo-fleet-api' $claims.aud
    Assert-Equal 'Keycloak token scopes' 'fleet.reservations.write fleet.telemetry.read' (($claims.scope -split ' ' | Sort-Object) -join ' ')

    foreach ($service in @{ Name = 'accounts'; Port = 5101 }, @{ Name = 'files'; Port = 5106 }, @{ Name = 'fleet'; Port = 5102 }, @{ Name = 'rides'; Port = 5103 }, @{ Name = 'gateway'; Port = 5000 }, @{ Name = 'backoffice'; Port = 5100 }) {
        $status = (Invoke-WebRequest -Uri "http://localhost:$($service.Port)/health").StatusCode
        Assert-Equal "$($service.Name) /health" 200 $status
    }

    # An authenticated route: 401 without a token, and with the token of rides (audience and scope of Fleet) the request
    # passes authentication and authorization and reaches the route, which answers 404 for a vehicle that does not exist.
    $telemetry = 'http://localhost:5102/api/v1/vehicles/00000000-0000-0000-0000-000000000001/telemetry/latest'
    $status = (Invoke-WebRequest -Uri $telemetry -SkipHttpErrorCheck).StatusCode
    Assert-Equal 'Fleet telemetry without a token' 401 $status
    $status = (Invoke-WebRequest -Uri $telemetry -Headers @{ Authorization = "Bearer $token" } -SkipHttpErrorCheck).StatusCode
    Assert-Equal 'Fleet telemetry with the token of rides' 404 $status

    # The same for Accounts: Rides reads the status of an account with the audience and the scope of Accounts, and gets
    # 200 (exists: false) for an account that never opened its profile.
    $accountsToken = (Invoke-RestMethod -Method Post `
            -Uri 'http://localhost:18080/realms/rotamo/protocol/openid-connect/token' `
            -Body @{
            grant_type    = 'client_credentials'
            client_id     = 'rotamo-rides'
            client_secret = $settings.KEYCLOAK_CLIENT_RIDES_SECRET
            scope         = 'rotamo-accounts-api accounts.status.read'
        }).access_token
    $accountStatus = 'http://localhost:5101/api/v1/accounts/00000000-0000-0000-0000-000000000001/status'
    $status = (Invoke-WebRequest -Uri $accountStatus -SkipHttpErrorCheck).StatusCode
    Assert-Equal 'Accounts status without a token' 401 $status
    $status = (Invoke-WebRequest -Uri $accountStatus -Headers @{ Authorization = "Bearer $accountsToken" } -SkipHttpErrorCheck).StatusCode
    Assert-Equal 'Accounts status with the token of rides' 200 $status
    $status = (Invoke-WebRequest -Uri $accountStatus -Headers @{ Authorization = "Bearer $token" } -SkipHttpErrorCheck).StatusCode
    Assert-Equal 'Accounts status with a token for Fleet' 401 $status

    # Files is internal and only accepts the services that own a folder. Accounts asks for the audience and the scope of
    # Files and reaches the route, which answers 404 for a file that does not exist. Rides gets a token for Fleet only.
    $filesToken = (Invoke-RestMethod -Method Post `
            -Uri 'http://localhost:18080/realms/rotamo/protocol/openid-connect/token' `
            -Body @{
            grant_type    = 'client_credentials'
            client_id     = 'rotamo-accounts'
            client_secret = $settings.KEYCLOAK_CLIENT_ACCOUNTS_SECRET
            scope         = 'rotamo-files-api files.read'
        }).access_token
    $file = 'http://localhost:5106/api/v1/files/00000000-0000-0000-0000-000000000001'
    $status = (Invoke-WebRequest -Uri $file -SkipHttpErrorCheck).StatusCode
    Assert-Equal 'Files without a token' 401 $status
    $status = (Invoke-WebRequest -Uri $file -Headers @{ Authorization = "Bearer $filesToken" } -SkipHttpErrorCheck).StatusCode
    Assert-Equal 'Files with the token of accounts' 404 $status
    $status = (Invoke-WebRequest -Uri $file -Headers @{ Authorization = "Bearer $token" } -SkipHttpErrorCheck).StatusCode
    Assert-Equal 'Files with a token for Fleet' 401 $status

    # The gateway authenticates before it forwards: 401 without a token. The token of rides (audience of Fleet) is valid at
    # the gateway and reaches Fleet, which refuses it for the operator route with 403. A route meant for services only has
    # no route in the gateway: 404 even with a valid token. The API reference and its documents are served in Compose too.
    $vehicles = 'http://localhost:5000/api/v1/vehicles'
    $status = (Invoke-WebRequest -Uri $vehicles -SkipHttpErrorCheck).StatusCode
    Assert-Equal 'Gateway vehicles without a token' 401 $status
    $status = (Invoke-WebRequest -Uri $vehicles -Headers @{ Authorization = "Bearer $token" } -SkipHttpErrorCheck).StatusCode
    Assert-Equal 'Gateway vehicles with the token of a service' 403 $status
    $gatewayTelemetry = $telemetry.Replace('http://localhost:5102', 'http://localhost:5000')
    $status = (Invoke-WebRequest -Uri $gatewayTelemetry -Headers @{ Authorization = "Bearer $token" } -SkipHttpErrorCheck).StatusCode
    Assert-Equal 'Gateway telemetry has no route' 404 $status
    $status = (Invoke-WebRequest -Uri 'http://localhost:5000/openapi/accounts.json' -SkipHttpErrorCheck).StatusCode
    Assert-Equal 'Gateway OpenAPI document of Accounts' 200 $status
    $status = (Invoke-WebRequest -Uri 'http://localhost:5000/scalar/accounts' -SkipHttpErrorCheck).StatusCode
    Assert-Equal 'Gateway API reference' 200 $status

    $secret = Invoke-RestMethod -Uri 'http://localhost:8200/v1/secret/data/rotamo/sample/example' `
        -Headers @{ 'X-Vault-Token' = $settings.OPENBAO_ROOT_TOKEN }
    Assert-Equal 'OpenBao seed secret' 'fake-development-key' $secret.data.data.'api-key'

    $clientSecret = Invoke-RestMethod -Uri 'http://localhost:8200/v1/secret/data/rotamo/rides/keycloak' `
        -Headers @{ 'X-Vault-Token' = $settings.OPENBAO_ROOT_TOKEN }
    Assert-Equal 'OpenBao rides client secret' $settings.KEYCLOAK_CLIENT_RIDES_SECRET $clientSecret.data.data.'Keycloak:ClientSecret'

    $login = Invoke-RestMethod -Method Post -Uri 'http://localhost:8200/v1/auth/approle/login' `
        -ContentType 'application/json' `
        -Body (@{ role_id = 'rotamo-rides'; secret_id = $settings.OPENBAO_APPROLE_RIDES_SECRET_ID } | ConvertTo-Json)
    $ridesHeaders = @{ 'X-Vault-Token' = $login.auth.client_token }

    $own = Invoke-WebRequest -Uri 'http://localhost:8200/v1/secret/data/rotamo/rides/keycloak' -Headers $ridesHeaders
    Assert-Equal 'OpenBao rides AppRole reads its own secret' 200 $own.StatusCode

    $other = Invoke-WebRequest -Uri 'http://localhost:8200/v1/secret/data/rotamo/payments/keycloak' `
        -Headers $ridesHeaders -SkipHttpErrorCheck
    Assert-Equal 'OpenBao rides AppRole is denied the payments secret' 403 $other.StatusCode

    Write-Host 'Smoke test passed.'
}
catch {
    $PSNativeCommandUseErrorActionPreference = $false
    docker @compose ps --all
    docker @compose logs --tail 50
    throw
}
finally {
    $PSNativeCommandUseErrorActionPreference = $false
    docker @compose down --volumes --remove-orphans
}
