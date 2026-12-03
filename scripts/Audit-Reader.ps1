$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$license = Get-FileHash (Join-Path $root 'licenses/FMSuperScout-MIT.txt') -Algorithm SHA256
if ($license.Hash -ne '5803B173915718F893182B31000272B936CBF7EC3178DBCCE2F36FF34CAAFB5E') {
    throw 'O aviso e a licença MIT devem corresponder à revisão de origem.'
}

$sources = Get-ChildItem (Join-Path $root 'src') -Recurse -Filter '*.cs' |
    Where-Object { $_.FullName -notmatch '[/\\](bin|obj)[/\\]' }
$imports = foreach ($source in $sources) {
    $text = Get-Content $source.FullName -Raw
    if ($text -match '\b(LibraryImport|EntryPoint|NativeLibrary|GetProcAddress|WriteProcessMemory|ReadProcessMemoryEx|VirtualProtectEx|VirtualAllocEx|CreateRemoteThread|PssCaptureSnapshot|AdjustTokenPrivileges|SeDebugPrivilege|PROCESS_ALL_ACCESS)\b') {
        throw "Caminho nativo inesperado em $($source.Name)."
    }
    foreach ($match in [regex]::Matches($text, '\[DllImport\(')) {
        if ($source.Name -ne 'WindowsMemory.cs') {
            throw "Importação fora do transporte Windows em $($source.Name)."
        }
    }
    [regex]::Matches($text, '\bextern\s+(?:unsafe\s+)?\w+\s+(\w+)\(') |
        ForEach-Object { $_.Groups[1].Value }
}

$expected = 'GetProcessTimes', 'OpenProcess', 'ReadProcessMemory', 'VirtualQueryEx'
if ((@($imports | Sort-Object) -join ',') -ne ($expected -join ',')) {
    throw 'O conjunto de chamadas nativas diverge da lista auditada.'
}

$transport = Get-Content (Join-Path $root 'src/FmTacticalAssistant.Reader/WindowsMemory.cs') -Raw
if ($transport -notmatch 'ProcessVmRead\s*=\s*0x0010;' -or
    $transport -notmatch 'ProcessQueryInformation\s*=\s*0x0400;' -or
    $transport -notmatch 'OpenProcess\(ProcessVmRead \| ProcessQueryInformation, false, process\.Id\)' -or
    [regex]::Matches($transport, '\bOpenProcess\(').Count -ne 2) {
    throw 'Permissões de acesso ao processo diferentes das permissões auditadas.'
}
$manifest = Get-Content (Join-Path $root 'src/FmTacticalAssistant.Desktop/app.manifest') -Raw
if ($manifest -notmatch 'requestedExecutionLevel level="asInvoker" uiAccess="false"') {
    throw 'A aplicação deve executar com os privilégios do utilizador.'
}
Write-Output 'Licença MIT, manifesto e chamadas nativas verificados.'
