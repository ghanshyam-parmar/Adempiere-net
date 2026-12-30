# Builds the ADempiere Java Swing client into Java 8 bytecode (class file 52) from the Java sources, so IKVM.NET
# (which accepts class files up to Java 8) can run the real Java forms, controls and buttons on the .NET JVM.
#
# Output:
#   src\ADempiere.Client.WinForms\Java\adempiere-client.jar   (compiled client + base + tools + extend + modules + resources)
#   src\ADempiere.Client.WinForms\Java\lib\*.jar              (third-party runtime libraries; PostgreSQL JDBC, HikariCP 4.0.3,
#                                                              slf4j, jGoodies looks, SwingX, vavr, ojdbc6, log4j 1.2.17, ...)
#
# Sources are read from the ADempiere Java tree (the parent of this csharp repository):
#   base\src, tools\src, client\src, extend\src, JasperReports\src and every module's src\main\java.
# Prebuilt ADempiere module jars are NOT used (JasperReports\*.jar, extend\CostingEngine\lib\liberoCE.jar,
# tools\lib\legacy\*, org.adempiere.pos\*.jar, lib\*.jar are excluded); only third-party libraries are on the class path.
#
# Java 9+ API usages in the sources are patched in the temporary build copy (not in the original tree) so the code
# compiles with --release 8: toArray(X[]::new) -> toArray(new X[0]); List.of(a) -> Arrays.asList(a) where java.util.List
# is imported; Provider(name,"1.0",...) -> Provider(name,1.0,...); plus Login.isJavaOK accepts the IKVM OpenJDK 8
# version (IKVM reports java.version 1.8). HikariCP 5.x (Java 11 bytecode) is replaced by HikariCP 4.0.3, and
# oracle.jar (Java 11 bytecode) by ojdbc6.jar (Java 6 bytecode) for oracle.jdbc.rowset.OracleCachedRowSet.
#
# Usage:  powershell -NoProfile -File tools\build-java-client.ps1 [-JavaHome <jdk>] [-BuildDir <dir>]
param(
    [string]$JavaHome = $env:JAVA_HOME,
    [string]$BuildDir = (Join-Path $env:TEMP 'adempiere-java-build')
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$javaTree = Split-Path $repo -Parent
$javaOut = Join-Path $repo 'src\ADempiere.Client.WinForms\Java'

if (-not $JavaHome -or -not (Test-Path (Join-Path $JavaHome 'bin\javac.exe'))) {
    $candidates = @('C:\Program Files\Microsoft\jdk-11.0.33.102-hotspot', 'C:\Program Files\Java\jdk-11', 'C:\Program Files\Java\jdk-17')
    $JavaHome = $candidates | Where-Object { Test-Path (Join-Path $_ 'bin\javac.exe') } | Select-Object -First 1
}
if (-not $JavaHome) { throw 'A JDK 11+ is required (set JAVA_HOME).' }
$javac = Join-Path $JavaHome 'bin\javac.exe'
$jarTool = Join-Path $JavaHome 'bin\jar.exe'
$BuildDir = [System.IO.Path]::GetFullPath($BuildDir)
$src = Join-Path $BuildDir 'src'
$classes = Join-Path $BuildDir 'all'
$cp = Join-Path $BuildDir 'cp'

Write-Host "repo=$repo"; Write-Host "javaTree=$javaTree"; Write-Host "jdk=$JavaHome"; Write-Host "build=$BuildDir"
Remove-Item $src, $classes, $cp -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $src, $classes, $cp | Out-Null

# --- 1. copy sources -------------------------------------------------------------------------------------------------
Copy-Item (Join-Path $javaTree 'base\src') (Join-Path $src 'base') -Recurse
Copy-Item (Join-Path $javaTree 'tools\src') (Join-Path $src 'tools') -Recurse
Copy-Item (Join-Path $javaTree 'client\src') (Join-Path $src 'client') -Recurse
Copy-Item (Join-Path $javaTree 'extend\src') (Join-Path $src 'extend') -Recurse
Copy-Item (Join-Path $javaTree 'JasperReports\src') (Join-Path $src 'JasperReports') -Recurse
New-Item -ItemType Directory -Force -Path (Join-Path $src 'mods') | Out-Null
Get-ChildItem $javaTree -Recurse -Directory -Filter 'java' | Where-Object { $_.FullName -match '\\src\\main\\java$' } | ForEach-Object {
    $mod = ($_.FullName.Substring($javaTree.Length + 1) -replace '\\src\\main\\java$', '') -replace '\\', '_'
    $dest = Join-Path $src "mods\$mod"
    New-Item -ItemType Directory -Force -Path $dest | Out-Null
    Copy-Item (Join-Path $_.FullName '*') $dest -Recurse
}
# ZK web UI sources (ui\zk) need the zkwebui port and are not part of the Swing client.
Get-ChildItem (Join-Path $src 'mods') -Recurse -Directory | Where-Object { $_.FullName -match '\\ui\\zk(\\|$)' } | Sort-Object { $_.FullName.Length } -Descending | ForEach-Object { Remove-Item $_.FullName -Recurse -Force -ErrorAction SilentlyContinue }

# --- 2. Java 8 compatibility patches (temporary copy only) ----------------------------------------------------------
function Patch-File([string]$path, [scriptblock]$fix) {
    if (-not (Test-Path $path)) { return }
    $text = [System.IO.File]::ReadAllText($path)
    $patched = & $fix $text
    if ($patched -ne $text) { [System.IO.File]::WriteAllText($path, $patched, (New-Object System.Text.UTF8Encoding($false))) }
}
foreach ($f in 'base\org\compiere\model\MRole.java', 'base\org\compiere\acct\Doc.java') {
    Patch-File (Join-Path $src $f) { param($t) [regex]::Replace($t, '\.toArray\((\w+)\[\]::new\)', '.toArray(new $1[0])') }
}
Patch-File (Join-Path $src 'base\org\adempiere\util\EMailOAuth2Provider.java') { param($t) $t.Replace('super("ADempiere OAuth2 Provider", "1.0",', 'super("ADempiere OAuth2 Provider", 1.0,') }
Patch-File (Join-Path $src 'base\org\spin\authentication\services\OpenIDUtil.java') { param($t) $t.Replace('List.of(REDIRECT_URL, CLIENT_ID, CLIENT_SECRET)', 'Arrays.asList(REDIRECT_URL, CLIENT_ID, CLIENT_SECRET)') }
Patch-File (Join-Path $src 'base\org\compiere\model\MRequisition.java') { param($t) $t.Replace('List<Object> parameters = List.of(getM_Requisition_ID());', 'List<Object> parameters = java.util.Arrays.<Object>asList(getM_Requisition_ID());') }
foreach ($f in 'base\org\compiere\model\MRequisitionLine.java') {
    Patch-File (Join-Path $src $f) { param($t) $t.Replace('List.of(getM_Requisition_ID()).toArray()', 'new Object[] { getM_Requisition_ID() }') }
}
# IKVM runs OpenJDK 8 and reports java.version 1.8; the client's version gate accepts 11/17 only.
Patch-File (Join-Path $src 'base\org\compiere\util\Login.java') {
    param($t)
    if ($t -match 'jVersion\.startsWith\("1\.8"\)') { return $t }
    $t.Replace('if (jVersion.startsWith("11"))', "if (jVersion.startsWith(`"1.8`"))`r`n            return true;`r`n        if (jVersion.startsWith(`"11`"))")
}

