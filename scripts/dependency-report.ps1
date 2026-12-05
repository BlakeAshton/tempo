# Writes full dependency tree + vulnerability + outdated reports to ./artifacts/deps for review.
New-Item -ItemType Directory -Force artifacts/deps | Out-Null
dotnet list Tempo.slnx package --include-transitive            | Out-File artifacts/deps/tree.txt
dotnet list Tempo.slnx package --vulnerable --include-transitive | Out-File artifacts/deps/vulnerable.txt
dotnet list Tempo.slnx package --deprecated --include-transitive | Out-File artifacts/deps/deprecated.txt
dotnet list Tempo.slnx package --outdated --include-transitive   | Out-File artifacts/deps/outdated.txt
Write-Host "Reports written to artifacts/deps"
