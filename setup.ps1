#requires -Version 5.1
[CmdletBinding()]
param(
    [switch]$CheckOnly,
    [switch]$SkipLaunch
)

$ErrorActionPreference = 'Stop'

function Invoke-DotNet {
    param([string[]]$Arguments)
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed. See the output above."
    }
}

Push-Location $PSScriptRoot
try {
    Write-Host 'Checking prerequisites...'
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        throw 'Install the .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0, reopen PowerShell, and rerun .\setup.ps1.'
    }
    $installedSdks = @(& dotnet --list-sdks)
    if ($LASTEXITCODE -ne 0 -or -not ($installedSdks -match '^10\.0\.')) {
        throw 'The .NET 10 SDK is required. Install it from https://dotnet.microsoft.com/download/dotnet/10.0 and rerun .\setup.ps1.'
    }

    $installedRuntimes = @(& dotnet --list-runtimes)
    if ($LASTEXITCODE -ne 0) { throw 'Could not list installed .NET runtimes.' }
    foreach ($framework in @('Microsoft.NETCore.App', 'Microsoft.AspNetCore.App')) {
        $runtimePattern = '^' + [regex]::Escape($framework) + ' (10\.0\.\d+) '
        $patchedRuntime = @($installedRuntimes | ForEach-Object {
            if ($_ -match $runtimePattern -and [version]$Matches[1] -ge [version]'10.0.16') { $_ }
        })
        if ($patchedRuntime.Count -eq 0) {
            throw "$framework 10.0.16 or later in the 10.0 series is required for the security fix. Install the latest .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0 and rerun .\setup.ps1."
        }
    }

    $localDbCommand = Get-Command SqlLocalDB.exe -ErrorAction SilentlyContinue
    $localDbPath = if ($localDbCommand) { $localDbCommand.Source } else { $null }
    if (-not $localDbPath) {
        # Some installations do not add LocalDB to PATH.
        $sqlServerRoot = Join-Path $env:ProgramFiles 'Microsoft SQL Server'
        $localDbPath = Get-ChildItem -Path "$sqlServerRoot\*\Tools\Binn\SqlLocalDB.exe" -ErrorAction SilentlyContinue |
            Sort-Object { [int]$_.Directory.Parent.Parent.Name } -Descending |
            Select-Object -First 1 -ExpandProperty FullName
    }
    if (-not $localDbPath) {
        throw 'Install SQL Server Express LocalDB (Download Media > LocalDB) from https://www.microsoft.com/en-us/download/details.aspx?id=108836, reopen PowerShell, and rerun .\setup.ps1.'
    }
    & $localDbPath versions
    if ($LASTEXITCODE -ne 0) { throw 'LocalDB could not list its installed versions. Repair the LocalDB installation.' }

    Write-Host 'Prerequisites found: .NET 10 SDK and SQL Server LocalDB.'
    if ($CheckOnly) { return }

    Write-Host 'Restoring project packages and the project-local EF tool...'
    Invoke-DotNet -Arguments @('restore', 'IskoRent.csproj')
    Invoke-DotNet -Arguments @('tool', 'restore')

    Write-Host 'Preparing the local database instance...'
    # The automatic instance can be listed even before it has been created.
    # Capture its expected "not created" error on a fresh installation.
    $ErrorActionPreference = 'Continue'
    try {
        $instanceInfo = @(& $localDbPath info MSSQLLocalDB 2>&1)
        $instanceExists = $LASTEXITCODE -eq 0
    } finally {
        $ErrorActionPreference = 'Stop'
    }
    if ($instanceExists) {
        & $localDbPath start MSSQLLocalDB
    } else {
        & $localDbPath create MSSQLLocalDB -s
    }
    if ($LASTEXITCODE -ne 0) { throw 'Could not create/start MSSQLLocalDB. See the LocalDB error above.' }

    # Read only the bootstrap settings; never print the secrets file or password.
    [xml]$projectXml = Get-Content -LiteralPath 'IskoRent.csproj' -Raw
    $secretsId = [string]$projectXml.Project.PropertyGroup.UserSecretsId
    $secretsPath = Join-Path $env:APPDATA "Microsoft\UserSecrets\$secretsId\secrets.json"
    $savedSecrets = if (Test-Path -LiteralPath $secretsPath) {
        Get-Content -LiteralPath $secretsPath -Raw | ConvertFrom-Json
    } else { $null }
    $savedEmail = [string]$savedSecrets.'AdminBootstrap:Email'
    $savedName = [string]$savedSecrets.'AdminBootstrap:FullName'
    $savedPassword = [string]$savedSecrets.'AdminBootstrap:Password'

    if ($savedEmail -and $savedName -and $savedPassword) {
        $adminEmail = $savedEmail
        Write-Host "Reusing initial admin settings for $adminEmail."
    } else {
        Write-Host 'Configure an initial admin. Use a separate email from any student account.'
        Write-Host 'This creates a missing admin; it does not reset an existing account password.'
        do {
            $adminEmail = (Read-Host 'Admin email (Enter for admin@iskorent.local)').Trim()
            if (-not $adminEmail) { $adminEmail = 'admin@iskorent.local' }
            $validEmail = $adminEmail -match '^[^\s@]+@[^\s@]+\.[^\s@]+$'
            if (-not $validEmail) { Write-Host 'Enter an email such as admin@iskorent.local.' }
        } until ($validEmail)
        $adminName = (Read-Host 'Admin full name (Enter for Local Administrator)').Trim()
        if (-not $adminName) { $adminName = 'Local Administrator' }

        do {
            $securePassword = Read-Host 'Admin password (8+ characters, uppercase, lowercase, number)' -AsSecureString
            $passwordPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
            try {
                $adminPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($passwordPointer)
            } finally {
                [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($passwordPointer)
                $securePassword.Dispose()
            }
            $validPassword = $adminPassword.Length -ge 8 -and
                $adminPassword -cmatch '[A-Z]' -and $adminPassword -cmatch '[a-z]' -and $adminPassword -match '[0-9]'
            if (-not $validPassword) { Write-Host 'Password must contain at least 8 characters, uppercase, lowercase, and a number.' }
        } until ($validPassword)

        # Pass JSON via stdin so the password is not a command-line argument.
        $previousOutputEncoding = $OutputEncoding
        try {
            # Windows PowerShell 5.1 otherwise replaces non-ASCII characters.
            $OutputEncoding = [Text.UTF8Encoding]::new($false)
            @{
                'AdminBootstrap:Email' = $adminEmail
                'AdminBootstrap:FullName' = $adminName
                'AdminBootstrap:Password' = $adminPassword
            } | ConvertTo-Json | & dotnet user-secrets set --project IskoRent.csproj
            if ($LASTEXITCODE -ne 0) { throw 'Could not save the initial admin settings.' }
        } finally {
            $OutputEncoding = $previousOutputEncoding
            $adminPassword = $null
        }
    }
    $savedPassword = $null
    $savedSecrets = $null

    Write-Host 'Applying database migrations...'
    # Use the manifest-pinned EF tool directly. Set the environment on the
    # child process instead of forwarding app arguments through tool run.
    $previousDotNetEnvironment = $env:DOTNET_ENVIRONMENT
    $previousAspNetCoreEnvironment = $env:ASPNETCORE_ENVIRONMENT
    try {
        $env:DOTNET_ENVIRONMENT = 'Development'
        $env:ASPNETCORE_ENVIRONMENT = 'Development'
        Invoke-DotNet -Arguments @('ef', 'database', 'update', '--project', 'IskoRent.csproj')
    } finally {
        $env:DOTNET_ENVIRONMENT = $previousDotNetEnvironment
        $env:ASPNETCORE_ENVIRONMENT = $previousAspNetCoreEnvironment
    }

    Write-Host 'Preparing HTTPS (Windows may ask you to trust the development certificate)...'
    Invoke-DotNet -Arguments @('dev-certs', 'https', '--trust')

    Write-Host "Admin email: $adminEmail"
    Write-Host 'Use the password originally chosen for this account; rerunning setup does not reset it.'
    if ($SkipLaunch) {
        Write-Host 'Setup complete. Start the app with: dotnet run --launch-profile https'
        return
    }

    Write-Host 'Starting IskoRent. Open https://localhost:7247/Account/Login after the server starts.'
    Write-Host 'Press Ctrl+C to stop the server.'
    Invoke-DotNet -Arguments @('run', '--project', 'IskoRent.csproj', '--launch-profile', 'https')
} catch {
    Write-Host "Setup failed: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
} finally {
    Pop-Location
}
