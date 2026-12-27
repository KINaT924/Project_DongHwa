# Inspect one Windows Player session, including its shutdown. Do not edit the log.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Log,
    [ValidateSet('Direct3D12','Direct3D11')][string]$ExpectedApi='Direct3D12',
    [switch]$RequireInfoQueue
)
$ErrorActionPreference='Stop'
$lines=Get-Content -LiteralPath $Log -Encoding utf8
$devices=@($lines -match '^\s*Version:\s+Direct3D (11|12)\b')
if ($devices.Count -ne 1) { throw 'Expected a single Windows player session with its Direct3D version.' }
$api=$devices[0] -replace '^\s*Version:\s+Direct3D (11|12)\b.*$','Direct3D$1'
if ($api -ne $ExpectedApi) { throw "Expected $ExpectedApi, found $api." }
if (!($lines -match '^Input System module state changed to: Shutdown\.$')) {
    throw 'Missing shutdown. Close the game normally and check the complete log.'
}
$fatalPatterns=@(
    'GarbageCollector disposing of (ComputeBuffer|GraphicsBuffer)',
    'D3D12 validation error|Unrecoverable D3D12 device error|d3d12: .*present failed',
    'DXGI_ERROR_(DEVICE_(REMOVED|HUNG|RESET)|DRIVER_INTERNAL_ERROR|INVALID_CALL)',
    "Couldn't activate D3D12 debug layer",
    '\w+Exception:|Fatal error|RUN5 FAIL'
)
$errors=@($lines -match ($fatalPatterns -join '|'))
$queue=@($lines -match '^d3d12: failed to query info queue interface')
$uploads=@($lines -match '^d3d12: upload buffer was too small')
[PSCustomObject]@{
    Api=$api
    InfoQueueWarnings=$queue.Count
    UploadBufferWarnings=$uploads.Count
    MatchedErrors=$errors.Count
    Log=(Resolve-Path -LiteralPath $Log).Path
}
foreach ($line in $queue+$uploads) { Write-Warning $line }
if ($errors.Count) { throw ($errors -join [Environment]::NewLine) }
if ($queue.Count -and ($RequireInfoQueue -or $api -ne 'Direct3D12' -or
    ($queue -notmatch '^d3d12: failed to query info queue interface \(0x80004002\)\.$'))) {
    throw 'Direct3D diagnostic queue unavailable. Check the SDK layers and launch flags.'
}
if ($RequireInfoQueue -and $api -ne 'Direct3D12') { throw 'The diagnostic queue check requires Direct3D 12.' }
