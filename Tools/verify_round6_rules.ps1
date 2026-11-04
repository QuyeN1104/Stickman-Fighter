$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName Microsoft.CodeAnalysis.CSharp
$ruleRoot = Split-Path -Parent $PSScriptRoot
$corePath = 'C:\Program Files\Unity 6000.3.16f1\Editor\Data\Managed\UnityEngine\UnityEngine.CoreModule.dll'
[void][Reflection.Assembly]::LoadFrom($corePath)
$rulePaths = @(
 'Assets/StickFighter/Runtime/CombatRules.cs',
 'Assets/StickFighter/Runtime/CombatImpact.cs',
 'Assets/StickFighter/Runtime/ImpactMotion.cs',
 'Assets/StickFighter/Runtime/CombatTimeState.cs',
 'Assets/StickFighter/Runtime/FighterKinematics.cs',
 'Assets/StickFighter/Runtime/FighterProportions.cs',
 'Assets/StickFighter/Runtime/SkillLoadout.cs',
 'Assets/StickFighter/Runtime/GuardRules.cs',
 'Assets/StickFighter/Runtime/ContactGeometry.cs'
)
$rulePaths += @(Get-ChildItem -LiteralPath (Join-Path $ruleRoot 'Assets/StickFighter/Runtime/Moves') -Filter '*.cs' | ForEach-Object FullName)
$rulePaths += Join-Path $PSScriptRoot 'Round6RulesCheck.cs'
$ruleOptions = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default.WithLanguageVersion([Microsoft.CodeAnalysis.CSharp.LanguageVersion]::CSharp9)
[Microsoft.CodeAnalysis.SyntaxTree[]]$ruleTrees = @($rulePaths | ForEach-Object {
 $rulePath = if ([IO.Path]::IsPathRooted($_)) { $_ } else { Join-Path $ruleRoot $_ }
 [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($rulePath),$ruleOptions,$rulePath)
})
$ruleReferencePaths = ([AppContext]::GetData('TRUSTED_PLATFORM_ASSEMBLIES') -split [IO.Path]::PathSeparator) + @($corePath)
[Microsoft.CodeAnalysis.MetadataReference[]]$ruleReferences = @($ruleReferencePaths | Sort-Object -Unique | ForEach-Object { [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($_) })
$ruleCompilationOptions = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary)
$ruleCompilation = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('Round6.ExternalChecks',$ruleTrees,$ruleReferences,$ruleCompilationOptions)
$ruleStream = [IO.MemoryStream]::new()
$ruleResult = $ruleCompilation.Emit($ruleStream)
if (!$ruleResult.Success) {
 $ruleResult.Diagnostics | Where-Object Severity -eq Error | Select-Object -First 12 | ForEach-Object { Write-Host $_.ToString() }
 throw 'External C# checker did not compile.'
}
$ruleAssembly = [Reflection.Assembly]::Load($ruleStream.ToArray())
$ruleTempRoot = [IO.Path]::GetFullPath((Join-Path $ruleRoot 'Temp'))
$ruleDirectory = [IO.Path]::GetFullPath((Join-Path $ruleTempRoot ('Round6DataCheck-' + [Guid]::NewGuid().ToString('N'))))
if (!$ruleDirectory.StartsWith($ruleTempRoot + [IO.Path]::DirectorySeparatorChar)) { throw 'Unsafe fixture path.' }
[void][IO.Directory]::CreateDirectory($ruleDirectory)
try { $ruleAssembly.GetType('Round6RulesCheck').GetMethod('Run').Invoke($null,@($ruleDirectory)) }
catch { if ($_.Exception.InnerException) { throw $_.Exception.InnerException }; throw }
