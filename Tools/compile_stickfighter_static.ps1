$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName Microsoft.CodeAnalysis.CSharp
$compileRoot = Split-Path -Parent $PSScriptRoot
$compileOptions = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary)

function Compile-ProjectSources($assemblyName, $sourceFiles, $freshReferences, $asmdefPath) {
    $response = Get-ChildItem -LiteralPath (Join-Path $compileRoot 'Library/Bee/artifacts') -Recurse -Filter ($assemblyName + '.rsp') |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (!$response) { throw "Unity reference list not found for $assemblyName. Open the project to generate its compile inputs." }
    $lines = [IO.File]::ReadAllLines($response.FullName)
    $referencePaths = @($lines | ForEach-Object {
        if ($_ -match '^-r:"([^"]+)"$') {
            $hint = $Matches[1]
            $resolved = if ([IO.Path]::IsPathRooted($hint)) { $hint } else { Join-Path $compileRoot $hint }
            if ([IO.Path]::GetFileName($resolved) -notmatch '^StickFighter\.Runtime\.') { $resolved }
        }
    })
    if ($asmdefPath) {
        $definition = Get-Content -LiteralPath (Join-Path $compileRoot $asmdefPath) -Raw | ConvertFrom-Json
        foreach ($referenceName in $definition.references) {
            if ($referenceName -eq 'StickFighter.Runtime') { continue }
            if (!($referencePaths | Where-Object { [IO.Path]::GetFileName($_) -eq ($referenceName + '.dll') -or [IO.Path]::GetFileName($_) -eq ($referenceName + '.ref.dll') })) {
                $referencePaths += Join-Path $compileRoot ("Library/ScriptAssemblies/$referenceName.dll")
            }
        }
    }
    [Microsoft.CodeAnalysis.MetadataReference[]]$references = @($referencePaths | Sort-Object -Unique | ForEach-Object {
        [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($_)
    }) + @($freshReferences)
    $defines = [string[]]@($lines | ForEach-Object { if ($_ -match '^-define:(.+)$') { $Matches[1] -split '[;,]' } })
    $parse = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default.WithLanguageVersion([Microsoft.CodeAnalysis.CSharp.LanguageVersion]::CSharp9).WithPreprocessorSymbols($defines)
    [Microsoft.CodeAnalysis.SyntaxTree[]]$trees = @($sourceFiles | ForEach-Object {
        [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($_.FullName), $parse, $_.FullName)
    })
    $compilation = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($assemblyName, $trees, $references, $compileOptions)
    $stream = [IO.MemoryStream]::new()
    $result = $compilation.Emit($stream)
    if (!$result.Success) {
        $result.Diagnostics | Where-Object Severity -eq Error | Select-Object -First 12 | ForEach-Object { Write-Host $_.ToString() }
        throw "Static compilation failed: $assemblyName"
    }
    Write-Host "$assemblyName passed ($($trees.Count) sources; Unity reference list)."
    $stream.Position = 0
    return [Microsoft.CodeAnalysis.MetadataReference]::CreateFromStream($stream)
}

$runtimeFiles = Get-ChildItem -LiteralPath (Join-Path $compileRoot 'Assets/StickFighter/Runtime') -Recurse -Filter '*.cs'
$runtimeReference = Compile-ProjectSources 'StickFighter.Runtime' $runtimeFiles @() 'Assets/StickFighter/Runtime/StickFighter.Runtime.asmdef'
$gameFiles = @(
    Get-ChildItem -LiteralPath (Join-Path $compileRoot 'Assets/Scripts') -Filter '*.cs'
    Get-ChildItem -LiteralPath (Join-Path $compileRoot 'Assets/UIReview/Runtime') -Filter '*.cs'
    Get-ChildItem -LiteralPath (Join-Path $compileRoot 'Assets/StickFighter/Presentation') -Filter '*.cs'
)
$null = Compile-ProjectSources 'Assembly-CSharp' $gameFiles @($runtimeReference) $null
$testFiles = Get-ChildItem -LiteralPath (Join-Path $compileRoot 'Assets/StickFighter/Tests/Editor') -Filter '*.cs'
$null = Compile-ProjectSources 'StickFighter.Tests' $testFiles @($runtimeReference) 'Assets/StickFighter/Tests/Editor/StickFighter.Tests.asmdef'
Write-Host 'Static compilation only. No Unity Editor commands or test execution.'
