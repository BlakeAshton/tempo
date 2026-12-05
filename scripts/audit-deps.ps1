# Fails (exit 1) if any project has a package with a known vulnerability, including transitive packages.
# Requires network access to the NuGet vulnerability feed. Run after `dotnet restore`.
$out = dotnet list Tempo.slnx package --vulnerable --include-transitive 2>&1 | Out-String
Write-Host $out
if ($out -match "has the following vulnerable packages") {
    Write-Error "Vulnerable packages detected. See output above and docs/DEPENDENCIES.md."
    exit 1
}
Write-Host "No vulnerable packages reported."
