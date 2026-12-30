[CmdletBinding()]
param([string]$OutputDir=(Join-Path $PSScriptRoot 'dist'),[string]$ClassicRoot)
$ErrorActionPreference='Stop'
$base=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler=Join-Path $base 'csc.exe'
if(!(Test-Path -LiteralPath $compiler)){throw '64-bit .NET Framework 4.8 is required.'}
$dir=[IO.Path]::GetFullPath($OutputDir)
$null=[IO.Directory]::CreateDirectory($dir)
$src=Join-Path $PSScriptRoot 'src'
$common=@('/nologo','/optimize+','/platform:x64','/target:winexe','/codepage:65001','/debug-',
    '/r:System.Web.Extensions.dll','/r:System.Management.dll',"/win32icon:$PSScriptRoot\assets\key.ico",
    "$src\Core.cs","$src\Classic.cs")
if($ClassicRoot){
    $pins=@('using System.Collections.Generic;', 'namespace Keybench { static class ClassicHashes { public static Dictionary<string,string> Pins=new Dictionary<string,string>{')
    foreach($n in @('PanelData.ps1','PanelCompare.ps1','Check-Unlock.ps1','core_probe.py','fp8_short.py','bench_gemm.py')){
        $hash=(Get-FileHash -LiteralPath (Join-Path $ClassicRoot $n)).Hash
        $pins+='{"'+$n+'","'+$hash+'"},'
    }
    $pins+='};}}'
    $generated=Join-Path $dir 'ClassicHashes.g.cs'
    [IO.File]::WriteAllLines($generated,$pins)
    $common+=@('/define:CLASSIC',$generated)
}
& $compiler "/out:$dir\GPUKeybench.Mcp.exe" @common "$src\Mcp.cs"
if($LASTEXITCODE){throw 'MCP build failed.'}
$wpf='WindowsBase','PresentationCore','PresentationFramework'|ForEach-Object {"/r:$base\WPF\$_.dll"}
& $compiler "/out:$dir\GPUKeybench.exe" "/win32manifest:$src\app.manifest" @wpf /r:System.Xaml.dll "/resource:$PSScriptRoot\assets\key.png,key.png" @common "$src\App.cs"
if($LASTEXITCODE){throw 'GUI build failed.'}
if(!$ClassicRoot){Copy-Item -LiteralPath "$src\worker.py","$src\lt.py" -Destination $dir}
Copy-Item -LiteralPath "$PSScriptRoot\LICENSE" -Destination $dir
"Build complete: $dir"
