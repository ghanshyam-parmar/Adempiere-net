# Line-count + method-coverage measurement for the Java → C# client port.
# Usage (from csharp/): pwsh -File tools/Measure-Parity.ps1 [-Classes APanel,ADialog,...]
param([string[]] $Classes = @())

$root = if ([string]::IsNullOrEmpty($PSScriptRoot)) { (Get-Location).Path } else { (Resolve-Path (Join-Path $PSScriptRoot '..')).Path }
$sources = @((Join-Path $root '..\client\src'), (Join-Path $root '..\base\src'))
if ($Classes.Count -eq 0) {
    $Classes = Get-ChildItem (Join-Path $root 'src') -Recurse -Filter *.cs |
        Where-Object { $_.FullName -notmatch '\\obj\\|\\bin\\' -and $_.BaseName -notmatch '\.' } |
        Select-Object -ExpandProperty BaseName -Unique | Sort-Object
}

foreach ($class in $Classes) {
    $java = Get-ChildItem $sources -Recurse -Filter "$class.java" -ErrorAction SilentlyContinue | Select-Object -First 1
    $csFiles = Get-ChildItem (Join-Path $root 'src') -Recurse -Filter "$class*.cs" |
        Where-Object { $_.FullName -notmatch '\\obj\\|\\bin\\' -and $_.BaseName -match "^$class(\.|$)" }
    if ($null -eq $java -and $csFiles.Count -eq 0) { continue }

    $javaLines = if ($java) { (Get-Content $java.FullName | Measure-Object).Count } else { 0 }
    $csLines = 0
    foreach ($file in $csFiles) { $csLines += (Get-Content $file.FullName | Measure-Object).Count }
    $ratio = if ($javaLines -gt 0) { [math]::Round(100 * $csLines / $javaLines) } else { 0 }

    $javaMethods = @()
    if ($java) {
        $javaMethods = Select-String -Path $java.FullName -Pattern '^\s+(public|private|protected)\s+[^=;]*\b([A-Za-z_]\w*)\s*\([^;]*$' |
            ForEach-Object { if ($_.Line -match '([A-Za-z_]\w*)\s*\(') { $Matches[1] } } |
            Where-Object { $_ -notin @('if', 'for', 'while', 'switch', 'catch', 'return', 'new') } |
            Sort-Object -Unique
    }

    $portText = ($csFiles | ForEach-Object { Get-Content $_.FullName -Raw }) -join "`n"
    $missing = @()
    foreach ($name in $javaMethods) {
        $camel = $name.Substring(0, 1).ToUpper() + $name.Substring(1)
        if (-not ($portText -match ('\b' + [regex]::Escape($camel) + '\b') -or $portText -match ('\b' + [regex]::Escape($name) + '\b'))) {
            $missing += $name
        }
    }

    [pscustomobject]@{
        Class       = $class
        JavaLines   = $javaLines
        CsLines     = $csLines
        LineRatio   = "$ratio%"
        JavaMethods = $javaMethods.Count
        Matched     = $javaMethods.Count - $missing.Count
        Missing     = ($missing -join ', ')
        Files       = ($csFiles | ForEach-Object { $_.Name }) -join ', '
    }
}