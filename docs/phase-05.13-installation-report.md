# Fase 05.13 — instalação controlada da Smart Wholesale 0.4.2

**Resultado: instalação concluída e integridade verificada. Jogo não iniciado.**
Operação de 12/12/2026, concluída às 00:38:39 −03:00 (03:38:39 UTC).
Transição da DLL instalada **0.4.1 → 0.4.2**, usando exclusivamente o binário aprovado
na [finalização de versionamento](phase-05.12-versioning-0.4.2.md).
Nenhuma edição de código ou recompilação nesta fase.

## 1. Pré-condições e procedimento

- Consulta Win32_Process confirmou ausência de processo com nome Supermarket ou executável
  dentro da instalação, antes da preparação. A primeira consulta foi negada pelo sandbox;
  repetida fora dele com aprovação, teve sucesso. Nenhuma DLL foi substituída nessa etapa.
- Origem existente, exatamente 87.552 bytes e SHA-256 aprovado.
- DLL instalada anterior existente, 85.504 bytes e SHA-256 esperado da 0.4.1.
- Inventário completo anterior registrado, incluindo arquivos ocultos e todos os subdiretórios.
- Backup exclusivo criado fora da instalação, com cópia que recusa sobrescrever arquivo existente;
  tamanho e hash conferidos antes de qualquer substituição.
- Configuração e Observer presentes. Valor atual de PhysicalPurchases registrado como **true**.
- Antes da cópia, origem, destino e backup foram reconferidos, e novo inventário completo
  confirmou ausência de mudanças desde a preparação. Processos foram novamente consultados,
  inclusive imediatamente antes da cópia.
- Executada uma única escrita na instalação: substituição de SmartWholesale.dll.
- Após a cópia, conferidos destino, origem, backup, inventário completo e ausência de processo do jogo.

Nenhuma pré-condição de instalação falhou e nenhuma divergência de integridade foi encontrada.

## 2. Origem, destino, hashes e tamanhos

Origem relativa à raiz do repositório (`<repo>`):

`artifacts/hud-lifecycle/build/bin/SmartWholesale/release/SmartWholesale.dll`

Origem a partir de `<repo>`:

`<repo>\artifacts\hud-lifecycle\build\bin\SmartWholesale\release\SmartWholesale.dll`

Destino:

`C:\Program Files (x86)\Steam\steamapps\common\Supermarket Simulator\BepInEx\plugins\SmartWholesale\SmartWholesale.dll`

| Arquivo / etapa | Versão | Bytes | SHA-256 |
| --- | --- | ---: | --- |
| Destino antes | 0.4.1 | 85.504 | `933F1CC4F0C91F164F76521DB97D7AAC1A0B66DBD88702971D93CF5D32A15CA9` |
| Backup exclusivo, antes e após instalação | 0.4.1 | 85.504 | `933F1CC4F0C91F164F76521DB97D7AAC1A0B66DBD88702971D93CF5D32A15CA9` |
| Origem aprovada, antes e após cópia | 0.4.2 | 87.552 | `FE49151960D2228D8B2BD991A1F79D8AB548AA2318FA22A89BA694EB7D719997` |
| Destino instalado | 0.4.2 | 87.552 | `FE49151960D2228D8B2BD991A1F79D8AB548AA2318FA22A89BA694EB7D719997` |

As versões são identificadas pelos binários aprovados e seus hashes exatos. Metadados
0.4.2 / AssemblyVersion e FileVersion 0.4.2.0 foram auditados na fase anterior;
a identidade byte a byte do destino confirma a instalação desse mesmo artefato.

LastWriteTimeUtc da DLL antes: `2026-12-12T02:30:53.4250051Z`.
Depois: `2026-12-12T03:32:34.0877317Z`, preservado da origem compilada.
Essa data de modificação não é o horário da instalação.

## 3. Backup e evidências completas

Diretório exclusivo de evidências, ignorado pelo Git:

`artifacts/phase05-13-install/20261212T033715Z-195a5ae9cdcb494b810540b560971ebb/`

Backup da DLL 0.4.1 nesse diretório:

`SmartWholesale-0.4.1-7931fd54ebfa45b2acee12a43f9399e5.dll`

