param(
    [Parameter(Mandatory)]
    [string] $ToolPath
)

$ErrorActionPreference = 'Stop'

dotnet tool install GitVersion.Tool --version 6.8.2 --tool-path $ToolPath --allow-roll-forward
if ($LASTEXITCODE -ne 0) {
    throw 'Failed to install GitVersion.Tool.'
}

if ($env:GITHUB_PATH) {
    Add-Content -LiteralPath $env:GITHUB_PATH -Value $ToolPath -Encoding utf8
}
