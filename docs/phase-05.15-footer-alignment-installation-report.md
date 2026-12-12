# Fase 05.15 — instalação do ajuste de alinhamento

**Instalação concluída e verificada. Jogo não iniciado.**
Operação concluída em 12/12/2026 às 00:54:27 −03:00 (03:54:27 UTC).
Substituição entre **duas compilações diferentes da versão 0.4.2**, identificadas
pelos hashes abaixo. Utilizado exclusivamente o binário aprovado da
[Fase 05.14](phase-05.14-footer-alignment-report.md), sem recompilação ou alteração de código.

## Origem, destino e identidades

Origem relativa ao repositório:

`artifacts/footer-alignment/build/bin/SmartWholesale/release/SmartWholesale.dll`

Origem absoluta: `<repo>\artifacts\footer-alignment\build\bin\SmartWholesale\release\SmartWholesale.dll`.
O caminho absoluto local completo está registrado em `preflight.json` e
`installation-result.json`, evitando versionar caminhos pessoais.

Destino:

`C:\Program Files (x86)\Steam\steamapps\common\Supermarket Simulator\BepInEx\plugins\SmartWholesale\SmartWholesale.dll`

| Identidade | Versão | Bytes | SHA-256 |
| --- | --- | ---: | --- |
| Destino anterior | 0.4.2, compilação anterior | 87.552 | `FE49151960D2228D8B2BD991A1F79D8AB548AA2318FA22A89BA694EB7D719997` |
| Backup exclusivo | 0.4.2, compilação anterior | 87.552 | `FE49151960D2228D8B2BD991A1F79D8AB548AA2318FA22A89BA694EB7D719997` |
| Origem aprovada | 0.4.2, alinhamento ajustado | 87.552 | `6791361EF040BC8EB8EEFBE90F620ED5AF3ED0B1DB1044EDC0BC0CA390A73AFD` |
| Destino após instalação | 0.4.2, alinhamento ajustado | 87.552 | `6791361EF040BC8EB8EEFBE90F620ED5AF3ED0B1DB1044EDC0BC0CA390A73AFD` |

Origem, destino anterior e backup tiveram existência, tamanho e hash conferidos,
incluindo nova conferência imediatamente antes da substituição. Origem, destino final
e backup foram novamente conferidos após a cópia. A versão é a mesma; o hash distingue
inequivocamente a compilação instalada.

## Backup e inventários completos

Diretório exclusivo, com timestamp UTC e GUID, fora da instalação e ignorado pelo Git:

`artifacts/phase05-15-install/20261212T035406Z-bd9b54d356164257be539eff4dd6861c/`

Backup nesse diretório:

`SmartWholesale-0.4.2-previous-946df8298d3640ce85eb3f5c6f6cdb83.dll`

Criado por cópia com sobrescrita desabilitada. Integridade confirmada antes e após
instalação pelo tamanho/hash da tabela. Backups anteriores não foram alterados,
removidos ou reorganizados. Nenhum backup foi colocado na pasta de plugins.

Evidências completas nesse mesmo diretório:

- `installation-before.json`: inventário completo anterior.
- `installation-after.json`: inventário completo posterior.
- `preflight.json`: caminhos completos, backup e identidades anteriores da configuração/Observer.
- `installation-result.json`: resultado consolidado, diferenças e verificações de processo.
- `workspace-before.json`: baseline dos arquivos versionáveis preexistentes do projeto.

Inventariados todos os arquivos sob a raiz da instalação, incluindo ocultos e
subdiretórios. Comparação por caminho relativo, SHA-256, tamanho e
LastWriteTimeUtc.Ticks. O inventário foi repetido antes da cópia para confirmar que
a instalação não havia mudado desde a preparação. Nenhuma falha de leitura ou
mudança durante a coleta foi encontrada.

| Resultado | Quantidade |
| --- | ---: |
| Arquivos antes | 588 |
| Arquivos depois | 588 |
| Preservados em hash, tamanho e data de modificação | **587** |
| Alterados | **1** |
| Adicionados | 0 |
| Removidos | 0 |

Única alteração: `BepInEx/plugins/SmartWholesale/SmartWholesale.dll`.
Todos os demais plugins, configurações, logs e arquivos do jogo na raiz inventariada
permaneceram intactos. Saves externos à instalação não foram acessados ou alterados;
o inventário não abrange todo o perfil do usuário.

## Observer e configurações

Observer, preservado em hash/tamanho/data:

- Caminho: `BepInEx/plugins/SmartWholesale.Observer/SmartWholesale.Observer.dll`.
- Bytes: **54.784**.
- SHA-256 antes/depois: `CDEE95E3B0FA12BF6DFCB987EBF172EAA8234DB549C4A739FE24423945895DE9`.
- LastWriteTimeUtc antes/depois: `2026-12-11T23:32:12.9562908Z`.

Configuração Smart Wholesale, preservada integralmente:

- Caminho: `BepInEx/config/smartwholesale.plugin.cfg`.
- Bytes: **5.540**.
- SHA-256 antes/depois: `4B460997E54104405AEC728C95A20096423F8BF307D71769024BAF992C67A7A3`.
- LastWriteTimeUtc antes/depois: `2026-12-12T03:40:15.8954702Z`.
- **Synchronization.PhysicalPurchases = true**, valor encontrado antes da operação e mantido.

Nenhuma configuração de qualquer plugin foi editada, migrada ou regravada.
Os valores acima representam o estado desta intervenção, sem assumir os hashes
históricos das fases anteriores.

## Processos, restrições e conclusão

Win32_Process foi consultado por nome de processo e caminho do executável, procurando
Supermarket ou qualquer executável sob a instalação. Nenhum processo do jogo foi
encontrado na verificação inicial, na preparação, antes da cópia ou após o inventário final.
Nenhuma operação iniciou, encerrou ou reiniciou o jogo.

Nenhuma pré-condição falhou; divergências ou problemas encontrados: **nenhum**.
Não houve modificação de fontes, recompilação, troca de outra DLL, edição de configuração,
save ou log, atualização de ferramenta/dependência, limpeza, commit ou push.
Os arquivos versionáveis preexistentes do workspace foram preservados; somente este
relatório foi acrescentado à documentação nesta fase.

**Critério de sucesso atendido:** compilação de alinhamento instalada com o hash obrigatório,
backup anterior íntegro e somente a DLL autorizada alterada na instalação.
Esta verificação comprova integridade da cópia, não a aparência em execução no Unity.
**Aguardar autorização explícita para validação visual em jogo.**