# --- 3. third-party class path (exclude every jar that contains ADempiere / ZK classes) -----------------------------
Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach ($j in (Get-ChildItem $javaTree -Recurse -Filter '*.jar' -ErrorAction SilentlyContinue)) {
    if ($j.Name -eq 'ant-1.5.jar') { continue }   # old ant 1.5 shadows ant 1.10's Task.setTaskType
    $moduleJar = $false
    try {
        $z = [System.IO.Compression.ZipFile]::OpenRead($j.FullName)
        foreach ($e in $z.Entries) { if ($e.FullName -match '^(org/compiere/|org/adempiere/|org/eevolution/|org/spin/|org/zkoss/)') { $moduleJar = $true; break } }
        $z.Dispose()
    } catch { $moduleJar = $true }
    if (-not $moduleJar) { Copy-Item $j.FullName (Join-Path $cp $j.Name) -Force }
}
# Java 8-compatible replacements for third-party jars that are Java 9+ bytecode in the tree.
foreach ($need in @(
    @{ Name = 'HikariCP-4.0.3.jar'; Url = 'https://repo1.maven.org/maven2/com/zaxxer/HikariCP/4.0.3/HikariCP-4.0.3.jar' },
    @{ Name = 'log4j-1.2.17.jar'; Url = 'https://repo1.maven.org/maven2/log4j/log4j/1.2.17/log4j-1.2.17.jar' })) {
    $dest = Join-Path $cp $need.Name
    if (-not (Test-Path $dest)) { Invoke-WebRequest $need.Url -OutFile $dest -TimeoutSec 120 }
}
Remove-Item (Join-Path $cp 'HikariCP-5.0.1.jar'), (Join-Path $cp 'log4j-api-2.17.1.jar'), (Join-Path $cp 'log4j-core-2.17.1.jar'), (Join-Path $cp 'oracle.jar') -ErrorAction SilentlyContinue

