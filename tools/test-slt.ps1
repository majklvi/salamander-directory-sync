#Requires -Version 7.3
# SPDX-FileCopyrightText: 2026 Michal Várady
# SPDX-License-Identifier: GPL-2.0-or-later
[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration='Release')
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if(!('DirectorySync.Localization.SltCompilerTests' -as [type])){
 Add-Type -Path (Join-Path $PSScriptRoot 'localization/SltCompiler.cs'),(Join-Path $repo 'tests/localization/SltCompilerTests.cs')
}
$fixture=Join-Path $repo ('out/slt-tests/'+[Guid]::NewGuid().ToString('N'))
[DirectorySync.Localization.SltCompilerTests]::Run(
 (Join-Path $repo "out/obj/${Configuration}_x64/lang_dirsync/lang.res"),
 (Join-Path $repo 'localization/czech/dirsync.slt'),
 (Join-Path $repo 'localization/czech/english-ui.sha256'),$fixture)
[DirectorySync.Localization.SltCompilerTests]::RunModules(
 (Join-Path $repo "out/obj/${Configuration}_x64/lang_dirsync/lang.res"),
 (Join-Path $repo "out/bin/${Configuration}_x64/dirsync/lang/english.slg"),
 (Join-Path $repo 'localization/czech/dirsync.slt'),
 (Join-Path $repo 'localization/czech/english-ui.sha256'),(Join-Path $fixture 'modules'))
