# Script de Compilação - GameDownloader
# Compila o projeto para um único arquivo EXE

Write-Host "=== Compilando GameDownloader ===" -ForegroundColor Cyan

# Parar processos em execução
Write-Host "`n[1/4] Parando processos em execução..." -ForegroundColor Yellow
$processes = Get-Process -Name "GameDownloader" -ErrorAction SilentlyContinue
if ($processes) {
    $processes | Stop-Process -Force
    Write-Host "   Processos parados." -ForegroundColor Green
    Start-Sleep -Seconds 1
} else {
    Write-Host "   Nenhum processo em execução." -ForegroundColor Gray
}

# Limpar builds anteriores
Write-Host "`n[2/4] Limpando builds anteriores..." -ForegroundColor Yellow
dotnet clean -c Release 2>&1 | Out-Null
Write-Host "   Limpeza concluída." -ForegroundColor Green

# Compilar projeto
Write-Host "`n[3/4] Compilando projeto..." -ForegroundColor Yellow
$buildResult = dotnet build -c Release 2>&1
if ($LASTEXITCODE -eq 0) {
    Write-Host "   Compilação bem-sucedida!" -ForegroundColor Green
} else {
    Write-Host "   ERRO na compilação!" -ForegroundColor Red
    $buildResult | Write-Host
    exit 1
}

# Publicar como arquivo único
Write-Host "`n[4/4] Publicando como arquivo único EXE..." -ForegroundColor Yellow
$publishResult = dotnet publish `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -o "publish" `
    2>&1

if ($LASTEXITCODE -eq 0) {
    Write-Host "   Publicação concluída!" -ForegroundColor Green
    
    # Verificar arquivo gerado
    $exePath = "publish\GameDownloader.exe"
    if (Test-Path $exePath) {
        $fileInfo = Get-Item $exePath
        $sizeMB = [math]::Round($fileInfo.Length / 1MB, 2)
        Write-Host "`n=== Compilação Concluída ===" -ForegroundColor Green
        Write-Host "   Arquivo: $exePath" -ForegroundColor Cyan
        Write-Host "   Tamanho: $sizeMB MB" -ForegroundColor Cyan
        Write-Host "   Data: $($fileInfo.LastWriteTime)" -ForegroundColor Cyan
    } else {
        Write-Host "   AVISO: Arquivo EXE não encontrado!" -ForegroundColor Yellow
    }
} else {
    Write-Host "   ERRO na publicação!" -ForegroundColor Red
    $publishResult | Write-Host
    exit 1
}

Write-Host "`n=== Pronto! ===" -ForegroundColor Green
