# Fase 05.11 — instalação controlada da Smart Wholesale 0.4.1

**Resultado: instalação concluída e validada. Jogo não iniciado.**
Operação de11/12/2026, aproximadamente23:41−03:00 (12/12/2026 02:41 UTC).
Transição da DLL instalada0.4.0 para o binário isolado0.4.1 já aprovado.
Nenhuma recompilação, alteração de código ou uso de DLL alternativa.

## 1. Verificações anteriores à substituição

- Nenhum processo com nome Supermarket ou executável dentro da instalação foi encontrado
  via Win32_Process nas verificações inicial e imediatamente anterior à cópia.
- Origem existente, exatamente85.504 bytes e SHA-256 esperado.
- DLL instalada anterior com SHA-256 exato da0.4.0 aprovada,84.480 bytes.
- Configuração contém uma única chave PhysicalPurchases na seçãoSynchronization, com
  valorfalse. O arquivo não foi editado nem recriado.
- Inventário completo da instalação coletado antes da operação e backup exclusivo
  conferido por hash antes de substituir o destino.
- Nenhuma pré-condição falhou; não houve divergência ou problema identificado.

## 2. Caminhos, hashes e tamanhos

Origem obrigatória, relativa ao repositório:

`artifacts/phase05-10/build/bin/SmartWholesale/release/SmartWholesale.dll`

Origem a partir da raiz local do repositório (`<repo>`):

`<repo>\artifacts\phase05-10\build\bin\SmartWholesale\release\SmartWholesale.dll`

Destino:

`C:\Program Files (x86)\Steam\steamapps\common\Supermarket Simulator\BepInEx\plugins\SmartWholesale\SmartWholesale.dll`

| Arquivo / etapa | Versão | Bytes | SHA-256 |
| --- | --- | ---: | --- |
|Destino antes |0.4.0 |84.480 |`A495691A549F158B647619F5DFC5E31659892BC35FC01056E9A171BF155FC99A` |
|Backup da DLL anterior |0.4.0 |84.480 |`A495691A549F158B647619F5DFC5E31659892BC35FC01056E9A171BF155FC99A` |
|Origem isolada, antes e após cópia |0.4.1 |85.504 |`933F1CC4F0C91F164F76521DB97D7AAC1A0B66DBD88702971D93CF5D32A15CA9` |
|Destino instalado |0.4.1 |85.504 |`933F1CC4F0C91F164F76521DB97D7AAC1A0B66DBD88702971D93CF5D32A15CA9` |

Data de modificação da DLL instalada, preservada da origem:
12/12/2026 02:30:53.4250051 UTC, equivalente a11/12/2026 23:30:53.4250051−03:00.
Essa é a modificação do binário compilado, não o horário exato da cópia.

## 3. Backup exclusivo

Pasta de evidências nova, ignorada pelo Git:

`artifacts/phase05-11-install/20261212T024123Z-6f0f750780ff49069cbf6a14aa6c7de6/`

Backup da0.4.0:

`SmartWholesale-0.4.0-20261212T024123Z-6f0f750780ff49069cbf6a14aa6c7de6.dll`

O nome contém data/horaUTC e GUID. A criação usou cópia sem permissão de sobrescrever
destino existente; o hash do backup foi conferido antes da substituição e novamente
ao finalizar. Backups anteriores não foram excluídos, sobrescritos ou reorganizados.
Nenhum backup foi colocado na pasta de plugins para evitar carregamento duplicado.

## 4. Inventário antes/depois e integridade

Todos os arquivos sob a raiz da instalação, inclusive ocultos e subdiretórios, foram
comparados por caminho relativo, SHA-256, tamanho e LastWriteTimeUtc.Ticks.

| Verificação | Resultado |
| --- | ---: |
|Arquivos antes |580 |
|Arquivos depois |580 |
|Arquivos intactos em hash/tamanho/modificação |579 |
|Arquivos alterados |1 |
|Arquivos adicionados à instalação |0 |
|Arquivos removidos da instalação |0 |

Único caminho alterado:

`BepInEx/plugins/SmartWholesale/SmartWholesale.dll`

Arquivos de evidência na pasta exclusiva acima:

- `installation-before.json`: inventário anterior completo.
- `installation-after.json`: inventário posterior completo.
- `installation-result.json`: hashes, contagens, caminhos, processo e resultado consolidado.

A comparação comprova a preservação do Observer, demais plugins, configurações, logs e
arquivos do jogo existentes nessa raiz. Saves externos à instalação não foram acessados
ou alterados; não se afirma inventário de todo o perfil do usuário.

## 5. Observer e configurações

Observer instalado preservado, sem substituição/remoção:

`BepInEx/plugins/SmartWholesale.Observer/SmartWholesale.Observer.dll`

SHA-256 inalterado:
`CDEE95E3B0FA12BF6DFCB987EBF172EAA8234DB549C4A739FE24423945895DE9`.

Smart Wholesale cfg preservado integralmente:

`BepInEx/config/smartwholesale.plugin.cfg`

SHA-256 anterior/posterior:
`5B015271EB8A6ECE157E2552049530A7A057F3F262AE3F1DE07219A761837E08`.

**Synchronization.PhysicalPurchases = false** antes da cópia; o arquivo permaneceu
idêntico depois. Nenhuma opção foi ativada, nenhuma migração/regravação foi executada e
nenhuma configuração de outro mod mudou. O carregamento futuro da DLL ainda não foi testado.

## 6. Encerramento e limites

Nenhum processo do jogo foi encontrado novamente após instalação e inventário final.
O Codex não iniciou, encerrou, reiniciou ou interagiu com o jogo. Nenhuma compra/teste em
jogo, edição de save/log, atualização de ferramenta/dependência, limpeza, commit ou push.
HEAD permanece `f8b342593b72b66146b025c6511d02b9c9a30285`.

**Critério de instalação atendido:** somente a DLL do Smart Wholesale foi substituída;
hash e tamanho do destino coincidem com a origem isolada aprovada; todos os demais579
arquivos da instalação permaneceram intactos.

Esta validação é de integridade da instalação, não de execução da0.4.1 no Unity.
**Aguardar autorização explícita do usuário para iniciar o jogo e a validação manual.**
