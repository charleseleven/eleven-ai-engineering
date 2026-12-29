# Gera ai-capability-assessment.pdf a partir do Markdown + ADR (anexo). Requer Node (npx) e Microsoft Edge.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$tmp = Join-Path ([IO.Path]::GetTempPath()) "assessment-$PID"
New-Item -ItemType Directory $tmp | Out-Null

$doc = Get-Content -Raw ai-capability-assessment.md
$adr = (Get-Content -Raw docs/adr/0001-modelo-para-triagem-de-tickets.md) -replace '(?m)^#', '##'
# Seções com tabela grande começam em página nova.
$doc = $doc -replace '(?m)^## (3|7|8)\.', "<div class='quebra'></div>`n`n## `$1."
$tudo = $doc + "`n`n<div class='quebra'></div>`n`n## 9. Anexo: ADR da decisão principal`n`n" + $adr
# Links relativos viram texto: no PDF eles apontariam para a pasta temporária.
$tudo = $tudo -replace '\[([^\]]+)\]\((?!https?:)[^)]+\)', '$1'
Set-Content "$tmp/doc.md" $tudo

npx --yes marked@16 --gfm -i "$tmp/doc.md" -o "$tmp/body.html"
if ($LASTEXITCODE) { throw 'Falha ao converter o Markdown' }

$css = @'
@page { size: A4; margin: 17mm 17mm 16mm; @bottom-center { content: counter(page) " / " counter(pages); font: 8pt "Segoe UI"; color: #667; } }
body { font: 9.6pt/1.42 "Segoe UI", sans-serif; color: #1c2430; }
h1 { font-size: 21pt; line-height: 1.15; color: #1f3a5f; margin: 0 0 4pt; }
h2 { font-size: 14pt; color: #1f3a5f; border-bottom: 1.2pt solid #0f7f86; padding-bottom: 2pt; margin: 17pt 0 6pt; }
h3 { font-size: 11pt; color: #0b6b72; margin: 11pt 0 4pt; }
h2, h3, h4 { break-after: avoid; } h4 { margin: 8pt 0 3pt; }
p, ul, ol { margin: 0 0 6pt; } ul, ol { padding-left: 16pt; }
table { border-collapse: collapse; width: 100%; margin: 5pt 0 9pt; font-size: 8.4pt; line-height: 1.32; }
th { background: #1f3a5f; color: #fff; text-align: left; } th, td { border: .5pt solid #c4ced8; padding: 3pt 5pt; vertical-align: top; }
td[align=right] { white-space: nowrap; } tr { break-inside: avoid; } thead { display: table-header-group; }
pre { background: #f2f5f8; border: .5pt solid #c4ced8; padding: 6pt; font: 8pt/1.35 Consolas, monospace; break-inside: avoid; }
code { font-family: Consolas, monospace; font-size: .92em; } a { color: #0b6b72; }
blockquote { margin: 6pt 0; padding: 4pt 9pt; border-left: 2.5pt solid #0f7f86; background: #f2f8f8; } blockquote p { margin: 0; }
.quebra { break-before: page; }
'@
$html = "<!doctype html><html lang='pt-BR'><meta charset='utf-8'><title>AI Capability Assessment</title><style>$css</style><body>" + (Get-Content -Raw "$tmp/body.html") + '</body></html>'
Set-Content "$tmp/doc.html" $html

$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
$pdf = Join-Path $PSScriptRoot 'ai-capability-assessment.pdf'
Start-Process $edge -Wait -ArgumentList '--headless', '--disable-gpu', '--no-pdf-header-footer', "--user-data-dir=`"$tmp\edge`"", "--print-to-pdf=`"$pdf`"", "`"$tmp\doc.html`""
if (-not (Test-Path $pdf)) { throw 'O Edge não gerou o PDF' }
try { Remove-Item -Recurse -Force $tmp -ErrorAction Stop } catch { }
Write-Host "PDF gerado: $pdf"
