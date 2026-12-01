param(
    [ValidatePattern('^[a-zA-Z0-9.-]+$')][string]$HostName='makani-demo.localhost',
    [string]$Name=('package-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
)
$ErrorActionPreference='Stop'
if($Name -notmatch '^[a-zA-Z0-9-]+$'){throw 'Use a simple new package name.'}
$repo=Split-Path $PSScriptRoot -Parent
$package=Join-Path $repo ('src/Shop.Api/obj/makani-demo/'+$Name)
if(Test-Path -LiteralPath $package){throw 'Package exists; choose another name.'}
Push-Location $repo
try {
    & dotnet build tools/Shop.DemoPack/Shop.DemoPack.csproj -c Release -v quiet
    if($LASTEXITCODE -ne 0){throw 'Backend build failed.'}
    Push-Location (Join-Path $repo 'client')
    try { & npm.cmd run build; if($LASTEXITCODE -ne 0){throw 'Frontend build failed.'} } finally { Pop-Location }
    & dotnet tools/Shop.DemoPack/bin/Release/net7.0/Shop.DemoPack.dll src/Shop.Api $package
    if($LASTEXITCODE -ne 0){throw 'Catalog export failed; do not publish the incomplete directory.'}
    $runtime=Join-Path $package 'runtime'
    $build=Join-Path $repo 'src/Shop.Api/bin/Release/net7.0'
    # Whitelist runtime binaries. Never copy local secrets, source DBs,
    # static-web-assets manifests (pointing at source), or store-data directories.
    Get-ChildItem -LiteralPath $build -File | Where-Object {
        $_.Extension -eq '.dll' -or $_.Name -in @('Shop.Api.deps.json','Shop.Api.runtimeconfig.json')
    } | Copy-Item -Destination $runtime
    Copy-Item -LiteralPath (Join-Path $build 'runtimes') -Destination $runtime -Recurse
    Get-ChildItem -LiteralPath (Join-Path $repo 'client/dist/client/browser') |
        Copy-Item -Destination (Join-Path $runtime 'wwwroot') -Recurse
    $settingsPath=Join-Path $runtime 'appsettings.json'
    $settings=Get-Content -LiteralPath $settingsPath -Raw|ConvertFrom-Json
    $settings.Platform.DefaultStoreHost=$HostName.ToLowerInvariant()
    $settings|ConvertTo-Json -Depth 12|Set-Content -LiteralPath $settingsPath -Encoding utf8
    @'
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <location path="." inheritInChildApplications="false">
    <system.webServer>
      <handlers><add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" /></handlers>
      <aspNetCore processPath="dotnet" arguments=".\Shop.Api.dll" stdoutLogEnabled="false" hostingModel="inprocess">
        <environmentVariables><environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" /></environmentVariables>
      </aspNetCore>
    </system.webServer>
  </location>
</configuration>
'@|Set-Content -LiteralPath (Join-Path $runtime 'web.config') -Encoding utf8
    # Only runtime is deployable. Credentials/report remain OUTSIDE the archive.
    Compress-Archive -Path (Join-Path $runtime '*') -DestinationPath (Join-Path $package 'makani-smarterasp.zip')
    $access=Join-Path $package 'access.private.json'
    $acl=[Security.AccessControl.FileSecurity]::new(); $acl.SetAccessRuleProtection($true,$false)
    foreach($identity in @([Security.Principal.WindowsIdentity]::GetCurrent().User,[Security.Principal.SecurityIdentifier]::new('S-1-5-18'))){
        $acl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($identity,'FullControl','Allow'))
    }
    Set-Acl -LiteralPath $access -AclObject $acl
    Write-Output "Demo package ready: $package"
    Write-Output "Configured hostname: $HostName (must match the hosting site before first startup)."
} finally { Pop-Location }
