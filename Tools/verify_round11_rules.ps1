$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'verify_round6_rules.ps1')

$managementPath = Join-Path $ruleRoot 'Assets/StickFighter/Tests/Editor/MoveManagementChecks.cs'
$managementTree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($managementPath), $ruleOptions, $managementPath)
$managementCompilation = $ruleCompilation.AddSyntaxTrees([Microsoft.CodeAnalysis.SyntaxTree[]]@($managementTree)).WithAssemblyName('Round11.ExternalChecks')
$managementStream = [IO.MemoryStream]::new()
$managementResult = $managementCompilation.Emit($managementStream)
if (!$managementResult.Success) {
    $managementResult.Diagnostics | Where-Object Severity -eq Error | Select-Object -First 12 | ForEach-Object { Write-Host $_.ToString() }
    throw 'Move management checker did not compile.'
}
$managementAssembly = [Reflection.Assembly]::Load($managementStream.ToArray())
$managementDirectory = [IO.Path]::GetFullPath((Join-Path $ruleTempRoot ('Round11DataCheck-' + [Guid]::NewGuid().ToString('N'))))
if (!$managementDirectory.StartsWith($ruleTempRoot + [IO.Path]::DirectorySeparatorChar)) { throw 'Unsafe fixture path.' }
[void][IO.Directory]::CreateDirectory($managementDirectory)
try { $managementAssembly.GetType('StickFighter.Tests.MoveManagementChecks').GetMethod('Run').Invoke($null, @($managementDirectory)) }
catch { if ($_.Exception.InnerException) { throw $_.Exception.InnerException }; throw }
