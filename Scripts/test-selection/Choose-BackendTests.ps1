# Decides which backend tests a change runs. In doubt it runs more tests, never fewer.
# test-choose-backend-tests.ps1 describes the answer and holds one case per rule.
function Choose-BackendTests([string[]] $ChangedFiles, [hashtable] $TestSources, [string] $BackendPattern) {
    $project = 'Lighthouse.Backend/Lighthouse.Backend.Tests'
    # A namespace, or an outermost type: it stands at most four spaces in.
    $declaration = [regex]::new(
        '^namespace\s+(?<namespace>[\w.]+)|' +
        '(?<attributes>(?:^ {0,4}\[.*\n)*)^ {0,4}(?<modifiers>(?:[a-z]+ )*)(?:class|record|struct|interface|enum) (?<name>\w+)[^:{;]*(?::(?<bases>[^{;]*))?',
        'Multiline, Compiled')

    $code = @{}
    $types = foreach ($path in $TestSources.Keys) {
        $code[$path] = $TestSources[$path] -replace '(?m)^[ \t]*//.*\n'
        $namespace = ''
        $found = $declaration.Matches($code[$path])
        for ($i = 0; $i -lt $found.Count; $i++) {
            $groups = $found[$i].Groups
            if ($groups['namespace'].Success) {
                $namespace = $groups['namespace'].Value
                continue
            }
            $end = if ($i + 1 -lt $found.Count) { $found[$i + 1].Index } else { $code[$path].Length }
            [pscustomobject] @{
                Path       = $path
                Namespace  = $namespace
                Name       = $groups['name'].Value
                IsAbstract = $groups['modifiers'].Value -cmatch 'abstract'
                Bases      = [regex]::Matches($groups['bases'].Value, '\w+').Value
                Categories = [regex]::Matches($groups['attributes'].Value, 'Category\("((?:Jira|Linear|Ado|ServiceNow|Github)?Integration)"').ForEach({ $_.Groups[1].Value })
                HasTests   = $code[$path].Substring($found[$i].Index, $end - $found[$i].Index) -cmatch '\[(Test(Case|Fixture)?(Source)?|Theory)\b'
            }
        }
    }
    $typesByPath = $types | Group-Object Path -AsHashTable
    $typesByName = $types | Group-Object Name -AsHashTable -CaseSensitive

    # A class has the tests and the categories of its other parts and of its base classes too.
    function Get-TestClasses([string[]] $paths) {
        foreach ($type in $paths | ForEach-Object { $typesByPath[$_] } | Where-Object { $_ -and -not $_.IsAbstract }) {
            $names = @($type.Name)
            for ($i = 0; $i -lt $names.Count; $i++) {
                $names += $typesByName[$names[$i]].Bases | Where-Object { $_ -and $_ -cnotin $names } | Select-Object -Unique
            }
            $family = $names | ForEach-Object { $typesByName[$_] }
            $categories = @($family.Categories | Where-Object { $_ })
            if ($family.HasTests -contains $true) {
                [pscustomobject] @{ Class = "$($type.Namespace).$($type.Name)"; IsFast = -not $categories; Live = [bool] ($categories -ne 'Integration') }
            }
        }
    }

    # The files that name a type of the changed file, the files that name a type of those, and so on. The architecture
    # rules list many classes by name without using them.
    function Get-Users([string] $path) {
        $rest = @($TestSources.Keys) -ne $path
        if (-not $path.StartsWith("$project/Architecture/")) { $rest = $rest -notlike "$project/Architecture/*" }
        $names = $typesByPath[$path].Name
        while ($names) {
            $anyName = "\b($($names -join '|'))\b"
            $found, $rest = $rest.Where({ $code[$_] -cmatch $anyName }, 'Split')
            $found
            $names = $found | ForEach-Object { $typesByPath[$_].Name }
        }
    }

    $terms = @()
    $notRun = @()
    $reasons = foreach ($path in $ChangedFiles) {
        $kind = if ($path -notlike "$project/*.cs") {
            if ($path -like 'Lighthouse.Backend/*.cs') { 'ProductionCode' }
            elseif ($path -like 'Lighthouse.Backend/*' -or $path -cmatch $BackendPattern) { 'BackendFile' }
            elseif ($path -match '^(docs|Lighthouse\.Frontend|Lighthouse\.EndToEndTests)/|\.md$') { 'NotBackend' }
            else { 'Unknown' }
        }
        elseif (-not $TestSources.ContainsKey($path)) { 'Deleted' }
        else {
            $folder = $path -replace '/[^/]+$'
            $changed = @(Get-TestClasses $path)
            # Who calls an extension method does not name its class.
            $isShared = $path -match "^$project/(TestHelpers|TestDoubles|Factories|PlacementFixtures)/" -or
                ($folder -eq $project -and -not $changed) -or
                $code[$path] -cmatch '\bstatic [^"{;=]*\(\s*this\s|(?m)^\s*extension\s*[(<]'
            $users = @(if (-not $isShared) { Get-Users $path })

            if ($isShared) { 'SharedHelper' }
            elseif ($users | Where-Object { $folder -eq $project -or -not $_.StartsWith("$folder/") }) { 'UsedElsewhere' }
            elseif ($users) {
                $fastInFolder = @(Get-TestClasses ($code.Keys | Where-Object { $_.StartsWith("$folder/") })).Where({ $_.IsFast })
                if ($fastInFolder) {
                    'UsedInFolder'
                    # One term for the namespace of the folder. A class with another namespace gets its own.
                    $dotted = [regex]::Escape($folder.Substring($project.Length).Replace('/', '.'))
                    $terms += $fastInFolder.Class -creplace "^(.*?$dotted\.).*", '$1'
                }
                else {
                    'OutsideFastSet'
                    $changed = @(Get-TestClasses (@($path) + $users))
                }
            }
            elseif ($changed.IsFast -contains $true) {
                'TestClass'
                $terms += $changed.Where({ $_.IsFast }).Class
            }
            elseif ($changed) { 'OutsideFastSet' }
            else { 'SharedHelper' }
            $notRun += $changed.Where({ -not $_.IsFast })
        }
        [pscustomobject] @{ Path = $path; Kind = $kind }
    }

    $terms = @($terms | Sort-Object -Unique | ForEach-Object { "FullyQualifiedName~$_" })
    $runs = if ($terms.Count -gt 100 -or $reasons.Kind -match '^(ProductionCode|BackendFile|Unknown|SharedHelper|UsedElsewhere)$') { 'FastSet' }
    elseif ($terms) { 'Chosen' }
    else { 'Nothing' }

    [pscustomobject] @{
        Runs    = $runs
        Terms   = @(if ($runs -eq 'Chosen') { $terms })
        Reasons = @($reasons)
        NotRun  = @($notRun | Sort-Object Class -Unique | Select-Object Class, Live)
    }
}
