$root = (Get-Location).Path
$output = Join-Path $root "repository-export.txt"

$excludedFolders = @(
    ".git", ".vs", ".vscode",
    "bin", "obj", "node_modules",
    "dist", "build", "packages",
    "TestResults", "coverage",
    ".venv", "venv"
)

$excludedExtensions = @(
    ".dll", ".exe", ".pdb", ".zip",
    ".png", ".jpg", ".jpeg", ".gif",
    ".ico", ".pdf", ".db", ".sqlite",
    ".woff", ".woff2", ".ttf",
    ".mp4", ".mp3", ".lock"
)

$excludedNames = @(
    ".env", ".env.local",
    "appsettings.Development.json",
    "secrets.json",
    "repository-export.txt"
)

$writer = [System.IO.StreamWriter]::new(
    $output, $false,
    [System.Text.UTF8Encoding]::new($false)
)

try {
    Get-ChildItem -Path $root -Recurse -File |
        Where-Object {
            $file = $_
            $relative = $file.FullName.Substring($root.Length).TrimStart('\', '/')
            $parts = $relative -split '[\\/]'

            $folderAllowed = @(
                $parts | Where-Object { $_ -in $excludedFolders }
            ).Count -eq 0

            $folderAllowed -and
            $file.Extension -notin $excludedExtensions -and
            $file.Name -notin $excludedNames -and
            $file.Length -lt 1MB
        } |
        ForEach-Object {
            $relative = $_.FullName.Substring($root.Length).TrimStart('\', '/')

            $writer.WriteLine("")
            $writer.WriteLine("========================================")
            $writer.WriteLine("FILE: $relative")
            $writer.WriteLine("========================================")

            try {
                $content = [System.IO.File]::ReadAllText($_.FullName)
                if ($content.Contains([char]0)) {
                    $writer.WriteLine("[Skipped binary content]")
                } else {
                    $writer.WriteLine($content)
                }
            }
            catch {
                $writer.WriteLine("[Could not read file]")
            }
        }
}
finally {
    $writer.Close()
}

Write-Host "Export completed: $output"