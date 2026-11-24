[CmdletBinding()]
param(
    [ValidateSet('App', 'Redux')]
    [string] $Target = 'App',

    [string] $PackagePath,
    [string] $GameRoot,
    [string] $GameStorage,

    [ValidateSet('Color', 'Lite')]
    [string] $Variant = 'Color'
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$dist = Join-Path $root 'dist'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'The 64-bit .NET Framework C# compiler is required.'
}
New-Item -ItemType Directory -Path $dist -Force | Out-Null

function Invoke-Compiler {
    param([string[]] $Options)
    & $compiler @Options
    if ($LASTEXITCODE -ne 0) { throw "C# compilation failed ($LASTEXITCODE)." }
}

function Invoke-Builder {
    param([string] $Executable, [string[]] $Options)
    & $Executable @Options
    if ($LASTEXITCODE -ne 0) { throw "Build step failed: $Executable ($LASTEXITCODE)." }
}

if ($Target -eq 'App') {
    $app = Join-Path $root 'app'
    $exe = Join-Path $dist 'RejoinFPS.exe'
    $options = @(
        '/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/codepage:65001',
        "/win32manifest:$app\RejoinFPS.manifest", "/win32icon:$app\RejoinFPS.ico",
        "/out:$exe", '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll'
    )
    if ($PackagePath) {
        $package = (Resolve-Path -LiteralPath $PackagePath).Path
        if ([IO.Path]::GetFileName($package) -ne 'texture-lite-color-v3.rpf') {
            throw 'This version of the app embeds texture-lite-color-v3.rpf.'
        }
        $options += "/resource:$package,texture-lite-color-v3.rpf"
    }
    $options += @("$app\App.cs", "$app\Profiles.cs", "$app\ReduxPackage.cs", "$app\ScreenModes.cs")
    Invoke-Compiler -Options $options
    Write-Output $exe
    return
}

if (-not $GameRoot) { throw 'Use -GameRoot to provide the installed Rejoin GTA V folder.' }
$game = (Resolve-Path -LiteralPath $GameRoot).Path
foreach ($file in @('GTA5.exe', 'x64g.rpf', 'x64i.rpf')) {
    if (-not (Test-Path -LiteralPath (Join-Path $game $file) -PathType Leaf)) {
        throw "Missing required game file: $file"
    }
}
if ($Variant -eq 'Color') {
    if (-not $GameStorage) {
        $GameStorage = Join-Path (Split-Path -Parent $game) 'client\data\game-storage'
    }
    $GameStorage = (Resolve-Path -LiteralPath $GameStorage).Path
    if (-not (Get-ChildItem -LiteralPath $GameStorage -File -Filter 'update+update.rpf_*' | Select-Object -First 1)) {
        throw 'Rejoin game-storage is missing the cached update.rpf. Use -GameStorage for its actual location.'
    }
    $python = (Get-Command python -ErrorAction Stop).Source
}

$work = Join-Path $root '.build'
$packages = Join-Path $work 'dependencies'
$run = Join-Path $work ([Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run,$packages -Force | Out-Null

function Get-PackageLibrary {
    param([string] $Id, [string] $Version, [string] $RelativeLibrary)
    $cache = Join-Path $packages "$Id-$Version"
    $library = Join-Path $cache $RelativeLibrary
    if (-not (Test-Path -LiteralPath $library -PathType Leaf)) {
        $zip = Join-Path $run "$Id.zip"
        $uri = "https://api.nuget.org/v3-flatcontainer/$Id/$Version/$Id.$Version.nupkg"
        Invoke-WebRequest -Uri $uri -UseBasicParsing -OutFile $zip
        Expand-Archive -LiteralPath $zip -DestinationPath $cache -Force
        if (-not (Test-Path -LiteralPath $library -PathType Leaf)) {
            throw "The NuGet package is missing $RelativeLibrary."
        }
    }
    return $library
}

$libraries = @(
    (Get-PackageLibrary 'codewalker.core' '1.0.3' 'lib\netstandard2.0\CodeWalker.Core.dll')
    (Get-PackageLibrary 'sharpdx' '4.2.0' 'lib\net45\SharpDX.dll')
    (Get-PackageLibrary 'sharpdx.mathematics' '4.2.0' 'lib\net45\SharpDX.Mathematics.dll')
)
foreach ($library in $libraries) { Copy-Item -LiteralPath $library -Destination $run }

$redux = Join-Path $root 'redux'
$common = @('/nologo', '/platform:x64', '/optimize+', '/codepage:65001',
    "/reference:$framework\netstandard.dll", "/reference:$run\CodeWalker.Core.dll")
$buildTextures = Join-Path $run 'BuildRedux.exe'
Invoke-Compiler -Options ($common + @('/main:BuildRedux', "/out:$buildTextures",
    "$redux\BuildRedux.cs", "$redux\ScanAssets.cs"))
$assets = Join-Path $run 'assets'
Invoke-Builder -Executable $buildTextures -Options @($game, $assets)

$assemble = Join-Path $run 'AssembleRejoinRedux.exe'
Invoke-Compiler -Options ($common + @('/reference:System.Xml.Linq.dll', "/out:$assemble",
    "$redux\AssembleRejoinRedux.cs"))

$name = if ($Variant -eq 'Color') { 'texture-lite-color-v3.rpf' } else { 'texture-lite-v2.rpf' }
$staged = Join-Path $run $name
$assembleArgs = @($assets, $staged)
if ($Variant -eq 'Color') {
    $extract = Join-Path $run 'ExtractWeather.exe'
    Invoke-Compiler -Options ($common + @("/out:$extract", "$redux\ExtractWeather.cs"))
    $stock = Join-Path $run 'stock'
    $color = Join-Path $run 'color'
    Invoke-Builder -Executable $extract -Options @($game, $GameStorage, $stock)
    Invoke-Builder -Executable $python -Options @("$redux\BoostTimecycleColor.py", (Join-Path $stock 'update.rpf'), $color)
    $assembleArgs += $color
}
Invoke-Builder -Executable $assemble -Options $assembleArgs
$result = Join-Path $dist $name
Copy-Item -LiteralPath $staged -Destination $result -Force
Write-Output $result
