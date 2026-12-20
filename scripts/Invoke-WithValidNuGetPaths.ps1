function Invoke-WithValidNuGetPaths {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)]
        [scriptblock]$Action
    )

    $singlePathVariables = @(
        'NUGET_PACKAGES',
        'NUGET_HTTP_CACHE_PATH',
        'NUGET_SCRATCH',
        'NUGET_PLUGINS_CACHE_PATH',
        'NugetMachineInstallRoot'
    )
    $pathListVariables = @(
        'NUGET_PLUGIN_PATHS',
        'NUGET_CREDENTIALPROVIDERS_PATH'
    )
    $originalValues = @{}

    foreach ($name in $singlePathVariables + $pathListVariables) {
        $value = [Environment]::GetEnvironmentVariable($name, 'Process')
        if ([string]::IsNullOrWhiteSpace($value)) {
            continue
        }
        $originalValues[$name] = $value

        if ($name -in $pathListVariables) {
            $available = @($value -split ';' | Where-Object {
                -not [string]::IsNullOrWhiteSpace($_) -and (Test-Path -LiteralPath $_)
            })
            $replacement = if ($available.Count -gt 0) { $available -join ';' } else { $null }
            if ($replacement -cne $value) {
                [Environment]::SetEnvironmentVariable($name, $replacement, 'Process')
            }
        }
        elseif (-not (Test-Path -LiteralPath $value)) {
            [Environment]::SetEnvironmentVariable($name, $null, 'Process')
        }
    }

    try {
        & $Action
    }
    finally {
        foreach ($name in $originalValues.Keys) {
            [Environment]::SetEnvironmentVariable($name, $originalValues[$name], 'Process')
        }
    }
}
