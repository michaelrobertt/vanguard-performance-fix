# Teste de ponta a ponta. Exige administrador e uma máquina SEM o Riot Vanguard (ex.: GitHub Actions).
# Usa um vgc.exe falso para conferir a tarefa agendada real, rodando como SYSTEM.
param([Parameter(Mandatory)][string]$Exe, [Parameter(Mandatory)][string]$ExeTestes)
$ErrorActionPreference = 'Stop'
if (Get-Service vgc -ErrorAction SilentlyContinue) { throw 'O Vanguard está instalado; este teste não deve rodar aqui.' }

$pasta = Join-Path ([IO.Path]::GetTempPath()) ("vpf-int-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $pasta | Out-Null
$falso = Join-Path $pasta 'vgc.exe'
Copy-Item $ExeTestes $falso
$instalacao = Join-Path $env:ProgramFiles 'VanguardPerformanceFix'

function Invoke-App([string[]]$Argumentos) {
    $p = Start-Process $Exe -ArgumentList $Argumentos -PassThru -Wait
    if ($p.ExitCode -ne 0) { Get-Content "$instalacao\monitor.log" -ErrorAction SilentlyContinue; throw "$Argumentos saiu com $($p.ExitCode)" }
}
function Wait-Valores($Processo, [long]$Afinidade, [string]$Prioridade) {
    foreach ($i in 1..40) {
        $Processo.Refresh()
        if ($Processo.ProcessorAffinity.ToInt64() -eq $Afinidade -and "$($Processo.PriorityClass)" -eq $Prioridade) { Write-Host "ok     0x$($Afinidade.ToString('X')) $Prioridade"; return }
        Start-Sleep -Milliseconds 250
    }
    Get-Content "$instalacao\monitor.log" -ErrorAction SilentlyContinue
    throw "Esperado $Afinidade/$Prioridade, obtido $($Processo.ProcessorAffinity)/$($Processo.PriorityClass)"
}

$alvo = $null
try {
    Invoke-App '--instalar', 'Forte'
    if ((Get-ScheduledTask VanguardPerformanceFix).Principal.UserId -notin 'SYSTEM', 'S-1-5-18') { throw 'A tarefa não roda como SYSTEM.' }

    # O processo começa depois do monitor.
    $alvo = Start-Process $falso "--alvo" -PassThru -WindowStyle Hidden
    Wait-Valores $alvo 1 "Normal"
    $alvo.Kill(); $alvo.WaitForExit()
    Invoke-App "--desinstalar"

    # Prioridade original conhecida, a mesma classe do vgc.exe real, para conferir a restauração.
    $alvo = Start-Process $falso "--alvo" -PassThru -WindowStyle Hidden
    $original = $alvo.ProcessorAffinity.ToInt64()
    if ($original -eq 1) { throw "A máquina precisa de mais de um processador." }
    $alvo.PriorityClass = "AboveNormal"
    Invoke-App "--instalar", "MegaForte"; Wait-Valores $alvo 1 "BelowNormal"
    Invoke-App "--instalar", "Forte";     Wait-Valores $alvo 1 "Normal"
    Invoke-App "--instalar", "Padrao";    Wait-Valores $alvo 1 "AboveNormal"

    $monitor = Get-Process VanguardPerformanceFix
    $antes = $monitor.TotalProcessorTime; Start-Sleep 15; $monitor.Refresh()
    $uso = ($monitor.TotalProcessorTime - $antes).TotalMilliseconds / 15000 * 100
    Write-Host ("ok     monitor: {0:N3}% de um núcleo, {1:N1} MB privados" -f $uso, ($monitor.PrivateMemorySize64 / 1MB))
    if ($uso -gt 2) { throw 'O monitor consome CPU demais.' }

    Invoke-App '--desinstalar'; Wait-Valores $alvo $original "AboveNormal"
    if (Get-ScheduledTask VanguardPerformanceFix -ErrorAction SilentlyContinue) { throw 'A tarefa não foi removida.' }
    if (Test-Path $instalacao) { throw 'A pasta não foi removida.' }
    Write-Host 'ok     desinstalação limpa'
}
finally {
    if ($alvo -and -not $alvo.HasExited) { $alvo.Kill(); $alvo.WaitForExit() }
    Remove-Item $pasta -Recurse -Force
}
