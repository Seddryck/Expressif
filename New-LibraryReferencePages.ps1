#requires -Version 7.0
#requires -PSEdition Core

[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet("Function", "Predicate")]
    [string] $Kind,

    [Parameter()]
    [string] $DataPath,

    [Parameter()]
    [string] $TemplatePath = "docs/_templates/library-reference.md.sbn",

    [Parameter()]
    [string] $CategoryTemplatePath = "docs/_templates/library-category.md.sbn",

    [Parameter()]
    [string] $SchemaPath = "docs/_data/catalog.schema.json",

    [Parameter()]
    [string] $DestinationRoot = "docs",

    [Parameter()]
    [string[]] $Scope
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$generationStopwatch = [System.Diagnostics.Stopwatch]::StartNew()

function Resolve-ProjectPath {
    param(
        [Parameter(Mandatory)]
        [string] $Path
    )

    if ([System.IO.Path]::IsPathRooted($Path)) {
        return [System.IO.Path]::GetFullPath($Path)
    }

    return [System.IO.Path]::GetFullPath(
        [System.IO.Path]::Combine($PSScriptRoot, $Path)
    )
}

function Assert-RequiredProperty {
    param(
        [Parameter(Mandatory)]
        [object] $InputObject,

        [Parameter(Mandatory)]
        [string] $PropertyName,

        [Parameter(Mandatory)]
        [string] $MemberName
    )

    $property = $InputObject.PSObject.Properties[$PropertyName]

    if ($null -eq $property) {
        throw "Library member '$MemberName' is missing '$PropertyName'."
    }

    if (
        $property.Value -is [string] -and
        [string]::IsNullOrWhiteSpace($property.Value)
    ) {
        throw "Library member '$MemberName' has an empty '$PropertyName'."
    }
}

function ConvertTo-Slug {
    param(
        [Parameter(Mandatory)]
        [string] $Value
    )

    return $Value.Trim().ToLowerInvariant() -replace '[^a-z0-9]+', '-'
}

function Join-NaturalLanguageList {
    param(
        [Parameter(Mandatory)]
        [string[]] $Values
    )

    if ($Values.Count -eq 1) {
        return $Values[0]
    }

    if ($Values.Count -eq 2) {
        return "$($Values[0]) or $($Values[1])"
    }

    return "$($Values[0..($Values.Count - 2)] -join ', '), or $($Values[-1])"
}

$semanticsDefinitions = @{
    Cardinality = @{
        "preserved"      = "The output contains the same number of elements as the visited input."
        "non-increasing" = "The output contains no more elements than the visited input."
        "collapsed"      = "The visited collection produces one result."
        "expanded"       = "One visited input can produce multiple output elements."
        "partitioned"    = "Visited inputs are reorganized into groups or partitions."
        "unknown"        = "Cardinality is structurally relevant but cannot be declared more precisely."
    }
    Dependency = @{
        "per-element" = "An output element depends only on its corresponding visited input element."
        "prefix"      = "An output at a position depends on the visited prefix ending at that position."
        "whole-input" = "An output depends on the complete visited input."
        "partition"   = "An output depends on the elements belonging to the same partition or key."
        "unknown"     = "Dependency is structurally relevant but cannot be declared more precisely."
    }
    Ordering = @{
        "preserved"      = "Relative source order is retained."
        "reordered"      = "The operator deliberately changes relative order."
        "unordered"      = "Output order is not part of the semantic contract."
        "not-applicable" = "The result has no element ordering to describe."
        "unknown"        = "Ordering is structurally relevant but cannot be declared more precisely."
    }
}

$kindName = $Kind.ToLowerInvariant()
$kindPlural = "$kindName`s"
$kindPluralTitle = (Get-Culture).TextInfo.ToTitleCase($kindPlural)

if ([string]::IsNullOrWhiteSpace($DataPath)) {
    $DataPath = "docs/_data/$kindName.json"
}

$resolvedDataPath = Resolve-ProjectPath $DataPath
$resolvedTemplatePath = Resolve-ProjectPath $TemplatePath
$resolvedCategoryTemplatePath = Resolve-ProjectPath $CategoryTemplatePath
$resolvedSchemaPath = Resolve-ProjectPath $SchemaPath
$resolvedDestinationRoot = Resolve-ProjectPath $DestinationRoot

