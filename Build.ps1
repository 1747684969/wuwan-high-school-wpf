#requires -Version 7.2
[CmdletBinding()]
param([switch]$Test,[switch]$Preview,[switch]$CheckUnitySyntax,[switch]$RenderTests,
      [ValidatePattern('^[0-9]{2}[a-z]?$')][string]$PreviewFrame)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$fx = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$refs = [Microsoft.CodeAnalysis.MetadataReference[]]@(
 foreach($file in 'mscorlib','System','System.Core','System.Runtime.Serialization','System.Xml','System.Xaml','WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework'){
  [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile((Join-Path $fx ($file+'.dll')))
 }
)
function Read-SchoolSource([string]$file) {
 $src = [System.IO.File]::ReadAllText($file)
 [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($src,$null,(Resolve-Path -LiteralPath $file -Relative))
}
$game = @(Get-ChildItem 'Assets/Scripts/*/*.cs' | Where-Object { $_.Directory.Name -ne 'Unity' } | Sort-Object FullName | ForEach-Object {Read-SchoolSource $_.FullName})
$desktop = @(Get-ChildItem 'Windows/*.cs' | Sort-Object FullName | ForEach-Object {Read-SchoolSource $_.FullName})
if ($CheckUnitySyntax) {
 foreach($file in (Get-ChildItem 'Assets/Editor/*.cs','Assets/Scripts/Unity/*.cs')){
   $errors = @((Read-SchoolSource $file.FullName).GetDiagnostics())
   if ($errors.Length) { throw ($errors -join [Environment]::NewLine) }
   Write-Output ("Syntax only  "+$file.Name)
 }
}
function New-SchoolAssembly($name, $kind, $sources, $entry=$null) {
 $options=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]$kind)
 $options=$options.WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release).WithDeterministic($true).WithAllowUnsafe($true).WithPlatform([Microsoft.CodeAnalysis.Platform]::X64)
 if($entry){$options=$options.WithMainTypeName($entry)}
 $build=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($name,[Microsoft.CodeAnalysis.SyntaxTree[]]$sources,$refs,$options)
 $buffer=[IO.MemoryStream]::new()
 try {
  $result=$build.Emit($buffer)
  $result.Diagnostics | Where-Object Severity -in 'Error','Warning' | ForEach-Object {Write-Output $_.ToString()}
  if(!$result.Success){throw 'Compilation failed'}
  [IO.File]::WriteAllBytes((Join-Path $PSScriptRoot "Build\$name.exe"),$buffer.ToArray())
  Write-Output ("Built "+$name)
 } finally { $buffer.Dispose() }
}
New-Item -ItemType Directory -Force -Path Build | Out-Null
if ($Test) {
 $tests=@(Get-ChildItem 'Tests/*.cs' | Sort-Object FullName | ForEach-Object {Read-SchoolSource $_.FullName})
 New-SchoolAssembly 'SchoolTests' ConsoleApplication ($game+$tests)
 & .\Build\SchoolTests.exe
 if($LASTEXITCODE -ne 0){throw "Regression failed ($LASTEXITCODE)"}
}
if ($desktop.Count) {
 New-SchoolAssembly '高中模拟器' WindowsApplication ($game+$desktop)
 # Keep this list exhaustive. Staged players can be moved independently of the source tree.
 $runtimeAssets = @(
  'art\september_sky.jpg',
  'fonts\noto_sans_sc\noto_sans_sc_regular.ttf','fonts\noto_sans_sc\noto_sans_sc_bold.ttf',
  'icons\hud\hud_calendar.svg','icons\hud\hud_clock.svg',
  'textures\campus\concrete_049_normal_gl_2k.jpg','textures\campus\concrete_049_roughness_2k.jpg',
  'textures\campus\concrete_049_albedo_2k.jpg','models\classroom\textures\school_desk_albedo_2k.jpg',
  'models\classroom\school_desk_mesh.json','specs\Lucide-LICENSE.txt','specs\NotoSansSC-OFL.txt'
 )
 foreach($asset in $runtimeAssets){
  $inputPath=Join-Path $PSScriptRoot "Assets\$asset"
  $outputPath=Join-Path $PSScriptRoot "Build\Assets\$asset"
  if(!(Test-Path -LiteralPath $inputPath -PathType Leaf)){throw "Missing runtime asset $asset"}
  [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($outputPath)) | Out-Null
  [IO.File]::Copy($inputPath,$outputPath,$true)
 }
 if ($RenderTests) {
  $checkSource=[IO.File]::ReadAllText((Resolve-Path -LiteralPath 'Tests\RendererChecks.cs'))
  $check=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText("#define SCHOOL_RENDER_TESTS"+[Environment]::NewLine+$checkSource)
  New-SchoolAssembly 'SurfaceTests' ConsoleApplication ($game+$desktop+@($check)) 'HighSchoolSimulator.Tests.RendererChecks'
  & .\Build\SurfaceTests.exe
  if($LASTEXITCODE -ne 0){throw "Offscreen tests failed ($LASTEXITCODE)"}
 }
 if ($Preview -or $PreviewFrame) {
  $previewArgs = @('--verify')
  if($PreviewFrame){$previewArgs += "--frame=$PreviewFrame"}
  $previewJob=Start-Process -FilePath '.\Build\高中模拟器.exe' -ArgumentList $previewArgs -WindowStyle Hidden -Wait -PassThru
  if(Test-Path -LiteralPath 'Build\verify.txt'){ Get-Content -LiteralPath 'Build\verify.txt' }
  if($previewJob.ExitCode -ne 0){throw "Preview failed ($($previewJob.ExitCode))"}
 }
}


