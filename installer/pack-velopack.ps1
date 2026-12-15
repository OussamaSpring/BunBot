param(
    [Parameter(Mandatory = $true)]
    [string]$Version
)

$ErrorActionPreference = "Stop"

# Strip leading 'v' if passed (e.g. v1.2.0 -> 1.2.0)
$cleanVersion = $Version.TrimStart('v')

Write-Host "Running tests..."
dotnet test BunBot.sln -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Publishing BunBot (win-x64 self-contained)..."
dotnet publish BunBot.App\BunBot.App.csproj -p:PublishProfile=Win64Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (-not (Get-Command vpk -ErrorAction SilentlyContinue)) {
    Write-Host "Installing Velopack CLI (vpk)..."
    dotnet tool install -g vpk
}

New-Item -ItemType Directory -Force -Path "installer\Output" | Out-Null

Write-Host "Packing Velopack release v$cleanVersion..."
vpk pack `
    --packId BunBot `
    --packVersion $cleanVersion `
    --packDir "BunBot.App\bin\publish\win-x64" `
    --mainExe "BunBot.exe" `
    --packTitle "BunBot" `
    --packAuthors "Oussama Azzouz" `
    --icon "BunBot.App\Assets\Images\Icon.ico" `
    --outputDir "installer\Output"

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Velopack release ready in installer\Output\"
