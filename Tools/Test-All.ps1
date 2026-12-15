$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$failures = New-Object System.Collections.Generic.List[string]

if (-not (Test-Path (Join-Path $root '1.7\Assemblies\ResearchUnified.dll'))) { $failures.Add('1.7\Assemblies\ResearchUnified.dll is missing') }
# Core itself must not ship
$addOn = Join-Path $root '1.7\Mods\UIRethemedCore\Assemblies'
if (-not (Test-Path (Join-Path $addOn 'ResearchUnifiedUIRethemed.dll'))) { $failures.Add('The UI Rethemed add-on assembly is missing') }
if (Test-Path (Join-Path $addOn 'UIRethemedCore.dll')) { $failures.Add('The add-on ships UIRethemedCore.dll') }
[xml]$about = [IO.File]::ReadAllText((Join-Path $root 'About\About.xml'))
$versions = @($about.ModMetaData.supportedVersions.li)
if ($versions.Count -ne 1 -or $versions[0] -ne '1.7') { $failures.Add("About.xml supportedVersions should list only 1.7, not $($versions -join ', ')") }
$incompatible = @($about.ModMetaData.incompatibleWith.li)
foreach ($id in 'cruesoe.research.total', 'cruesoe.research.inflation') { if ($incompatible -notcontains $id) { $failures.Add("About.xml incompatibleWith does not list $id") } }
if (@($about.ModMetaData.loadAfter.li) -notcontains 'LazyFridayStudio.UIRethemed.Core') { $failures.Add('About.xml loadAfter does not list UI Rethemed - Core') }

# Twelve rising costs, three tiers of four symbols
[xml]$levelsXml = [IO.File]::ReadAllText((Join-Path $root 'Common\Defs\ResearchLevelsDefs\Cruesoe_ResearchLevels.xml'))
$table = @($levelsXml.Defs.'ResearchUnified.ResearchLevelsDef')
if ($table.Count -ne 1 -or $table[0].defName -ne 'Cruesoe_ResearchLevels') { $failures.Add('Expected one ResearchLevelsDef named Cruesoe_ResearchLevels') }
$costs = @($table[0].costs.li | ForEach-Object { [double]$_ })
if ($costs.Count -ne 12) { $failures.Add("The level table has $($costs.Count) levels, not 12") }
for ($i = 0; $i -lt $costs.Count; $i++) { if ($costs[$i] -le 0 -or ($i -gt 0 -and $costs[$i] -le $costs[$i - 1])) { $failures.Add("Level costs don't rise: $($costs -join ', ')"); break } }
$eras = 'Undefined', 'Animal', 'Neolithic', 'Medieval', 'Industrial', 'Spacer', 'Ultra', 'Archotech'
if ($table[0].referenceTechLevel -notin $eras) { $failures.Add("Unknown reference tech level $($table[0].referenceTechLevel)") }
foreach ($e in @($table[0].excludedTechLevels.li)) { if ($e -notin $eras) { $failures.Add("Unknown excluded tech level $e") } }

# Levels come from costs at startup, never from XML
foreach ($file in Get-ChildItem (Join-Path $root 'Common') -Recurse -Filter '*.xml') {
    if ([IO.File]::ReadAllText($file.FullName).Contains('ResearchUnified.ResearchLevelExtension')) { $failures.Add("$($file.Name) sets a research level") }
}

# A file at the same path in two load folders replaces the other
[xml]$loadFolders = [IO.File]::ReadAllText((Join-Path $root 'LoadFolders.xml'))
$owner = @{}
foreach ($li in $loadFolders.SelectNodes('/loadFolders/v1.7/li')) {
    $folder = Join-Path $root ($li.InnerText.Trim().TrimStart('/'))
    if (-not (Test-Path $folder)) { continue }
    foreach ($file in Get-ChildItem $folder -Recurse -File -Include '*.xml' | Where-Object { $_.FullName.Substring($folder.Length) -match '^\\(Defs|Patches)\\' }) {
        $rel = $file.FullName.Substring($folder.Length).ToLowerInvariant()
        if ($owner.ContainsKey($rel) -and $owner[$rel] -ne $li.InnerText) { $failures.Add("$rel is in both $($owner[$rel]) and $($li.InnerText)") }
        $owner[$rel] = $li.InnerText
    }
}

# Translation keys use the mod's prefix
[xml]$keys = [IO.File]::ReadAllText((Join-Path $root 'Languages\English\Keyed\ResearchUnified.xml'))
foreach ($k in $keys.LanguageData.ChildNodes) { if ($k.NodeType -eq 'Element' -and -not $k.get_Name().StartsWith('ResearchUnified_')) { $failures.Add("Translation key $($k.get_Name()) lacks the ResearchUnified_ prefix") } }

if ($failures.Count) { $failures | ForEach-Object { Write-Host "FAIL: $_" }; throw "$($failures.Count) check(s) failed" }
"Test-All: $($costs.Count) levels, all checks passed"
