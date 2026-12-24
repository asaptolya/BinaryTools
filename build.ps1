$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$bin = Join-Path $root 'bin'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:winexe /optimize+ /platform:x64 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll ('/win32icon:' + (Join-Path $root 'BinaryTools.ico')) ('/out:' + (Join-Path $bin 'BinaryTools.exe')) (Join-Path $root 'BinaryTools.cs') (Join-Path $root 'Localization.cs')
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
foreach ($test in '--self-test','--ui-smoke') {
  $p = Start-Process -FilePath (Join-Path $bin 'BinaryTools.exe') -ArgumentList $test -WindowStyle Hidden -Wait -PassThru
  if ($p.ExitCode -ne 0) { throw "Failed: $test ($($p.ExitCode))" }
  Write-Host "Passed: $test"
}
& (Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe') -NoProfile -STA -File (Join-Path $root 'test-language.ps1') -Executable (Join-Path $bin 'BinaryTools.exe')
if ($LASTEXITCODE -ne 0) { throw 'Language checks failed' }
