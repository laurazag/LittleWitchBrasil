param()
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Drawing
$dll=Join-Path $PSScriptRoot 'build/LittleWitchBrasil.Translation.dll'
if (!(Test-Path -LiteralPath $dll)) { throw 'Build the plugin first.' }
$manifest=Get-Content (Join-Path $PSScriptRoot 'packaging/manifest.json') -Raw | ConvertFrom-Json
if ($manifest.description.Length -gt 250 -or $manifest.version_number -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid manifest' }
$stage=Join-Path $PSScriptRoot ('build/package-'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
$plugin='BepInEx/plugins/LittleWitchBrasil/LittleWitchBrasil.Translation.dll'
New-Item -ItemType Directory -Path (Split-Path (Join-Path $stage $plugin)) -Force | Out-Null
Copy-Item -LiteralPath $dll -Destination (Join-Path $stage $plugin)
foreach($name in @('README.md','BUILDING.md')) { Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $stage }
foreach($name in @('manifest.json','CHANGELOG.md','icon.png')) { Copy-Item -LiteralPath (Join-Path $PSScriptRoot ('packaging/'+$name)) -Destination $stage }
$im=[Drawing.Image]::FromFile((Join-Path $stage 'icon.png'))
try { if($im.Width -ne 256 -or $im.Height -ne 256){throw 'Icon must be 256x256'} } finally {$im.Dispose()}
$zip=Join-Path $PSScriptRoot ('build/LittleWitchBrasil-'+$manifest.version_number+'-Thunderstore.zip')
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
$archive=[IO.Compression.ZipFile]::OpenRead($zip)
try {
 $expected=@($plugin,'README.md','BUILDING.md','manifest.json','CHANGELOG.md','icon.png')
 if(@($archive.Entries | Where-Object Name).Count -ne $expected.Count){throw 'Unexpected package contents'}
 foreach($name in $expected){if(!$archive.GetEntry($name)){throw ('Missing root/package entry: '+$name)}}
 $sha=[Security.Cryptography.SHA256]::Create();$s=$archive.GetEntry($plugin).Open()
 try {$hash=[BitConverter]::ToString($sha.ComputeHash($s)).Replace('-','')}finally{$s.Dispose();$sha.Dispose()}
 if($hash -ne (Get-FileHash $dll).Hash){throw 'Plugin hash mismatch'}
 [pscustomobject]@{ZIP=$zip;PluginSHA256=$hash;ArchiveSHA256=(Get-FileHash $zip).Hash;Status='PASS: six files, root metadata, 256px icon, unchanged DLL'}
} finally {$archive.Dispose()}
