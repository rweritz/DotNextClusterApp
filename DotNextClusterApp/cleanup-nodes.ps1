# Cleanup script to delete all content from node1, node2, and node3 folders

$nodeFolders = @("node1", "node2", "node3")
$basePaths = @(
    ".",
    ".\bin\Debug\net10.0"
)

foreach ($basePath in $basePaths) {
    foreach ($folder in $nodeFolders) {
        $path = Join-Path $basePath $folder
        if (Test-Path $path) {
            Remove-Item -Path "$path\*" -Recurse -Force
            Write-Host "Cleared: $path"
        }
    }
}

Write-Host "Cleanup complete."
