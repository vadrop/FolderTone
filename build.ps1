param([switch]$RunTests)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$src = Join-Path $root 'src'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw 'Install .NET Framework 4.8+ (64-bit compiler is required).' }
$exe = Join-Path $dist 'FolderTone3.exe'
$options = @('/nologo','/optimize+','/platform:x64','/utf8output','/r:System.Windows.Forms.dll','/r:System.Drawing.dll',
    "/resource:$src\theme_generator.py,FolderTone.theme_generator.py",
    "/resource:$src\inspect_resources.py,FolderTone.inspect_resources.py",
    "$src\FolderTone.cs","$src\SelectionTone.cs","$src\Localization.cs")
& $csc /target:winexe "/out:$exe" @options
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
if ($RunTests) {
    $test = Join-Path $dist 'SelectionToneTests.exe'
    & $csc /target:exe /main:FolderTone.SelectionTests "/out:$test" @options "$root\tests\SelectionToneTests.cs"
    if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
    & $test
    if ($LASTEXITCODE -ne 0) { throw 'Selection tests failed.' }
    $releaseTest = Join-Path $dist 'ReleaseUiTests.exe'
    & $csc /nologo /target:exe /platform:x64 /utf8output /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$releaseTest" "$root\tests\ReleaseUiTests.cs"
    if ($LASTEXITCODE -ne 0) { throw 'Release UI test compilation failed.' }
    & $releaseTest $exe
    if ($LASTEXITCODE -ne 0) { throw 'Compiled EXE UI tests failed.' }
    & py -3.13 "$root\tests\test_generator.py"
    if ($LASTEXITCODE -ne 0) { throw 'Generator tests failed.' }
}
$zip = Join-Path $dist 'FolderTone-3.2-Windows-x64.zip'
Compress-Archive -LiteralPath $exe,"$root\README.md","$root\requirements.txt","$root\docs","$root\CHANGELOG.md" -DestinationPath $zip -Force
$lines = foreach ($file in @($exe,$zip)) {
    ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($file))
}
$lines | Set-Content -LiteralPath (Join-Path $dist 'SHA256SUMS.txt') -Encoding ASCII
Write-Output "Build finished: $dist"