if (-not (Test-Path -LiteralPath $resolvedDataPath -PathType Leaf)) {
    throw "Reference data file not found: $resolvedDataPath"
}

if (-not (Test-Path -LiteralPath $resolvedTemplatePath -PathType Leaf)) {
    throw "Scriban template not found: $resolvedTemplatePath"
}

if (-not (Test-Path -LiteralPath $resolvedCategoryTemplatePath -PathType Leaf)) {
    throw "Scriban category template not found: $resolvedCategoryTemplatePath"
}

$catalogJson = Get-Content -LiteralPath $resolvedDataPath -Raw
if (-not (Test-Path -LiteralPath $resolvedSchemaPath -PathType Leaf)) {
    throw "Catalog schema file not found: $resolvedSchemaPath"
}

if (-not ($catalogJson | Test-Json -SchemaFile $resolvedSchemaPath)) {
    throw "Catalog '$resolvedDataPath' does not conform to '$resolvedSchemaPath'."
}

$allMembers = $catalogJson | ConvertFrom-Json
$members = @($allMembers | Where-Object { $_.IsPublic -eq $true })
$selectedScopes = @()

if ($PSBoundParameters.ContainsKey("Scope") -and @($Scope).Count -gt 0) {
    $selectedScopes = @(
        $Scope |
            ForEach-Object { $_.Trim().ToLowerInvariant() } |
            Where-Object { -not [string]::IsNullOrWhiteSpace($_) } |
            Sort-Object -Unique
    )
    $members = @(
        $members | Where-Object {
            $memberScope = ([string] $_.Scope).ToLowerInvariant()
            $memberRootScope = ($memberScope -split '/')[0]
            $selectedScopes -contains $memberScope -or
                $selectedScopes -contains $memberRootScope
        }
    )
}

$members = @($members | Sort-Object Scope, Name)

if ($members.Count -eq 0) {
    Write-Host "No public $kindPlural matched the requested selection."
    exit 0
}

$collectionDestination = Join-Path $resolvedDestinationRoot $kindPlural
New-Item -ItemType Directory -Path $collectionDestination -Force | Out-Null

$scopePositions = @{}
$generatedPaths = [System.Collections.Generic.HashSet[string]]::new(
    [System.StringComparer]::OrdinalIgnoreCase
)

$allScopes = @(
    $members |
        ForEach-Object { ([string] $_.Scope).ToLowerInvariant() } |
        Sort-Object -Unique
)
$rootScopes = @(
    $allScopes |
        ForEach-Object { ($_ -split '/')[0] } |
        Sort-Object -Unique
)
$categoryScopes = @($allScopes | Where-Object { $_ -like '*/*' })
$categoryPositions = @{}

