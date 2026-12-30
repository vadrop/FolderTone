param([switch]$RunTests)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$src = Join-Path $root 'src'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw 'Install .NET Framework 4.8+ (64-bit compiler is required).' }
$ruExe = Join-Path $dist 'FolderTone-3.2-RU.exe'
$enExe = Join-Path $dist 'FolderTone-3.2-EN.exe'
$options = @('/nologo','/optimize+','/platform:x64','/utf8output','/r:System.Windows.Forms.dll','/r:System.Drawing.dll',
    "/resource:$src\theme_generator.py,FolderTone.theme_generator.py",
    "/resource:$src\inspect_resources.py,FolderTone.inspect_resources.py",
    "$src\FolderTone.cs","$src\SelectionTone.cs","$src\Localization.cs")
& $csc /target:winexe "/out:$ruExe" @options
if ($LASTEXITCODE -ne 0) { throw 'Russian compilation failed.' }
& $csc /target:winexe /define:FOLDERTONE_EN "/out:$enExe" @options
if ($LASTEXITCODE -ne 0) { throw 'English compilation failed.' }
if ($RunTests) {
    foreach ($edition in @('RU','EN')) {
        $test = Join-Path $dist "SelectionToneTests-$edition.exe"
        $testOptions = @($options); if ($edition -eq 'EN') { $testOptions += '/define:FOLDERTONE_EN' }
        & $csc /target:exe /main:FolderTone.SelectionTests "/out:$test" @testOptions "$root\tests\SelectionToneTests.cs"
        if ($LASTEXITCODE -ne 0) { throw "$edition test compilation failed." }
        & $test
        if ($LASTEXITCODE -ne 0) { throw "$edition selection tests failed." }
    }
    $releaseTest = Join-Path $dist 'ReleaseUiTests.exe'
    & $csc /nologo /target:exe /platform:x64 /utf8output /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$releaseTest" "$root\tests\ReleaseUiTests.cs"
    if ($LASTEXITCODE -ne 0) { throw 'Release UI test compilation failed.' }
    & $releaseTest $ruExe $enExe
    if ($LASTEXITCODE -ne 0) { throw 'Compiled EXE UI tests failed.' }
    & py -3.13 "$root\tests\test_generator.py"
    if ($LASTEXITCODE -ne 0) { throw 'Generator tests failed.' }
}
$zip = Join-Path $dist 'FolderTone-3.2-Windows-x64.zip'
Compress-Archive -LiteralPath $ruExe,$enExe,"$root\README.md","$root\requirements.txt","$root\docs","$root\CHANGELOG.md" -DestinationPath $zip -Force
$lines = foreach ($file in @($ruExe,$enExe,$zip)) {
    ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($file))
}
$lines | Set-Content -LiteralPath (Join-Path $dist 'SHA256SUMS.txt') -Encoding ASCII
Write-Output "Build finished: $dist"