# --- 4. compile everything to Java 8 bytecode ------------------------------------------------------------------------
Get-ChildItem $src -Recurse -Filter '*.java' | ForEach-Object { $_.FullName } | Set-Content (Join-Path $BuildDir 'sources.txt') -Encoding Ascii
& $javac --release 8 -nowarn -proc:none -encoding UTF-8 -d $classes -cp (Join-Path $cp '*') "@$(Join-Path $BuildDir 'sources.txt')"
if ($LASTEXITCODE -ne 0) { throw 'javac failed' }

# --- 5. copy resources (images, properties, ...) preserving package paths --------------------------------------------
foreach ($root in 'base', 'tools', 'client', 'extend', 'JasperReports', 'mods') {
    $rootDir = Join-Path $src $root
    Get-ChildItem $rootDir -Recurse -File | Where-Object { $_.Extension -ne '.java' } | ForEach-Object {
        $rel = $_.FullName.Substring($rootDir.Length + 1)
        $dest = Join-Path $classes $rel
        $dir = Split-Path $dest -Parent
        if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
        Copy-Item $_.FullName $dest -Force
    }
}
Get-ChildItem $src '*.java' -Recurse -ErrorAction SilentlyContinue | Out-Null

# --- 6. jar + runtime libs -------------------------------------------------------------------------------------------
New-Item -ItemType Directory -Force -Path (Join-Path $javaOut 'lib') | Out-Null
$jarPath = Join-Path $javaOut 'adempiere-client.jar'
Remove-Item $jarPath -ErrorAction SilentlyContinue
& $jarTool cf $jarPath -C $classes .
if ($LASTEXITCODE -ne 0) { throw 'jar failed' }

# Runtime libraries the IKVM-hosted client needs (all third-party; ojdbc6 supplies oracle.jdbc.rowset.OracleCachedRowSet).
$runtimeLibs = @('postgresql.jar', 'HikariCP-4.0.3.jar', 'slf4j-api-1.7.36.jar', 'slf4j-simple-1.7.36.jar', 'looks-2.0.4.jar',
    'swingx-1.6.jar', 'lablib-checkboxtree-3.3.jar', 'miglayout-3.7.1-swing.jar', 'vavr-1.0.0-alpha-4.jar', 'jfreechart-1.0.15.jar',
    'jcommon-1.0.18.jar', 'commons-io.jar', 'commons-lang-2.1.jar', 'commons-collections4-4.4.jar', 'barbecue-1.5-beta1.jar',
    'itextpdf-5.5.2.jar', 'iText-2.1.7.jar', 'itext-carriage-0.8.0.jar', 'poi-3.17.jar', 'poi-ooxml-3.17.jar',
    'ooxml-schemas-1.3.jar', 'xmlbeans-2.6.0.jar', 'icepdf-core-6.2.2.jar', 'icepdf-viewer-6.2.2.jar', 'jnlp.jar', 'log4j-1.2.17.jar')
foreach ($lib in $runtimeLibs) {
    $from = Join-Path $cp $lib
    if (Test-Path $from) { Copy-Item $from (Join-Path $javaOut "lib\$lib") -Force }
    else { Write-Warning "runtime lib not found: $lib" }
}
$ojdbc6 = Join-Path $javaTree 'db\ddlutils\lib\ojdbc6.jar'
if (Test-Path $ojdbc6) { Copy-Item $ojdbc6 (Join-Path $javaOut 'lib\ojdbc6.jar') -Force } else { Write-Warning 'ojdbc6.jar not found' }

Write-Host "built $jarPath ($([math]::Round((Get-Item $jarPath).Length / 1MB, 1)) MB) and $((Get-ChildItem (Join-Path $javaOut 'lib') -Filter '*.jar').Count) runtime libs"
