param([string]$LlamaDir = "$PSScriptRoot\llama", [string]$Model = "$PSScriptRoot\Qwen3.5-9B-Q4_K_M.gguf")
$ErrorActionPreference="Stop"
$bench=Join-Path $LlamaDir "llama-bench.exe"
if (!(Test-Path $bench) -or !(Test-Path $Model)) {throw "Missing llama-bench.exe or GGUF"}
if (Get-Process llama-server -ErrorAction SilentlyContinue) {throw "Close llama-server first"}
foreach ($case in @("512 128 12 auto","1024 256 12 on","2048 512 12 on","1024 256 8 off","1024 256 6 on")){
  $b,$ub,$t,$fa=$case.Split(" ")
  Write-Host "batch=$b ubatch=$ub threads=$t flash=$fa"
  & $bench -m $Model -ngl 99 -b $b -ub $ub -t $t -fa $fa -p 512 -n 16 -r 2 -o md
  if ($LASTEXITCODE) {throw "Benchmark failed: $case"}
}
