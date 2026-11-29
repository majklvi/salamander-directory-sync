#Requires -Version 7.3
# SPDX-FileCopyrightText: 2026 Michal Várady
# SPDX-License-Identifier: GPL-2.0-or-later
[CmdletBinding()]
param(
 [Parameter(Mandatory)][ValidateSet('Prepare','Export','Import','Build')][string]$Action,
 [Parameter(Mandatory)][string]$Workspace,
 [string]$TranslatorExe,
 [string]$Archive,
 [string]$PreviousArchive,
 [string]$ImportedModule,
 [ValidatePattern('^build(-[a-zA-Z0-9]+)?$')][string]$BuildDirectoryName='build'
)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$workspacePath=[IO.Path]::GetFullPath($Workspace)
if(!$workspacePath.StartsWith((Join-Path $repo 'out')+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Prototype workspace must be below this checkout''s ignored out/ directory.'}
if($workspacePath -match '[^\x00-\x7f]' -or $workspacePath.Length -gt 170){throw 'This legacy Translator prototype needs a short ASCII workspace path; plugin path support is unchanged.'}
$helper=Join-Path $PSScriptRoot 'pe_resources.py'
function Invoke-ResourceHelper([string[]]$Arguments){
 & python $helper @Arguments
 if($LASTEXITCODE -ne 0){throw 'Resource helper failed.'}
}
function Project([string]$Folder,[string]$Original,[string]$Translated){
 [void][IO.Directory]::CreateDirectory($Folder)
 $content=@"
[Files]
Original=$Original
Translated=$Translated
Include=$workspacePath\dirsync.rh2
ExportAsTextArchive=$Folder\dirsync.slt

[Settings]
ExpandStrings=1
ExpandMenus=1
ExpandDialogs=1
SelectedTreeItem=0

[DialogsTranslation]

[MenusTranslation]

[StringsTranslation]

[Relayout]
"@
 [IO.File]::WriteAllText((Join-Path $Folder 'dirsync.atp'),$content.Replace("`r`n","`n").Replace("`n","`r`n"),[Text.Encoding]::ASCII)
}
function Translator([string[]]$Arguments){
 $start=[Diagnostics.ProcessStartInfo]::new((Join-Path $workspacePath 'translator.exe'))
 $start.WorkingDirectory=$workspacePath;$start.UseShellExecute=$false;$start.CreateNoWindow=$true
 foreach($argument in $Arguments){[void]$start.ArgumentList.Add($argument)}
 $process=[Diagnostics.Process]::Start($start)
 if(!$process.WaitForExit(30000)){$process.Kill();throw 'Translator exceeded 30 seconds; quiet mode did not complete. Inspect this disposable workspace.'}
 # Historical Translator convention: 1 = quiet success, 2 = failure.
 if($process.ExitCode -ne 1){throw "Translator failed with exit code $($process.ExitCode)."}
 Write-Output "Translator PASS: $($Arguments[0]) (exit 1)."
}
switch($Action){
 Prepare {
  if(Test-Path -LiteralPath $workspacePath){throw 'Prepare requires a new workspace.'}
  if(!$TranslatorExe -or !(Test-Path -LiteralPath $TranslatorExe -PathType Leaf)){throw 'Supply an existing trusted Translator executable explicitly.'}
  [void][IO.Directory]::CreateDirectory($workspacePath)
  Copy-Item -LiteralPath $TranslatorExe -Destination (Join-Path $workspacePath 'translator.exe')
  Copy-Item -LiteralPath (Join-Path $repo 'src/resource.h') -Destination (Join-Path $workspacePath 'dirsync.rh2')
  $binary=Join-Path $repo 'out/bin/Release_x64/dirsync/lang'
  Invoke-ResourceHelper @('prepare',(Join-Path $binary 'english.slg'),(Join-Path $binary 'czech.slg'),(Join-Path $workspacePath 'normalized'))
  Project (Join-Path $workspacePath 'normalized') (Join-Path $workspacePath 'normalized/english.slg') (Join-Path $workspacePath 'normalized/czech.slg')
  Write-Output "Prepared $workspacePath. Production sources and outputs are unchanged."
 }
 Export {
  if(!$Archive){throw 'Supply a NEW archive output directory.'}
  $archivePath=[IO.Path]::GetFullPath($Archive)
  if(Test-Path -LiteralPath $archivePath){throw 'Export output directory must be new.'}
  [void][IO.Directory]::CreateDirectory($archivePath)
  # Translator compares this archive with the CRC remembered in the edited SLG.
  # Without it an edited project can ask an interactive safety question even
  # in quiet mode. Preserve the previous archive; never patch its CRC metadata.
  if($PreviousArchive){Copy-Item -LiteralPath $PreviousArchive -Destination (Join-Path $archivePath 'dirsync.slt')}
  Translator @('-quiet-export-slt',$archivePath,(Join-Path $workspacePath 'normalized/dirsync.atp'))
  if(!(Test-Path -LiteralPath (Join-Path $archivePath 'dirsync.slt'))){throw 'Translator did not produce its archive.'}
 }
 Import {
  if(!$Archive -or !(Test-Path -LiteralPath $Archive -PathType Leaf)){throw 'Supply a dirsync.slt archive.'}
  $import=Join-Path $workspacePath 'import'
  if(Test-Path -LiteralPath $import){throw 'Import requires a fresh workspace (import/ already exists).'}
  [void][IO.Directory]::CreateDirectory($import)
  [void][IO.Directory]::CreateDirectory((Join-Path $import 'archive'))
  Copy-Item -LiteralPath $Archive -Destination (Join-Path $import 'archive/dirsync.slt')
  # Import into a fresh English target, not a copy of the already translated SLG.
  Copy-Item -LiteralPath (Join-Path $workspacePath 'normalized/english.slg') -Destination (Join-Path $import 'czech.slg')
  Project $import (Join-Path $workspacePath 'normalized/english.slg') (Join-Path $import 'czech.slg')
  Translator @('-quiet-import-slt',(Join-Path $import 'archive'),(Join-Path $import 'dirsync.atp'))
  $roundtrip=Join-Path $import 'roundtrip';[void][IO.Directory]::CreateDirectory($roundtrip)
  Translator @('-quiet-export-slt',$roundtrip,(Join-Path $import 'dirsync.atp'))
  Copy-Item -LiteralPath (Join-Path $import 'czech.slg') -Destination (Join-Path $import 'restored-czech.slg')
  Invoke-ResourceHelper @('restore',(Join-Path $import 'restored-czech.slg'),(Join-Path $workspacePath 'normalized/control-ids.json'))
  Invoke-ResourceHelper @('model',(Join-Path $import 'restored-czech.slg'),(Join-Path $import 'model.json'))
  Write-Output "Imported module: $import\restored-czech.slg"
 }
 Build {
  if(!$ImportedModule -or !(Test-Path -LiteralPath $ImportedModule -PathType Leaf)){throw 'Supply the restored imported module explicitly.'}
  $build=Join-Path $workspacePath $BuildDirectoryName;if(Test-Path -LiteralPath $build){throw 'Build directory must be new.'}
  Invoke-ResourceHelper @('emit-res',([IO.Path]::GetFullPath($ImportedModule)),(Join-Path $build 'resources'))
  foreach($name in @('lang_dirsync_czech','dirsync','dirsync_ui_czech_tests')){
   [xml]$projectXml=[IO.File]::ReadAllText((Join-Path $repo "build-support/$name.vcxproj"))
   $namespace=[Xml.XmlNamespaceManager]::new($projectXml.NameTable);$namespace.AddNamespace('m','http://schemas.microsoft.com/developer/msbuild/2003')
   foreach($node in $projectXml.SelectNodes('//m:Import[@Project="common.props"]',$namespace)){$node.Project=Join-Path $repo 'build-support/common.props'}
   foreach($node in $projectXml.SelectNodes('//m:Import[@Project="czech-slt.targets"]',$namespace)){[void]$node.ParentNode.RemoveChild($node)}
   foreach($node in $projectXml.SelectNodes('//m:ProjectReference',$namespace)){
    $node.Include=if($node.Include -eq 'lang_dirsync_czech.vcxproj'){Join-Path $build 'lang_dirsync_czech.vcxproj'}else{Join-Path $repo ('build-support/'+$node.Include)}
   }
   if($name -ne 'dirsync'){
    foreach($node in $projectXml.SelectNodes('//m:ResourceCompile[@Include]',$namespace)){[void]$node.ParentNode.RemoveChild($node)}
    $object=$projectXml.CreateElement('Object',$projectXml.DocumentElement.NamespaceURI)
    $object.SetAttribute('Include',(Join-Path $build 'resources/imported.res'))
    [void]$projectXml.SelectSingleNode('//m:ItemGroup',$namespace).AppendChild($object)
   }
   $projectXml.Save((Join-Path $build "$name.vcxproj"))
  }
  $vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
  $installation=& $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
  if(!$installation){throw 'Visual Studio C++ tools not found.'}
  foreach($name in @('dirsync','dirsync_ui_czech_tests')){
   $start=[Diagnostics.ProcessStartInfo]::new((Join-Path $installation 'MSBuild/Current/Bin/MSBuild.exe'))
   $start.WorkingDirectory=$repo;$start.UseShellExecute=$false;$start.CreateNoWindow=$true
   foreach($argument in @((Join-Path $build "$name.vcxproj"),'/m','/nr:false','/nologo','/noconsolelogger','/p:Configuration=Release','/p:Platform=x64',"/p:OutputRoot=$build\output\",'/fl',"/flp:logfile=$build\$name.log;verbosity=normal;encoding=UTF-8")){[void]$start.ArgumentList.Add($argument)}
   $process=[Diagnostics.Process]::Start($start)
   if(!$process.WaitForExit(300000)){$process.Kill($true);throw 'Prototype build timed out.'}
   if($process.ExitCode -ne 0){throw "Prototype build failed; inspect $build\$name.log"}
  }
  & (Join-Path $repo 'tools/test-localization.ps1') -Directory (Join-Path $build 'output/bin/Release_x64/dirsync')
  Invoke-ResourceHelper @('compare',([IO.Path]::GetFullPath($ImportedModule)),(Join-Path $build 'output/bin/Release_x64/dirsync/lang/czech.slg'))
  & (Join-Path $build 'output/tests/Release_x64/dirsync_ui_czech_tests.exe')
  if($LASTEXITCODE -ne 0){throw 'Imported Czech UI test failed.'}
  Write-Output "Prototype build PASS: $build"
 }
}
