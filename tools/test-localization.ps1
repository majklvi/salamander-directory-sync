#Requires -Version 7.3
# SPDX-License-Identifier: GPL-2.0-or-later
[CmdletBinding()]
param(
 [ValidateSet('Debug','Release')][string]$Configuration='Release',
 [ValidateSet('Win32','x64','ARM64')][string]$Platform='x64',
 [string]$Directory
)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if(!$Directory){$Directory=Join-Path $repo "out/bin/${Configuration}_${Platform}/dirsync"}
$Directory=[IO.Path]::GetFullPath($Directory)
$catalog=Get-Content -LiteralPath (Join-Path $repo 'localization/languages.json') -Raw | ConvertFrom-Json
if($catalog.schema -ne 1 -or $catalog.languages.Count -ne 33 -or
   @($catalog.languages.name | Sort-Object -Unique).Count -ne 33 -or
   @($catalog.languages.langId | Sort-Object -Unique).Count -ne 33){throw 'Invalid pinned 33-language catalog.'}
# Resource-only mapping never executes plugin/SLG code and also inspects ARM64.
if(-not ('DirSyncLocalization.Resources' -as [type])){
 Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
namespace DirSyncLocalization {
 public static class Resources {
  [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
  public static extern IntPtr LoadLibraryExW(string file, IntPtr reserved, uint flags);
  [DllImport("kernel32.dll")] public static extern bool FreeLibrary(IntPtr module);
  [DllImport("kernel32.dll", SetLastError=true)] static extern uint SizeofResource(IntPtr module, IntPtr resource);
  [DllImport("kernel32.dll")] static extern IntPtr LoadResource(IntPtr module, IntPtr resource);
  [DllImport("kernel32.dll")] static extern IntPtr LockResource(IntPtr resource);
  [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
  static extern IntPtr FindResourceExW(IntPtr module, IntPtr type, IntPtr name, ushort language);
  delegate bool EnumName(IntPtr module, IntPtr type, IntPtr name, IntPtr parameter);
  [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
  static extern bool EnumResourceNamesW(IntPtr module, IntPtr type, EnumName callback, IntPtr parameter);
  public static string[] Names(IntPtr module, int type) {
   var names=new List<string>();
   EnumName callback=(m,t,n,p)=>{names.Add(n.ToInt64()<=65535?"#"+n.ToInt64():Marshal.PtrToStringUni(n));return true;};
   bool ok=EnumResourceNamesW(module,(IntPtr)type,callback,IntPtr.Zero);
   int error=Marshal.GetLastWin32Error();GC.KeepAlive(callback);
   if(!ok && error!=1813)throw new InvalidOperationException("EnumResourceNames: "+error);
   return names.ToArray();
  }
  public static byte[] Read(IntPtr module,int type,string name,ushort language) {
   bool ordinal=name.StartsWith("#",StringComparison.Ordinal);
   IntPtr key=ordinal?(IntPtr)int.Parse(name.Substring(1)):Marshal.StringToHGlobalUni(name);
   try {
    IntPtr resource=FindResourceExW(module,(IntPtr)type,key,language);
    if(resource==IntPtr.Zero)throw new InvalidOperationException("Missing resource: "+type+"/"+name+"/"+language+"; names="+string.Join(",",Names(module,type))+"; error="+Marshal.GetLastWin32Error());
    uint size=SizeofResource(module,resource);IntPtr data=LockResource(LoadResource(module,resource));
    if(data==IntPtr.Zero || size==0 || size>int.MaxValue)throw new InvalidOperationException("Invalid resource: "+name);
    var bytes=new byte[(int)size];Marshal.Copy(data,bytes,0,bytes.Length);return bytes;
   } finally {if(!ordinal)Marshal.FreeHGlobal(key);}
  }
 }
}
'@
}
$checks=0
function Assert-Localization([bool]$Value,[string]$Description){
 $script:checks++
 if(!$Value){throw $Description}
}
function Same-Bytes([byte[]]$Left,[byte[]]$Right){
 return [Convert]::ToBase64String($Left) -ceq [Convert]::ToBase64String($Right)
}
$modules=@{}
try{
 $machine=@{Win32=0x14c;x64=0x8664;ARM64=0xaa64}[$Platform]
 foreach($relative in @('dirsync.spl')+@($catalog.languages | ForEach-Object {"lang/$($_.name).slg"})){
  $path=Join-Path $Directory $relative
  $reader=[IO.BinaryReader]::new([IO.File]::OpenRead($path))
  try{
   Assert-Localization ($reader.ReadUInt16() -eq 0x5a4d) "Not a PE: $relative"
   $reader.BaseStream.Position=0x3c;$offset=$reader.ReadUInt32();$reader.BaseStream.Position=$offset
   Assert-Localization ($reader.ReadUInt32() -eq 0x4550 -and $reader.ReadUInt16() -eq $machine) "Wrong PE architecture: $relative"
  }finally{$reader.Dispose()}
  $version=[Diagnostics.FileVersionInfo]::GetVersionInfo($path)
  Assert-Localization ($version.FileMajorPart -eq 0 -and $version.FileMinorPart -eq 4 -and $version.FileBuildPart -eq 1) "Wrong 0.4.1 version: $relative"
  if($relative -ne 'dirsync.spl'){
   $name=[IO.Path]::GetFileNameWithoutExtension($relative).ToUpperInvariant()
   Assert-Localization ($version.InternalName -ceq $name -and $version.OriginalFilename -ceq "$name.SLG") "Wrong language module identity: $relative"
  }
  $handle=[DirSyncLocalization.Resources]::LoadLibraryExW($path,[IntPtr]::Zero,0x22)
  Assert-Localization ($handle -ne [IntPtr]::Zero) "Cannot map resource-only PE: $relative"
  $modules[$relative]=$handle
 }
 $plugin=$modules['dirsync.spl'];$english=$modules['lang/english.slg']
 $marker=[DirSyncLocalization.Resources]::Read($plugin,10,'OPEN_SAMANDARIN_EMBEDDED_ENGLISH',0x409)
 Assert-Localization (Same-Bytes $marker ([byte[]](0x4f,0,0x53,0,0x45,0,0x31,0))) 'Wrong embedded-English marker'
 $expectedPayloads=@($catalog.languages | Where-Object name -ne 'english' | ForEach-Object {"LP_$($_.name.ToUpperInvariant())_DIRSYNC"})
 $actualPayloads=@([DirSyncLocalization.Resources]::Names($plugin,10) | Where-Object {$_ -like 'LP_*_DIRSYNC'})
 Assert-Localization ($actualPayloads.Count -eq $expectedPayloads.Count -and !(Compare-Object $expectedPayloads $actualPayloads)) 'Embedded language inventory differs from the pinned catalog'
 $rc=[IO.File]::ReadAllText((Join-Path $repo 'src/embedded_languages.rc'))
 foreach($language in $catalog.languages | Where-Object name -ne 'english'){
  $name=$language.name;$payload="LP_$($name.ToUpperInvariant())_DIRSYNC"
  $embedded=[DirSyncLocalization.Resources]::Read($plugin,10,$payload,0)
  Assert-Localization (Same-Bytes $embedded ([IO.File]::ReadAllBytes((Join-Path $Directory "lang/$name.slg")))) "Embedded $name differs from its legacy SLG"
  Assert-Localization ($rc.Contains("$payload RCDATA `"$name.slg`"")) "Embedded declaration missing: $name"
  $handle=$modules["lang/$name.slg"]
  foreach($type in @(5,6)){
   $expected=[DirSyncLocalization.Resources]::Names($english,$type)
   $actual=[DirSyncLocalization.Resources]::Names($handle,$type)
   Assert-Localization ($actual.Count -eq $expected.Count -and !(Compare-Object $expected $actual)) "Incomplete language resource inventory: $name/$type"
   foreach($key in $expected){
    $data=[DirSyncLocalization.Resources]::Read($handle,$type,$key,[uint16]$language.langId)
    Assert-Localization ($data.Length -gt 0) "Missing translated payload: $name/$type/$key"
   }
  }
 }
 # Every English dialog/string/menu/accelerator must be identical to the legacy
 # module. This includes F1 language resources and all compact native layouts.
 foreach($type in @(4,5,6,9)){
  $names=[DirSyncLocalization.Resources]::Names($english,$type)
  $actual=[DirSyncLocalization.Resources]::Names($plugin,$type)
  Assert-Localization (($names.Count -eq $actual.Count) -and -not (Compare-Object $names $actual)) "English resource inventory differs: type $type"
  foreach($name in $names){
   $expected=[DirSyncLocalization.Resources]::Read($english,$type,$name,0x409)
   $found=[DirSyncLocalization.Resources]::Read($plugin,$type,$name,0x409)
   Assert-Localization (Same-Bytes $expected $found) "Embedded English resource differs: $type/$name"
  }
 }
 Assert-Localization (([DirSyncLocalization.Resources]::Names($plugin,16)).Count -eq 1) 'Plugin must have one VERSIONINFO resource'
}finally{
 foreach($handle in $modules.Values){[void][DirSyncLocalization.Resources]::FreeLibrary($handle)}
}
Write-Output "Embedded localization PASS: $checks checks ($Configuration|$Platform); 33 languages, all embedded/legacy payloads, identities and English UI."
