#Requires -Version 7.3
# SPDX-License-Identifier: GPL-2.0-or-later
[CmdletBinding()]
param([switch]$SourcesOnly)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$checks=0
function Assert-Help([bool]$ok,[string]$message){if(!$ok){throw $message};$script:checks++}
function Read-HelpXml([string]$path){
 $settings=[Xml.XmlReaderSettings]::new();$settings.DtdProcessing=[Xml.DtdProcessing]::Ignore;$settings.XmlResolver=$null
 $bytes=[IO.File]::ReadAllBytes($path)
 $encoding=if([Text.Encoding]::ASCII.GetString($bytes,0,[Math]::Min(512,$bytes.Length)) -match 'charset=windows-1250'){[Text.Encoding]::GetEncoding(1250)}else{[Text.UTF8Encoding]::new($false,$true)}
 $text=[IO.StringReader]::new($encoding.GetString($bytes));$reader=[Xml.XmlReader]::Create($text,$settings)
 try{$document=[Xml.XmlDocument]::new();$document.XmlResolver=$null;$document.Load($reader);return ,$document}finally{$reader.Dispose();$text.Dispose()}
}
$ids=[regex]::Matches([IO.File]::ReadAllText((Join-Path $repo 'src\help_context.h')),'(?m)^#define (IDH_DIRSYNC_\w+) (\d+)\s*$')
Assert-Help ($ids.Count -eq 13) 'Expected thirteen stable help context IDs.'
Assert-Help ((@($ids|ForEach-Object{$_.Groups[2].Value}|Select-Object -Unique)).Count -eq $ids.Count) 'Duplicate help context IDs.'
$sourceFiles=@('src/help_context.h')
foreach($locale in @('english','czech')){
 $root=Join-Path $repo "help\$locale"
 $pages=@(Get-ChildItem -LiteralPath $root -Filter '*.htm' -File -Recurse)
 Assert-Help ($pages.Count -eq 13) "Expected thirteen $locale topics."
 foreach($page in $pages){
  $doc=Read-HelpXml $page.FullName
  Assert-Help ($doc.DocumentElement.GetAttribute('lang') -eq $(if($locale -eq 'english'){'en'}else{'cs'})) "Wrong language: $($page.Name)"
  Assert-Help ($null -ne $doc.SelectSingleNode('//*[local-name()="div" and @id="help_page"]')) "Missing native page wrapper: $($page.Name)"
  Assert-Help ($null -eq $doc.SelectSingleNode('//*[local-name()="script" or local-name()="iframe"]')) "Active/remote content in $($page.Name)"
  Assert-Help ($doc.SelectNodes('//*[local-name()="link" and @rel="stylesheet"]').Count -eq 2) "Native styles missing: $($page.Name)"
  foreach($node in $doc.SelectNodes('//*[@href or @src]')){
   $link=if($node.HasAttribute('href')){$node.GetAttribute('href')}else{$node.GetAttribute('src')}
   if($link -match '^https://'){
    Assert-Help ($node.LocalName -eq 'a') "Remote page dependency: $link";continue
   }
   Assert-Help ($link -notmatch '^[a-zA-Z][a-zA-Z0-9+.-]*:') "Unexpected URL scheme: $link"
   $parts=$link.Split('#',2);$file=if($parts[0]){[IO.Path]::GetFullPath((Join-Path $page.DirectoryName $parts[0]))}else{$page.FullName}
   Assert-Help ($file.StartsWith($root+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) "Link escapes language help: $link"
   Assert-Help (Test-Path -LiteralPath $file -PathType Leaf) "Broken help link: $($page.Name) -> $link"
   if($parts.Count -eq 2){$target=Read-HelpXml $file;Assert-Help ($null -ne $target.SelectSingleNode("//*[@id='$($parts[1])']")) "Broken help anchor: $link"}
  }
 }
 foreach($name in @('dirsync.hhc','dirsync.hhk')){
  $doc=Read-HelpXml (Join-Path $root $name)
  foreach($node in $doc.SelectNodes('//param[@name="Local"]')){Assert-Help (Test-Path -LiteralPath (Join-Path $root $node.GetAttribute('value')) -PathType Leaf) "Broken $name topic"}
  Assert-Help ($doc.SelectNodes('//param[@name="Local"]').Count -ge 13) "Incomplete $name"
 }
 $project=[IO.File]::ReadAllText((Join-Path $root 'dirsync.hhp'),$(if($locale -eq 'czech'){[Text.Encoding]::GetEncoding(1250)}else{[Text.Encoding]::UTF8}))
 foreach($id in $ids){
  $m=[regex]::Match($project,'(?m)^'+$id.Groups[1].Value+'=(.+)$')
  Assert-Help ($m.Success -and (Test-Path -LiteralPath (Join-Path $root $m.Groups[1].Value.Trim()) -PathType Leaf)) "Unmapped context $($id.Groups[1].Value)"
  $map=[regex]::Match($project,'(?m)^#define '+$id.Groups[1].Value+' (\d+)\s*$')
  Assert-Help ($map.Success -and $map.Groups[1].Value -ceq $id.Groups[2].Value) "CHM context ID drift: $($id.Groups[1].Value)"
 }
 $index=[IO.File]::ReadAllText((Join-Path $root 'index.htm'))
 Assert-Help ($index -match 'ALPHA SOFTWARE|ALFA VERZE') 'Missing alpha warning.'
 Assert-Help ($index -match 'RISK OF DATA LOSS|NEBEZPEČÍ ZTRÁTY DAT') 'Missing data-loss warning.'
 Assert-Help ($index -match 'NO WARRANTY|ŽÁDNOU ZÁRUKU') 'Missing no-warranty warning.'
 $sourceFiles+=@(Get-ChildItem -LiteralPath $root -File -Recurse|ForEach-Object{[IO.Path]::GetRelativePath($repo,$_.FullName).Replace('\','/')})
}
if(!$SourcesOnly){
 $manifest=Get-Content -LiteralPath (Join-Path $repo 'help\compiled\manifest.json') -Raw|ConvertFrom-Json
 Assert-Help ($manifest.format -eq 1 -and $manifest.archives.Count -eq 2) 'Invalid bundled-help manifest.'
 $actual=@($sourceFiles|Sort-Object);$recorded=@($manifest.sources.path|Sort-Object)
 Assert-Help (($actual -join "`n") -ceq ($recorded -join "`n")) 'Help source inventory changed; rebuild bundled help.'
 foreach($entry in @($manifest.sources)+@($manifest.archives)){
  $path=[IO.Path]::GetFullPath((Join-Path $repo $entry.path))
  Assert-Help ($path.StartsWith($repo+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) 'Manifest path escapes repository.'
  Assert-Help ((Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant() -ceq $entry.sha256) "Stale/changed bundled help: $($entry.path); run build-help.ps1 -UpdateBundled."
 }
 foreach($entry in $manifest.archives){
  $data=[IO.File]::ReadAllBytes((Join-Path $repo $entry.path))
  Assert-Help ($data.Length -ge 1024 -and [Text.Encoding]::ASCII.GetString($data,0,4) -eq 'ITSF') 'Invalid CHM signature.'
 }
}
Write-Output "Help verification PASS: $checks checks; both languages, local links, styles, contents/index, contexts and bundled hashes."