foreach ($categoryScope in @($rootScopes) + @($categoryScopes)) {
    $scopeSegments = @($categoryScope -split '/')
    $rootScopeName = $scopeSegments[0]
    $categoryName = $scopeSegments[-1]
    $rootScopeTitle = (Get-Culture).TextInfo.ToTitleCase($rootScopeName)
    $categoryTitle = (Get-Culture).TextInfo.ToTitleCase($categoryName)
    $isRootCategory = $scopeSegments.Count -eq 1

    if (-not $categoryPositions.ContainsKey($rootScopeName)) {
        $categoryPositions[$rootScopeName] = 0
    }

    if ($isRootCategory) {
        $categoryDestinationPath = Join-Path $collectionDestination "$rootScopeName-$kindPlural.md"
        $existingNavOrder = 0
        if (Test-Path -LiteralPath $categoryDestinationPath -PathType Leaf) {
            $navOrderMatch = Select-String -LiteralPath $categoryDestinationPath -Pattern '^nav_order:\s*(\d+)\s*$' |
                Select-Object -First 1
            if ($null -ne $navOrderMatch) {
                $existingNavOrder = [int] $navOrderMatch.Matches[0].Groups[1].Value
            }
        }

        $categoryNavOrder = if ($existingNavOrder -gt 0) {
            $existingNavOrder
        } else {
            ([array]::IndexOf($rootScopes, $rootScopeName) + 1) * 10
        }
        $categoryPageTitle = "$rootScopeTitle $kindPlural"
        $categoryParentTitle = "$kindPluralTitle library"
        $categoryGrandParentLine = ""
        $categoryPermalink = "$rootScopeName-$kindPlural"
        $categoryMembers = @(
            $members | Where-Object {
                (([string] $_.Scope).ToLowerInvariant() -split '/')[0] -eq $rootScopeName
            } | Sort-Object Name
        )
    } else {
        $categoryPositions[$rootScopeName]++
        $categoryNavOrder = $categoryPositions[$rootScopeName] * 10
        $categoryPageTitle = "$categoryTitle $kindPlural"
        $categoryParentTitle = "$rootScopeTitle $kindPlural"
        $categoryGrandParentLine = "grand_parent: `"$kindPluralTitle library`""
        $categoryPermalink = $categoryScope
        $categoryDestination = Join-Path $collectionDestination $categoryScope
        New-Item -ItemType Directory -Path $categoryDestination -Force | Out-Null
        $categoryDestinationPath = Join-Path $categoryDestination "index.md"
        $categoryMembers = @(
            $members | Where-Object { ([string] $_.Scope).ToLowerInvariant() -eq $categoryScope } |
                Sort-Object Name
        )
    }

    $memberRows = foreach ($categoryMember in $categoryMembers) {
        $memberScope = ([string] $categoryMember.Scope).ToLowerInvariant()
        $memberSummary = ([string] $categoryMember.Summary) -replace '\|', '\|' -replace '[\r\n]+', ' '
        if ($null -ne $categoryMember.PSObject.Properties["Deprecated"] -and [bool] $categoryMember.Deprecated) {
            $memberSummary = "**Deprecated.** $memberSummary"
        }
        $memberUrl = "/$kindPlural/$memberScope/$($categoryMember.Name)/"
        "| [``$($categoryMember.Name)``]({{ '$memberUrl' | relative_url }}) | $memberSummary |"
    }

    $categoryModel = [ordered] @{
        title               = $categoryPageTitle
        parent_title        = $categoryParentTitle
        grand_parent_line   = $categoryGrandParentLine
        nav_order           = $categoryNavOrder
        kind_plural         = $kindPlural
        scope_path          = $categoryPermalink
        root_scope          = $rootScopeName
        category            = $categoryName
        category_tag_line   = if ($isRootCategory) { "" } else { "  - $categoryName" }
        display_scope       = $categoryScope
        member_rows         = $memberRows -join "`n"
    }

    $generatedPaths.Add([System.IO.Path]::GetFullPath($categoryDestinationPath)) | Out-Null
    Write-Host "Generating $Kind category: $categoryDestinationPath"

    $categoryModel |
        ConvertTo-Json -Depth 10 |
        dotnet tool run didot -- `
            -t $resolvedCategoryTemplatePath `
            -e scriban `
            -i `
            -r json `
            -o $categoryDestinationPath

    if ($LASTEXITCODE -ne 0) {
        throw "Didot failed while generating '$categoryDestinationPath'."
    }
}

foreach ($member in $members) {
    $memberName = [string] $member.Name

    foreach ($propertyName in @("Name", "Scope", "Summary", "Parameters", "Aliases")) {
        Assert-RequiredProperty `
            -InputObject $member `
            -PropertyName $propertyName `
            -MemberName $memberName
    }

    if ($memberName -notmatch '^[a-z0-9]+(?:-[a-z0-9]+)*$') {
        throw "Member name '$memberName' is not safe kebab-case."
    }

    $scopeName = ([string] $member.Scope).ToLowerInvariant()
    $scopeSegments = @($scopeName -split '/')
    $rootScopeName = $scopeSegments[0]
    $scopeSlug = ($scopeSegments | ForEach-Object { ConvertTo-Slug $_ }) -join '/'
    $rootScopeTitle = (Get-Culture).TextInfo.ToTitleCase($rootScopeName)
    $hasCategory = $scopeSegments.Count -gt 1
    if ($hasCategory) {
        $categoryTitle = (Get-Culture).TextInfo.ToTitleCase($scopeSegments[-1])
        $parentTitle = "$categoryTitle $kindPlural"
        $grandParentTitle = "$rootScopeTitle $kindPlural"
    } else {
        $parentTitle = "$rootScopeTitle $kindPlural"
        $grandParentTitle = "$kindPluralTitle library"
    }

    if (-not $scopePositions.ContainsKey($scopeSlug)) {
        $scopePositions[$scopeSlug] = 0
    }

    $scopePositions[$scopeSlug]++
    $navOrder = $scopePositions[$scopeSlug] * 10

    $traversal = $null
    if ($null -ne $member.PSObject.Properties["Traversal"] -and $null -ne $member.Traversal) {
        $traversal = $member.Traversal
        foreach ($propertyName in @("Source", "Selection", "Summary")) {
            Assert-RequiredProperty -InputObject $traversal -PropertyName $propertyName -MemberName "$memberName traversal"
        }
    }

    $semantics = $null
    if ($null -ne $member.PSObject.Properties["Semantics"] -and $null -ne $member.Semantics) {
        $semantics = $member.Semantics
        foreach ($propertyName in @("Cardinality", "Dependency", "Ordering")) {
            Assert-RequiredProperty -InputObject $semantics -PropertyName $propertyName -MemberName "$memberName semantics"
        }
    }

    $schema = $null
    if ($null -ne $member.PSObject.Properties["Schema"] -and $null -ne $member.Schema) {
        $schema = $member.Schema
    }

    $parameters = @(
        foreach ($parameter in @($member.Parameters)) {
            foreach ($propertyName in @("Name", "Optional")) {
                Assert-RequiredProperty `
                    -InputObject $parameter `
                    -PropertyName $propertyName `
                    -MemberName "$memberName parameter"
            }

            $parameterType = ""
            if ($null -ne $parameter.PSObject.Properties["Type"]) {
                $parameterType = [string] $parameter.Type
            }

            if ([string]::IsNullOrWhiteSpace($parameterType) -and $null -ne $parameter.PSObject.Properties["Kind"]) {
                $parameterType = [string] $parameter.Kind
            }

            $parameterVariadic = $false
            if ($null -ne $parameter.PSObject.Properties["Variadic"]) {
                $parameterVariadic = [bool] $parameter.Variadic
            }

            $minimumCardinality = if ($parameterVariadic) {
                if ($null -ne $parameter.PSObject.Properties["MinimumCardinality"]) {
                    [int] $parameter.MinimumCardinality
                } elseif ([bool] $parameter.Optional) {
                    0
                } else {
                    1
                }
            } elseif ([bool] $parameter.Optional) {
                0
            } else {
                1
            }

            $parameterSummary = ""
            if ($null -ne $parameter.PSObject.Properties["Summary"]) {
                $parameterSummary = [string] $parameter.Summary
            }

            $evaluationFrequency = ""
            $evaluationSummary = ""
            if ($null -ne $parameter.PSObject.Properties["Evaluation"]) {
                $evaluation = $parameter.Evaluation
                Assert-RequiredProperty -InputObject $evaluation -PropertyName "Frequency" -MemberName "$memberName parameter evaluation"
                Assert-RequiredProperty -InputObject $evaluation -PropertyName "Summary" -MemberName "$memberName parameter evaluation"
                $evaluationFrequency = [string] $evaluation.Frequency
                $evaluationSummary = [string] $evaluation.Summary
                if ($null -ne $evaluation.PSObject.Properties["Selection"]) {
                    throw "Library member '$memberName' must declare selection on Traversal, not Evaluation."
                }
                switch ($evaluationFrequency) {
                    "once" {
                        Assert-RequiredProperty -InputObject $evaluation -PropertyName "Source" -MemberName "$memberName parameter evaluation"
                    }
                    "custom" {
                        Assert-RequiredProperty -InputObject $evaluation -PropertyName "Source" -MemberName "$memberName parameter evaluation"
                    }
                    "per-element" {
                        Assert-RequiredProperty -InputObject $evaluation -PropertyName "Context" -MemberName "$memberName parameter evaluation"
                        if ($evaluation.Context -ne "traversal" -or $null -eq $traversal) {
                            throw "Library member '$memberName' requires a traversal for per-element evaluation."
                        }
                    }
                    default { throw "Library member '$memberName' has unsupported evaluation frequency '$evaluationFrequency'." }
                }
            }
            $omissionMode = ""
            $omissionSource = ""
            $hasConstantOmission = $false
            $omissionValue = ""
            if ($null -ne $parameter.PSObject.Properties["Omission"]) {
                $omission = $parameter.Omission
                Assert-RequiredProperty -InputObject $omission -PropertyName "Mode" -MemberName "$memberName parameter omission"
                $omissionMode = [string] $omission.Mode
                if ($omissionMode -eq "constant") {
                    if ($null -eq $omission.PSObject.Properties["Value"]) {
                        throw "Library member '$memberName parameter omission' is missing 'Value'."
                    }
                    $hasConstantOmission = $true
                    $omissionValue = if ($parameterType -eq "type" -and $omission.Value -is [string]) {
                        ":$($omission.Value)"
                    } else {
                        ConvertTo-Json -InputObject $omission.Value -Compress -Depth 20
                    }
                } elseif ($omissionMode -eq "environment-derived") {
                    Assert-RequiredProperty -InputObject $omission -PropertyName "Source" -MemberName "$memberName parameter omission"
                    $omissionSource = [string] $omission.Source
                }
            }

            [ordered] @{
                name     = [string] $parameter.Name
                type     = $parameterType
                has_type = -not [string]::IsNullOrWhiteSpace($parameterType)
                optional = [bool] $parameter.Optional
                variadic = $parameterVariadic
                allows_spread = $null -ne $parameter.PSObject.Properties["AllowsSpread"] -and [bool] $parameter.AllowsSpread
                minimum_cardinality = $minimumCardinality
                summary  = $parameterSummary
                omission_mode = $omissionMode
                omission_source = $omissionSource
                has_constant_omission = $hasConstantOmission
                omission_value = $omissionValue
                evaluation_frequency = $evaluationFrequency
                evaluation_summary = $evaluationSummary
            }
        }
    )

    $aliases = @($member.Aliases | ForEach-Object { [string] $_ })

    $examples = @()
    if ($null -ne $member.PSObject.Properties["Examples"]) {
        $examples = @($member.Examples | ForEach-Object { [string] $_ })
    }

    $behavior = ""
    if ($null -ne $member.PSObject.Properties["Behavior"]) {
        $behavior = [string] $member.Behavior
    }

    $deprecated = $null -ne $member.PSObject.Properties["Deprecated"] -and [bool] $member.Deprecated
    $replacement = if ($null -ne $member.PSObject.Properties["Replacement"]) { [string] $member.Replacement } else { "" }
    $sunset = if ($null -ne $member.PSObject.Properties["Sunset"]) { [string] $member.Sunset } else { "" }
    $replacementCompatibilityKnown = $null -ne $member.PSObject.Properties["ReplacementIsEquivalent"]
    $replacementIsEquivalent = $replacementCompatibilityKnown -and [bool] $member.ReplacementIsEquivalent
    $migrationNotes = if ($null -ne $member.PSObject.Properties["MigrationNotes"]) { [string] $member.MigrationNotes } else { "" }
    $replacementDisplay = if ([string]::IsNullOrWhiteSpace($replacement)) {
        ""
    } else {
        $replacementMember = @(
            $allMembers | Where-Object {
                $_.IsPublic -eq $true -and ([string] $_.Name) -ceq $replacement
            }
        ) | Select-Object -First 1

        if ($null -eq $replacementMember) {
            "``$replacement``"
        } else {
            $replacementScope = (([string] $replacementMember.Scope).ToLowerInvariant() -split '/') |
                ForEach-Object { ConvertTo-Slug $_ }
            $replacementPath = "/$kindPlural/$($replacementScope -join '/')/$replacement/"
            "[``$replacement``]({{ '$replacementPath' | relative_url }})"
        }
    }

    $deprecationText = ""
    if ($deprecated) {
        $removalText = if ([string]::IsNullOrWhiteSpace($sunset)) {
            "Removal is planned, but no version is scheduled."
        } else {
            "Planned for removal in Expressif $sunset."
        }
        $deprecationLines = @("> **Deprecated:** $removalText", ">")

        if ([string]::IsNullOrWhiteSpace($replacement)) {
            $deprecationLines += "> No direct replacement is available."
        } elseif (-not $replacementCompatibilityKnown) {
            $deprecationLines += "> Use $replacementDisplay instead. Review the replacement before migrating because compatibility information is unavailable."
        } elseif ($replacementIsEquivalent) {
            $deprecationLines += "> Use $replacementDisplay instead. This replacement is behavior-equivalent."
        } else {
            $deprecationLines += "> Use $replacementDisplay instead. This replacement is not behavior-equivalent."
            if (-not [string]::IsNullOrWhiteSpace($migrationNotes)) {
                $deprecationLines += ">"
                $deprecationLines += "> **Migration:** $migrationNotes"
            }
        }

        $deprecationText = $deprecationLines -join "`n"
    }

    $valueShapeRows = @()
    $valueShapeUsesTypeVariables = $false
    $hasValueShape = $null -ne $schema -and
        ([string] $schema.Classification) -eq "contract" -and
        $null -ne $schema.PSObject.Properties["Input"] -and
        $null -ne $schema.PSObject.Properties["Output"]

    $incremental = $null -ne $member.PSObject.Properties["Incremental"] -and [bool] $member.Incremental

    $inputType = ""
    if ($hasValueShape) {
        $inputType = if ($incremental) { "array<$($schema.Input)>" } else { [string] $schema.Input }
    } elseif ($null -ne $member.PSObject.Properties["Input"]) {
        $inputType = [string] $member.Input
    }

    if ($hasValueShape) {
        $valueShapeExpressions = @([string] $schema.Input, [string] $schema.Output)
        $valueShapeRows += "- Pipeline input: ``$inputType``"
        $valueShapeRows += "- Returns: ``$([string] $schema.Output)``"

        if ($null -ne $schema.PSObject.Properties["Parameters"] -and $null -ne $schema.Parameters) {
            foreach ($parameter in $parameters) {
                $parameterSchemaProperty = $schema.Parameters.PSObject.Properties[$parameter.name]
                if ($null -eq $parameterSchemaProperty) {
                    continue
                }

                $parameterSchema = $parameterSchemaProperty.Value
                $hasParameterInput = $null -ne $parameterSchema.PSObject.Properties["Input"]
                $hasParameterOutput = $null -ne $parameterSchema.PSObject.Properties["Output"]
                if ($hasParameterInput) {
                    $valueShapeExpressions += [string] $parameterSchema.Input
                }
                if ($hasParameterOutput) {
                    $valueShapeExpressions += [string] $parameterSchema.Output
                }
                if ($hasParameterInput -and $hasParameterOutput) {
                    $valueShapeRows += "- ``$($parameter.name)``: Receives ``$([string] $parameterSchema.Input)`` and returns ``$([string] $parameterSchema.Output)``."
                } elseif ($hasParameterInput) {
                    $valueShapeRows += "- ``$($parameter.name)``: Receives ``$([string] $parameterSchema.Input)``."
                } elseif ($hasParameterOutput) {
                    $valueShapeRows += "- ``$($parameter.name)``: Returns ``$([string] $parameterSchema.Output)``."
                }

                if ($null -ne $parameterSchema.PSObject.Properties["Combine"]) {
                    switch ([string] $parameterSchema.Combine) {
                        "union" {
                            $valueShapeRows += "- Combination: When multiple values are supplied, their output types are combined as a union."
                        }
                        "tuple" {
                            $valueShapeRows += "- Combination: When multiple values are supplied, their output types become tuple positions in declaration order."
                        }
                    }
                }
            }
        }

        $nullableSources = @()
        if (
            $null -ne $schema.PSObject.Properties["Nullability"] -and
            ([string] $schema.Nullability) -eq "propagate-input"
        ) {
            $nullableSources += "input"
        }
        if ($null -ne $schema.PSObject.Properties["NullableWhen"]) {
            $nullableSources += @($schema.NullableWhen | ForEach-Object { [string] $_ })
        }
        $nullableSources = @($nullableSources | Select-Object -Unique)

        if ($nullableSources.Count -gt 0) {
            $nullableLabels = @(
                $nullableSources | ForEach-Object {
                    if ($_ -eq "input") {
                        "the pipeline input"
                    } else {
                        "the ``$_`` parameter"
                    }
                }
            )
            $valueShapeRows += "- Nullability: The result is nullable when $(Join-NaturalLanguageList -Values $nullableLabels) is nullable."
        }

        $valueShapeUsesTypeVariables = @(
            $valueShapeExpressions | Where-Object { $_ -match '(?<![A-Za-z])[A-Z](?![A-Za-z])' }
        ).Count -gt 0
    }

    $outputType = ""
    if ($hasValueShape) {
        $outputType = [string] $schema.Output
    } elseif ($null -ne $member.PSObject.Properties["Output"]) {
        $outputType = [string] $member.Output
    }

    $hasContract = -not [string]::IsNullOrWhiteSpace($inputType) -and
                   -not [string]::IsNullOrWhiteSpace($outputType)
    $hasParameterTypes = @($parameters | Where-Object has_type).Count -gt 0

    $signatureLines = [System.Collections.Generic.List[string]]::new()
    if ($hasContract) {
        $signatureLines.Add("$inputType →")
    }

    if ($parameters.Count -eq 0) {
        $signatureLines.Add("$memberName()$(if ($hasContract) { " → $outputType" })")
    } else {
        $signatureLines.Add("$memberName(")
        for ($index = 0; $index -lt $parameters.Count; $index++) {
            $parameter = $parameters[$index]
            $optionalMarker = if ($parameter.optional -and -not $parameter.variadic -and -not $parameter.has_constant_omission) { "?" } else { "" }
            $variadicMarker = if ($parameter.variadic) { "..." } else { "" }
            $typeAnnotation = if ($parameter.has_type) { ": $($parameter.type)" } else { "" }
            $separator = if ($index -lt $parameters.Count - 1) { "," } else { "" }
            $defaultAnnotation = if ($parameter.has_constant_omission) { " = $($parameter.omission_value)" } else { "" }
            $signatureLines.Add("    $variadicMarker$($parameter.name)$optionalMarker$typeAnnotation$defaultAnnotation$separator")
        }

        $signatureLines.Add(")$(if ($hasContract) { " → $outputType" })")
    }

    $parameterRows = foreach ($parameter in $parameters) {
        $required = if ($parameter.variadic) {
            $minimumLabel = switch ($parameter.minimum_cardinality) {
                0 { "zero" }
                1 { "one" }
                2 { "two" }
                default { [string] $parameter.minimum_cardinality }
            }
            "Variadic ($minimumLabel or more)"
        } elseif ($parameter.optional) { "No" } else { "Yes" }
        if ($parameter.variadic) {
            $required += if ($parameter.allows_spread) { "; accepts spread" } else { "; no spread" }
        }
        $summary = ([string] $parameter.summary) -replace '\|', '\|' -replace '[\r\n]+', ' '
        switch ($parameter.omission_mode) {
            "constant" {
                if ($summary -notmatch '(?i)\bdefaults? to\b') {
                    $summary += " Defaults to ``$($parameter.omission_value)``."
                }
            }
            "empty-variadic" { $summary += " Omission supplies an empty variadic sequence." }
            "absent" {
                if ($summary -notmatch '(?i)\b(omission|omitted|without)\b') {
                    $summary += " Omission is preserved for operator-specific handling."
                }
            }
            "environment-derived" { $summary += " When omitted, the value is derived from $($parameter.omission_source)." }
        }
        if ($hasParameterTypes) {
            $type = if ($parameter.has_type) { "``$($parameter.type)``" } else { "Not specified" }
            "| ``$($parameter.name)`` | $type | $required | $summary |"
        } else {
            "| ``$($parameter.name)`` | $required | $summary |"
        }
    }

    $aliasesText = if ($aliases.Count -eq 0) {
        "None"
    } else {
        ($aliases | ForEach-Object { "``$_``" }) -join ", "
    }

    $deprecatedAliases = @(if ($null -ne $member.PSObject.Properties["DeprecatedAliases"]) { $member.DeprecatedAliases })
    if ($deprecatedAliases.Count -gt 0) {
        $aliasesText += " (" + (($deprecatedAliases | ForEach-Object { "``$($_.Name)`` is deprecated; use ``$($_.Replacement)`` instead" }) -join "; ") + ")"
    }

    $referenceText = @(
        "**Kind:** $Kind"
        "**Scope:** ``$scopeName``"
        "**Aliases:** $aliasesText"
    ) -join "  `n"

    $model = [ordered] @{
        name                = $memberName
        kind                = $kindName
        kind_title          = $Kind
        kind_plural         = $kindPlural
        kind_plural_title   = $kindPluralTitle
        scope               = $scopeName
        parent_title        = $parentTitle
        grand_parent_title  = $grandParentTitle
        scope_slug          = $scopeSlug
        input               = $inputType
        output              = $outputType
        has_contract        = $hasContract
        signature           = $signatureLines -join "`n"
        summary             = [string] $member.Summary
        deprecated          = $deprecated
        deprecation_text    = $deprecationText
        behavior            = $behavior
        has_behavior        = -not [string]::IsNullOrWhiteSpace($behavior)
        has_value_shape     = $hasValueShape
        value_shape_rows    = $valueShapeRows -join "`n"
        value_shape_uses_type_variables = $valueShapeUsesTypeVariables
        incremental         = $incremental
        has_traversal       = $null -ne $traversal
        traversal_summary  = if ($null -ne $traversal) { [string] $traversal.Summary } else { "" }
        has_semantics       = $null -ne $semantics
        semantics_cardinality = if ($null -ne $semantics) { [string] $semantics.Cardinality } else { "" }
        semantics_cardinality_definition = if ($null -ne $semantics) { $semanticsDefinitions.Cardinality[[string] $semantics.Cardinality] } else { "" }
        semantics_dependency = if ($null -ne $semantics) { [string] $semantics.Dependency } else { "" }
        semantics_dependency_definition = if ($null -ne $semantics) { $semanticsDefinitions.Dependency[[string] $semantics.Dependency] } else { "" }
        semantics_ordering  = if ($null -ne $semantics) { [string] $semantics.Ordering } else { "" }
        semantics_ordering_definition = if ($null -ne $semantics) { $semanticsDefinitions.Ordering[[string] $semantics.Ordering] } else { "" }
        has_evaluation     = @($parameters | Where-Object { $_.evaluation_frequency -ne "" }).Count -gt 0
        parameters          = $parameters
        has_parameter_types = $hasParameterTypes
        parameter_rows      = $parameterRows -join "`n"
        aliases             = $aliases
        aliases_text        = $aliasesText
        reference_text      = $referenceText
        examples            = $examples
        examples_text       = $examples -join "`n"
        nav_order           = $navOrder
    }

    $scopeDestination = Join-Path $collectionDestination $scopeSlug
    New-Item -ItemType Directory -Path $scopeDestination -Force | Out-Null

    $destinationPath = Join-Path $scopeDestination "$memberName.md"
    $generatedPaths.Add([System.IO.Path]::GetFullPath($destinationPath)) | Out-Null
    Write-Host "Generating $Kind reference: $destinationPath"

    $model |
        ConvertTo-Json -Depth 20 |
        dotnet tool run didot -- `
            -t $resolvedTemplatePath `
            -e scriban `
            -i `
            -r json `
            -o $destinationPath

    if ($LASTEXITCODE -ne 0) {
        throw "Didot failed while generating '$destinationPath'."
    }

    if (-not (Test-Path -LiteralPath $destinationPath -PathType Leaf)) {
        throw "Didot did not create '$destinationPath'."
    }
}

$deletedFileCount = 0
foreach ($existingPage in Get-ChildItem -LiteralPath $collectionDestination -Recurse -File -Filter "*.md") {
    $existingPath = [System.IO.Path]::GetFullPath($existingPage.FullName)
    if ($generatedPaths.Contains($existingPath)) {
        continue
    }

    if ($selectedScopes.Count -gt 0) {
        $relativePath = [System.IO.Path]::GetRelativePath($collectionDestination, $existingPath)
        $relativeDirectory = [System.IO.Path]::GetDirectoryName($relativePath)
        $existingScope = if ([string]::IsNullOrWhiteSpace($relativeDirectory)) {
            $existingPage.BaseName -replace "-$([regex]::Escape($kindPlural))$", ""
        } else {
            $relativeDirectory.Replace([System.IO.Path]::DirectorySeparatorChar, '/').ToLowerInvariant()
        }

        $belongsToSelectedScope = @(
            $selectedScopes | Where-Object {
                $existingScope -eq $_ -or $existingScope.StartsWith("$_/", [System.StringComparison]::Ordinal)
            }
        ).Count -gt 0

        if (-not $belongsToSelectedScope) {
            continue
        }
    }

    if (Select-String -LiteralPath $existingPath -Pattern '^generated: true$' -Quiet) {
        Remove-Item -LiteralPath $existingPath
        $deletedFileCount++
        Write-Host "Removed stale generated page: $existingPath"
    }
}

$generationStopwatch.Stop()

Write-Host
Write-Host "Generation summary"
Write-Host "------------------"
Write-Host ("Kind:                {0}" -f $Kind)
Write-Host ("Member pages:        {0}" -f $members.Count)
Write-Host ("Category pages:      {0}" -f ($rootScopes.Count + $categoryScopes.Count))
Write-Host ("Pages generated:     {0}" -f ($members.Count + $rootScopes.Count + $categoryScopes.Count))
Write-Host ("Files deleted:       {0}" -f $deletedFileCount)
Write-Host ("Elapsed time:         {0:hh\:mm\:ss\.fff}" -f $generationStopwatch.Elapsed)
