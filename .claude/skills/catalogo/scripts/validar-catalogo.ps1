# Validates the catalogue, or prints one team or player with -Id. ASCII only: PowerShell 5.1 misreads UTF-8 without BOM.
param([string]$Path, [string]$Id)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')).Path
$assets = Join-Path $root 'Assets\RollerDerby'
if (-not $Path) { $Path = Join-Path $assets 'Resources\RollerDerbyDatabase.json' }
$db = [IO.File]::ReadAllText((Resolve-Path $Path).Path) | ConvertFrom-Json

if ($Id) {
    $team = $db.teams | Where-Object { $_.id -ceq $Id }
    $player = $db.players | Where-Object { $_.id -ceq $Id }
    if ($team) {
        $team | Format-List
        $db.players | Where-Object { $_.teamId -ceq $Id } | Sort-Object rosterOrder |
            Format-Table id, displayName, preferredRole, archetype, rosterOrder,
                @{ n = 'vel'; e = { $_.stats.maxForwardSpeed } }, @{ n = 'fue'; e = { $_.stats.strength } },
                @{ n = 'agi'; e = { $_.stats.depthSpeed } }, @{ n = 'res'; e = { $_.stats.maxStamina } },
                @{ n = 'eq'; e = { $_.stats.balance } } -AutoSize | Out-String -Width 160
    }
    elseif ($player) { $player | ConvertTo-Json -Depth 5 }
    else { Write-Output "No existe el ID $Id"; exit 1 }
    exit 0
}

$errors = New-Object System.Collections.Generic.List[string]
$teamIds = New-Object System.Collections.Generic.HashSet[string]
$playerIds = New-Object System.Collections.Generic.HashSet[string]
$rosters = @{}

foreach ($t in $db.teams) {
    if (-not $t.id) { $errors.Add("Equipo sin id: $($t.name)"); continue }
    if (-not $teamIds.Add($t.id)) { $errors.Add("ID de equipo duplicado: $($t.id)") }
    foreach ($c in 'primaryColor', 'secondaryColor') {
        if ($t.$c -notmatch '^#[0-9A-Fa-f]{6}$') { $errors.Add("$($t.id): $c invalido '$($t.$c)'") }
    }
}

# Allowed stat names come from the SkaterStats class, so the check follows the code.
$source = [IO.File]::ReadAllText((Join-Path $assets 'Scripts\Core\RollerDerbyTypes.cs'))
$body = $source.Substring($source.IndexOf('class SkaterStats'))
$statNames = @([regex]::Matches($body, 'public (?:float|string) (\w+)\s*=') | ForEach-Object { $_.Groups[1].Value })

foreach ($p in $db.players) {
    if (-not $p.id) { $errors.Add("Jugadora sin id: $($p.displayName)"); continue }
    if (-not $playerIds.Add($p.id)) { $errors.Add("ID de jugadora duplicado: $($p.id)") }
    if (-not $p.teamId -or -not $teamIds.Contains($p.teamId)) { $errors.Add("$($p.id): teamId inexistente '$($p.teamId)'"); continue }
    if ($p.preferredRole -notin 'Jammer', 'Blocker', 'Pivot') { $errors.Add("$($p.id): rol invalido '$($p.preferredRole)'") }
    if (-not $p.stats) { $errors.Add("$($p.id): sin stats") }
    else {
        foreach ($s in $p.stats.PSObject.Properties) {
            if ($s.Name -cnotin $statNames) { $errors.Add("$($p.id): stat desconocida '$($s.Name)'") }
            elseif ($s.Name -ne 'profileName' -and $s.Value -lt 0) { $errors.Add("$($p.id): $($s.Name) negativa") }
        }
    }
    if (-not $rosters.ContainsKey($p.teamId)) { $rosters[$p.teamId] = New-Object System.Collections.ArrayList }
    [void]$rosters[$p.teamId].Add($p)
}

if (-not $teamIds.Contains($db.homeTeamId)) { $errors.Add("homeTeamId inexistente: $($db.homeTeamId)") }
$expected = 'Jammer', 'Blocker', 'Blocker', 'Blocker', 'Pivot'
foreach ($id in $teamIds) {
    if ($id -ceq $db.homeTeamId) { continue }
    $roster = @($rosters[$id] | Where-Object { $_ } | Sort-Object rosterOrder)
    if ($roster.Count -ne 5) { $errors.Add("${id}: tiene $($roster.Count) jugadoras, se esperan 5"); continue }
    for ($i = 0; $i -lt 5; $i++) {
        if ($roster[$i].rosterOrder -ne $i) { $errors.Add("${id}: falta rosterOrder $i"); break }
        if ($roster[$i].preferredRole -ne $expected[$i]) { $errors.Add("$($roster[$i].id): rosterOrder $i debe ser $($expected[$i])") }
    }
}
foreach ($n in 1..15) {
    $own = 'OWN{0:000}' -f $n
    if (-not $playerIds.Contains($own)) { $errors.Add("Falta la jugadora propia $own") }
}

Write-Output "Equipos: $($db.teams.Count)  Jugadoras: $($db.players.Count)  Errores: $($errors.Count)"
$errors | Select-Object -First 50
if ($errors.Count -gt 0) { exit 1 }
