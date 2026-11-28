#Requires -Version 7.3
# SPDX-License-Identifier: GPL-2.0-or-later
[CmdletBinding()]
param([string]$CompilerPath,[string]$OutputDirectory,[switch]$UpdateBundled)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if(!$CompilerPath){
 $command=Get-Command chmcmd.exe -ErrorAction SilentlyContinue
 if($command){$CompilerPath=$command.Source}
 elseif(Test-Path -LiteralPath 'C:\lazarus\fpc\3.2.2\bin\x86_64-win64\chmcmd.exe'){$CompilerPath='C:\lazarus\fpc\3.2.2\bin\x86_64-win64\chmcmd.exe'}
}
if(!$CompilerPath -or !(Test-Path -LiteralPath $CompilerPath -PathType Leaf)){throw 'Specify -CompilerPath to the Free Pascal chmcmd compiler. No SDK or host changes are needed.'}
if(!$OutputDirectory){$OutputDirectory=Join-Path $repo ('out\help-'+[guid]::NewGuid().ToString('N'))}
$output=[IO.Path]::GetFullPath($OutputDirectory)
if(Test-Path -LiteralPath $output){throw 'Output directory must be new.'}
[void][IO.Directory]::CreateDirectory((Join-Path $output 'src'))
Copy-Item -LiteralPath (Join-Path $repo 'src\help_context.h') -Destination (Join-Path $output 'src\help_context.h')
foreach($locale in @('english','czech')){
 $stage=Join-Path $output "help\$locale"
 [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($stage))
 Copy-Item -LiteralPath (Join-Path $repo "help\$locale") -Destination $stage -Recurse
 # HTML Help's full-text result titles use the archive's legacy code page.
 # Keep authored/browser pages UTF-8; transcode only the CHM compilation copy.
 $codePage=if($locale -eq 'czech'){1250}else{1252}
 $encoding=[Text.Encoding]::GetEncoding($codePage,[Text.EncoderFallback]::ExceptionFallback,[Text.DecoderFallback]::ExceptionFallback)
 foreach($page in Get-ChildItem -LiteralPath $stage -Filter '*.htm' -File -Recurse){
  $html=[IO.File]::ReadAllText($page.FullName).Replace('charset=utf-8',"charset=windows-$codePage")
  $encoded=[Text.StringBuilder]::new()
  foreach($character in $html.ToCharArray()){
   try{[void]$encoding.GetByteCount([string]$character);[void]$encoded.Append($character)}
   catch [Text.EncoderFallbackException]{[void]$encoded.Append('&#'+[int]$character+';')}
  }
  [IO.File]::WriteAllText($page.FullName,$encoded.ToString(),$encoding)
 }
 $start=[Diagnostics.ProcessStartInfo]::new([IO.Path]::GetFullPath($CompilerPath))
 $start.WorkingDirectory=$stage;$start.UseShellExecute=$false;$start.CreateNoWindow=$true
 $start.RedirectStandardOutput=$true;$start.RedirectStandardError=$true
 [void]$start.ArgumentList.Add('--html-scan');[void]$start.ArgumentList.Add('dirsync.hhp')
 $process=[Diagnostics.Process]::Start($start)
 $stdout=$process.StandardOutput.ReadToEndAsync();$stderr=$process.StandardError.ReadToEndAsync()
 if(!$process.WaitForExit(120000)){$process.Kill($true);throw "Help compiler timed out: $locale"}
 $log=$stdout.GetAwaiter().GetResult()+$stderr.GetAwaiter().GetResult()
 [IO.File]::WriteAllText((Join-Path $output "$locale.log"),$log,[Text.UTF8Encoding]::new($false))
 if($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath (Join-Path $stage 'dirsync.chm'))){throw "Help compilation failed: $locale`n$log"}
 $magic=[IO.File]::ReadAllBytes((Join-Path $stage 'dirsync.chm'))
 if($magic.Length -lt 1024 -or [Text.Encoding]::ASCII.GetString($magic,0,4) -ne 'ITSF'){throw "Invalid CHM: $locale"}
 Write-Output "Help compile PASS: $locale; $($magic.Length) bytes"
}
if($UpdateBundled){
 $sources=@('src/help_context.h')+@(foreach($locale in @('english','czech')){
  Get-ChildItem -LiteralPath (Join-Path $repo "help\$locale") -File -Recurse | ForEach-Object{[IO.Path]::GetRelativePath($repo,$_.FullName).Replace('\','/')}
 })
 $manifest=[ordered]@{format=1;compiler='Free Pascal chmcmd';sources=@($sources | Sort-Object | ForEach-Object{
  [ordered]@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $repo $_)).Hash.ToLowerInvariant()}
 });archives=@()}
 foreach($locale in @('english','czech')){
  $destination=Join-Path $repo "help\compiled\$locale\dirsync.chm"
  [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination))
  Copy-Item -LiteralPath (Join-Path $output "help\$locale\dirsync.chm") -Destination $destination
  $manifest.archives+=@{path="help/compiled/$locale/dirsync.chm";sha256=(Get-FileHash -LiteralPath $destination).Hash.ToLowerInvariant()}
 }
 [IO.File]::WriteAllText((Join-Path $repo 'help\compiled\manifest.json'),($manifest|ConvertTo-Json -Depth 6),[Text.UTF8Encoding]::new($false))
 & (Join-Path $PSScriptRoot 'test-help.ps1')
 Write-Output 'Updated bundled help archives and source hashes. Commit the authored sources and compiled snapshots together.'
}
Write-Output "Help build evidence: $output"
