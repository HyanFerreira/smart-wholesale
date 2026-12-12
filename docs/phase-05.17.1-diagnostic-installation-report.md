# Fase 05.17.1 — Instalação controlada da DLL diagnóstica

Em 12/12/2026, a candidata diagnóstica 0.4.2 da [Fase 05.17](phase-05.17-diagnostic-investigation.md) foi instalada no destino autorizado. O hash final corresponde ao artefato aprovado. A 0.4.2 funcional anterior foi preservada em um backup verificado fora da pasta de plugins.

## Pré-condições e origem

- A raiz foi resolvida pelo Git para o checkout `smart-wholesale`, com HEAD `4c1aaffd9b6f01c6c8d038658bb73ddb493a67e6`. O status inicial continha os relatórios 05.16 e 05.17 como arquivos não rastreados. Os 86 arquivos preexistentes inventariados foram reconferidos antes de acrescentar este relatório.
- `Win32_Process` foi consultado por nome e por caminho executável sob a instalação na preparação, antes do backup, imediatamente antes da substituição e após o inventário final. As quatro consultas retornaram zero correspondências do jogo.
- A inspeção de metadados das 19 DLLs em `BepInEx/plugins` encontrou uma única cópia carregável de Smart Wholesale pelo GUID `smartwholesale.plugin` e nome de assembly `SmartWholesale`. A cópia era o destino autorizado.
- A origem exclusiva foi `artifacts/phase05-17-diagnostics/6229da01e101471fa30ffe58fd7b20b9/SmartWholesale.dll`. O destino foi `GameDir/BepInEx/plugins/SmartWholesale/SmartWholesale.dll`. Candidata, destino funcional e backup foram reconferidos imediatamente antes da cópia.

## Identidades verificadas

| Arquivo | Bytes | SHA-256 |
| --- | ---: | --- |
| Candidata de origem e destino final | 97.280 | `1A63A39CF62709928667B4EEA4289E4879C3A882A5DD4224356E5C8C3A8655EE` |
| Destino funcional anterior e backup | 87.552 | `6791361EF040BC8EB8EEFBE90F620ED5AF3ED0B1DB1044EDC0BC0CA390A73AFD` |
| `SmartWholesale.Observer.dll`, antes e depois | 54.784 | `CDEE95E3B0FA12BF6DFCB987EBF172EAA8234DB549C4A739FE24423945895DE9` |
| `smartwholesale.plugin.cfg`, antes e depois | 5.540 | `32C482175D9070FA7F29F32D01F2C32E9D735E15FF5CCA0957954BB00E7D5343` |

O arquivo de configuração atual já tinha um hash diferente do registrado na Fase 05.17 quando esta intervenção começou. O hash atual, tamanho e data de modificação foram preservados durante toda a instalação. A causa da diferença histórica não foi investigada. `PhysicalPurchases` foi lido como `true` após a cópia.

Backup em [SmartWholesale-0.4.2-functional.dll](../artifacts/phase05-17-diagnostics/20261212T153221Z-66f45540c3f44441a7ac7bead3ab69f0/SmartWholesale-0.4.2-functional.dll). A pasta foi criada com timestamp UTC e GUID exclusivos. Nenhum backup anterior foi movido ou sobrescrito.

## Inventário comparativo

O inventário percorreu toda a raiz da instalação, inclusive arquivos ocultos e subdiretórios. A comparação usou caminhos relativos, SHA-256, tamanho e timestamp de última modificação em UTC, com precisão de ticks.

| Resultado | Arquivos |
| --- | ---: |
| Inventariados antes | 584 |
| Inventariados depois | 584 |
| Preservados em caminho, hash, tamanho e data | 583 |
| Modificados | 1 |
| Adicionados ou removidos | 0 |

A única diferença foi `BepInEx/plugins/SmartWholesale/SmartWholesale.dll`. Logs, Observer, configurações, demais plugins, dependências e arquivos do jogo contidos na raiz constam como preservados. Saves externos à raiz não foram acessados. O Steam e o jogo não foram iniciados, encerrados ou reiniciados. Nenhum teste, build, commit ou push foi realizado.

Evidências locais. [Pré-condições](../artifacts/phase05-17-diagnostics/20261212T153221Z-66f45540c3f44441a7ac7bead3ab69f0/preflight.json) · [Baseline do checkout](../artifacts/phase05-17-diagnostics/20261212T153221Z-66f45540c3f44441a7ac7bead3ab69f0/workspace-before.json) · [Inventário anterior](../artifacts/phase05-17-diagnostics/20261212T153221Z-66f45540c3f44441a7ac7bead3ab69f0/installation-before.json) · [Inventário posterior](../artifacts/phase05-17-diagnostics/20261212T153221Z-66f45540c3f44441a7ac7bead3ab69f0/installation-after.json) · [Diferença](../artifacts/phase05-17-diagnostics/20261212T153221Z-66f45540c3f44441a7ac7bead3ab69f0/installation-diff.json) · [Resultado verificado](../artifacts/phase05-17-diagnostics/20261212T153221Z-66f45540c3f44441a7ac7bead3ab69f0/installation-result.json)

## Preparação de uma sessão futura

Após autorização explícita, selecionar um ProductID positivo conferido para um produto que tenha, de preferência, dois slots etiquetados. Os IDs históricos 139 e 24 ficam sem seleção nesta etapa. O procedimento abaixo destina-se a uma sessão futura. Se o Steam estiver aberto nesse momento, o usuário deverá fechá-lo pelo menu **Steam → Sair** antes de executar o comando, para que o jogo seja iniciado por uma nova instância do Steam com o ambiente correto.

```powershell
$productId = 0
$inputId = Read-Host 'ProductID positivo do produto selecionado'
if (-not [int]::TryParse($inputId, [ref]$productId) -or $productId -le 0) {
    throw 'Informe um ProductID positivo.'
}
if (Get-Process -Name steam -ErrorAction SilentlyContinue) {
    throw 'Feche o Steam pelo menu Steam > Sair antes de continuar.'
}
$steamExe = (Get-ItemProperty -LiteralPath 'HKCU:\Software\Valve\Steam' -Name SteamExe).SteamExe
$startInfo = [System.Diagnostics.ProcessStartInfo]::new($steamExe)
$startInfo.UseShellExecute = $false
$startInfo.EnvironmentVariables['SMART_WHOLESALE_DIAG_PRODUCT'] =
    $productId.ToString([System.Globalization.CultureInfo]::InvariantCulture)
[void][System.Diagnostics.Process]::Start($startInfo)
```

A variável é enviada somente ao novo processo Steam e pode ser herdada pelo jogo aberto a partir dele. O comando não grava variáveis de usuário ou de máquina e não inicia o jogo. Na etapa autorizada, abrir o jogo pela biblioteca do Steam e conferir no log `[SW-DIAG] armed product=<ID>`. O marcador comprova que o processo recebeu a variável. A janela diagnóstica encerra automaticamente após 240 segundos de tempo não escalado, 256 transições ou falha de coleta.

**Estado final:** candidata instalada e backup íntegro. A variável não foi definida nesta fase. A seleção do produto, a preparação da sessão e os testes manuais aguardam autorização.
