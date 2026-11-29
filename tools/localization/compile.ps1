#Requires -Version 7.3
# SPDX-FileCopyrightText: 2026 Michal Várady
# SPDX-License-Identifier: GPL-2.0-or-later
[CmdletBinding()]
param(
 [ValidateSet('Compile','Context','Rebase')][string]$Action='Compile',
 [Parameter(Mandatory)][string]$EnglishResource,
 [string]$PreviousEnglishResource,
 [string]$MetadataResource,
 [string]$Archive,
 [string]$Context,
 [Parameter(Mandatory)][string]$Output,
 [string]$OutputContext,
 [string]$Report
)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
if(!$Archive){$Archive=Join-Path $repo 'localization/czech/dirsync.slt'}
if(!$Context){$Context=Join-Path $repo 'localization/czech/english-ui.sha256'}
if(!('DirectorySync.Localization.SltCompiler' -as [type])){Add-Type -Path (Join-Path $PSScriptRoot 'SltCompiler.cs')}
switch($Action){
 Compile {
  [DirectorySync.Localization.SltCompiler]::CompileWithMetadata($EnglishResource,$Archive,$Context,$Output,$MetadataResource)
  Write-Output "SLT compile PASS: $Output"
 }
 Context {
  if(Test-Path -LiteralPath $Output){throw 'Initial context output must be new; use Rebase to update an existing translation.'}
  [IO.File]::WriteAllText([IO.Path]::GetFullPath($Output),[DirectorySync.Localization.SltCompiler]::Context($EnglishResource),[Text.UTF8Encoding]::new($false))
 }
 Rebase {
  if(!$PreviousEnglishResource -or !$OutputContext -or !$Report){throw 'Rebase needs previous English resources, output context and a review report.'}
  [DirectorySync.Localization.SltCompiler]::Rebase($PreviousEnglishResource,$EnglishResource,$Archive,$Context,$Output,$OutputContext,$Report)
 }
}