Integridade verificada pelo hash e tamanho da tabela acima. Nenhum backup anterior foi
sobrescrito, excluído ou reorganizado. Nenhum backup foi colocado na pasta de plugins.

Arquivos de evidência nesse mesmo diretório:

- [installation-before.json](../artifacts/phase05-13-install/20261212T033715Z-195a5ae9cdcb494b810540b560971ebb/installation-before.json): inventário completo anterior.
- [installation-after.json](../artifacts/phase05-13-install/20261212T033715Z-195a5ae9cdcb494b810540b560971ebb/installation-after.json): inventário completo posterior.
- `preflight.json`: caminhos absolutos locais, backup, configuração e Observer anteriores.
- `installation-result.json`: resultado, hashes, contagens, caminho alterado e estado dos processos.
- `workspace-before.json`: hashes dos 81 arquivos versionáveis preexistentes do projeto.

Hashes dos inventários completos:

| Inventário | SHA-256 |
| --- | --- |
| Antes | `A44466C28B8DBB10770FF3A8C67E8E53BE4F37F820CE9DE0E19232BCADEEB4C0` |
| Depois | `2989064CBC55540503EECE9B074A682F5D9928733D3C4F0DC5E094848A5D3AB5` |

## 4. Comparação da instalação

Todos os arquivos foram comparados por caminho relativo, SHA-256, tamanho e
LastWriteTimeUtc.Ticks. Falha de leitura ou mudança de tamanho/data durante a coleta
interromperia o procedimento; nenhuma ocorreu.

| Verificação | Resultado |
| --- | ---: |
| Arquivos antes | 588 |
| Arquivos depois | 588 |
| Preservados em hash, tamanho e data de modificação | 587 |
| Alterados | **1** |
| Adicionados | 0 |
| Removidos | 0 |

Único caminho alterado: `BepInEx/plugins/SmartWholesale/SmartWholesale.dll`.
Todos os demais plugins, bibliotecas, configurações, logs e arquivos sob a raiz da
instalação permaneceram idênticos nos critérios comparados. Saves externos à instalação
não foram acessados ou alterados; o inventário não abrange todo o perfil do usuário.

## 5. Observer e configurações

Observer preservado integralmente:

`BepInEx/plugins/SmartWholesale.Observer/SmartWholesale.Observer.dll`

- Bytes antes/depois: **54.784**.
- SHA-256 antes/depois: `CDEE95E3B0FA12BF6DFCB987EBF172EAA8234DB549C4A739FE24423945895DE9`.
- LastWriteTimeUtc antes/depois: `2026-12-11T23:32:12.9562908Z`.

Configuração preservada integralmente:

`BepInEx/config/smartwholesale.plugin.cfg`

- Bytes antes/depois: **5.503**.
- SHA-256 antes/depois: `A8085FB0694FA53581BB54B37387BE15A80BE856B46430AC9612D1D047FB50FE`.
- LastWriteTimeUtc antes/depois: `2026-12-12T03:35:23.0459512Z`.
- **Synchronization.PhysicalPurchases = true**, valor já existente antes da operação.

Nenhuma opção foi habilitada/desabilitada e nenhuma configuração foi regravada.
O valor atual foi preservado sem assumir o valor histórico de fases anteriores.

## 6. Estado final e limites

Após a instalação e o inventário final, Win32_Process confirmou novamente ausência de
processo do jogo. O jogo não foi iniciado, encerrado ou reiniciado pelo agente.
Os 81 arquivos versionáveis preexistentes do workspace mantiveram seus hashes; somente
este relatório foi acrescentado à documentação. Nenhuma alteração de código, build,
atualização de ferramenta/dependência, limpeza de arquivos, commit ou push foi executado.

**Critério de sucesso atendido:** 0.4.2 instalada com tamanho/hash aprovados, backup íntegro
da 0.4.1 e todos os demais 587 arquivos da instalação intactos. Divergências: **nenhuma**.

Esta é uma validação de integridade da instalação; não comprova carregamento ou
comportamento da HUD no Unity. **Aguardar autorização explícita para iniciar o jogo.**
