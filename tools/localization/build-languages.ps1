#Requires -Version 7.3
# SPDX-License-Identifier: GPL-2.0-or-later
[CmdletBinding()]
param(
 [Parameter(Mandatory)][string]$EnglishResource,
 [Parameter(Mandatory)][string]$EnglishModule,
 [Parameter(Mandatory)][string]$OutputDirectory
)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$catalog=Get-Content -LiteralPath (Join-Path $repo 'localization/languages.json') -Raw | ConvertFrom-Json
if($catalog.schema -ne 1 -or $catalog.languages.Count -ne 33){throw 'Expected the pinned 33-language catalog.'}
if(@($catalog.languages.name | Sort-Object -Unique).Count -ne $catalog.languages.Count -or
   @($catalog.languages.langId | Sort-Object -Unique).Count -ne $catalog.languages.Count){throw 'Duplicate language identity.'}
if(!('DirectorySync.Localization.SltCompiler' -as [type])){Add-Type -Path (Join-Path $PSScriptRoot 'SltCompiler.cs')}
foreach($language in $catalog.languages){
 if($language.name -notmatch '^[a-z]+$' -or $language.help -notin @('english','czech') -or
    $language.status -notin @('reviewed','machine-draft')){throw 'Invalid language catalog entry.'}
 if($language.name -in @('english','czech')){continue} # Native projects retain their reviewed output.
 $folder=Join-Path $repo "localization/$($language.name)"
 $comment="$($language.nativeName) — machine translation; not native-reviewed"
 [DirectorySync.Localization.SltCompiler]::BuildLanguageModule(
  [IO.Path]::GetFullPath($EnglishResource),[IO.Path]::GetFullPath($EnglishModule),
  (Join-Path $folder 'dirsync.slt'),(Join-Path $folder 'english-ui.sha256'),
  (Join-Path ([IO.Path]::GetFullPath($OutputDirectory)) "$($language.name).slg"),
  $language.name,[uint16]$language.langId,$comment)
}
Write-Output 'Language modules PASS: 31 machine drafts; reviewed English/Czech projects preserved.'
