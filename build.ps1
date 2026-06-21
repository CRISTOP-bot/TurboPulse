$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$outputDir = Join-Path $projectDir "bin\Release"
$outputExe = Join-Path $outputDir "TurboPulse.exe"

if (!(Test-Path $outputDir)) { New-Item -ItemType Directory -Path $outputDir -Force | Out-Null }

$wpfDir = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\WPF"
$csc = "C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe"

$refs = @(
    "System.dll",
    "System.Core.dll",
    "System.Xaml.dll"
).ForEach({ "/reference:$_" })

$wpfRefs = @(
    "WindowsBase.dll",
    "PresentationCore.dll",
    "PresentationFramework.dll"
).ForEach({ "/reference:$wpfDir\$_" })

$sources = @(
    "Program.cs",
    "RacingGame.cs",
    "MeshUtils.cs"
).ForEach({ Join-Path $projectDir $_ })

$args = @(
    "/target:winexe",
    "/out:$outputExe",
    "/platform:anycpu",
    "/optimize+",
    "/nologo"
) + $refs + $wpfRefs + $sources

Write-Host "Compiling Turbo Pulse..." -ForegroundColor Cyan
& $csc $args

if ($LASTEXITCODE -eq 0) {
    Write-Host "Build successful! Output: $outputExe" -ForegroundColor Green
} else {
    Write-Host "Build failed!" -ForegroundColor Red
    exit 1
}
