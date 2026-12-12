# Fase 05.18 — Correção da validação do índice de estoque

A compilação funcional 0.4.2 aceita slots etiquetados e comprovadamente vazios que o jogo omite do índice operacional. O caso reproduzido com Cola Refrigerante agora publica `(0/4)` nos checks de regressão. A candidata está disponível para revisão e a validação em jogo permanece pendente.

## 1. Causa raiz confirmada

Na Fase 05.17.3, a retirada da caixa UID 184 deixou o rack 7, slot 2, ativo, etiquetado e atribuído ao ProductID 73. No frame 1455, a visita física, a enumeração por etiqueta e o índice tinham os slots 2 e 3. O Observer registrou a interação com a caixa no frame 6289. No frame 6634, só o slot 3 aparecia no índice, enquanto a visita e a enumeração por etiqueta preservavam ambos. A leitura tinha zero caixas, quatro posições de capacidade e `IndexMismatch`. No frame 9062, a HUD mostrou o traço com `1x` no carrinho. [Relatório da reprodução](../artifacts/phase05-17-diagnostics/20261212T160406Z-repro73-bc35ca8cea3d462b8954fa78a9d280cb/session-analysis.md) · [Comparação por identidade](../artifacts/phase05-17-diagnostics/20261212T160406Z-repro73-bc35ca8cea3d462b8954fa78a9d280cb/comparison.json) · [Manifesto verificado](../artifacts/phase05-17-diagnostics/20261212T160406Z-repro73-bc35ca8cea3d462b8954fa78a9d280cb/sha256-manifest.json)

No `GameAssembly.dll` examinado na Fase 05.17, `RackSlot.RemoveBox(Box)` verifica `BoxCount` em `0x7E350A`. No ramo vazio, chama `RackSlotData.Clear()` em `0x7E3522`, que limpa os registros e redefine `BoxID`, preservando `ProductID`. Em seguida chama `RackManager.RemoveRackSlot(int,RackSlot)` em `0x7E3555`, usando o ProductID preservado. Esse encadeamento explica o estado observado. O instante exato da chamada interna de remoção do índice não foi instrumentado na execução. [Rastreamento nativo](phase-05.17-diagnostic-investigation.md#4-operações-nativas-e-condições-de-divergência)

## 2. Fluxo anterior

1. `HudBehaviour.ReadAndRefresh` obtém a projeção do carrinho e chama `WarehouseReader.Tick`. O leitor reutiliza o ciclo de 2 s de tempo não escalado e amostra racks e slots ativos, com identidade, `OwnRack`, `HasLabel` e `ProductID` validados. A contagem física usa os registros de caixa e seus UIDs. `InventoryManager.GetSlotBoxCapacity` fornece a capacidade de cada slot atribuído. [Ciclo da HUD](../src/SmartWholesale/HudBehaviour.cs#L179) · [Leitor](../src/SmartWholesale/WarehouseReader.cs#L47)
2. O leitor anterior exigia `SetEquals` entre a visita e `GetAllRackslotsWithLabel(id)` e, separadamente, entre a visita e `RackManager.RackSlots[id]`. A segunda igualdade confundia atribuição física com presença no índice operacional. Ela descartava a leitura de `(0/4)` mesmo com etiqueta, capacidade e contagem válidas.
3. `WarehouseStock.From` publica apenas candidatos consistentes com ao menos um slot atribuído. A projeção fica no cache por produto e `ShoppingHud.Refresh` aplica o texto e a cor quando `WarehouseStock.SameAs` detecta mudança. Isso independe da quantidade solicitada. [Publicação](../src/SmartWholesale/WarehouseStock.cs#L12) · [Atualização visual](../src/SmartWholesale/ShoppingHud.cs#L196)

## 3. Estratégia

`WarehouseAudit` registra, por identidade de slot físico, se a omissão do índice pode ser aceita. A comparação da enumeração nativa por etiqueta continua exigindo igualdade exata com a visita válida. A comparação operacional exige que cada entrada seja única e pertença à visita válida do produto, e que todo slot ocupado ou com vazio incerto esteja presente. Um slot só pode faltar quando a contagem nativa e a contagem bruta de registros são ambas zero, a lista é legível, o recorte auditado está vazio e a capacidade é válida.

O leitor preserva entradas repetidas e usa identidade zero para uma referência nula, para que a auditoria rejeite ambas. Mantém a checagem de rack, atividade, identidade de slot e dados, e rejeita duplicação física ambígua. Chave ausente em um dicionário nativo válido equivale a uma lista vazia. Dicionário ou valor de lista nulo continua sendo erro de leitura. A verificação é local aos IDs consultados no carrinho. Entradas associadas a outro produto ou fora do recorte físico são rejeitadas quando encontradas no índice do ID consultado.

## 4. Arquivos e métodos

| Arquivo | Alteração |
| --- | --- |
| [WarehouseReader.cs](../src/SmartWholesale/WarehouseReader.cs#L70) | `Sample` passa identidade física e contagem bruta a `AddSlot`. `ReadSlotIndex` captura entradas sem descartar nulls ou duplicatas. `Clear` limpa também os dados de auditoria deslocados para o acumulador. |
| [WarehouseAudit.cs](../src/SmartWholesale/WarehouseAudit.cs#L81) | `ValidateSlotIndex` aplica a regra por fonte. `AddSlot` exige evidência positiva de vazio para permitir omissão. `Clear` e `Reset` reiniciam os dados transitórios. |
| [Program.cs dos checks](../tests/SmartWholesale.Checks/Program.cs#L233) | Sete checks de regressão usam a auditoria real, `WarehouseStock.From`, a projeção do carrinho e o cache em transições sucessivas. |
| Este relatório | Evidência, validações, artefatos e pendências da fase. |

O [diff completo](../artifacts/phase05-18/20261212T161018Z-6bd50ce4967c413892ef38e5539e340e/phase-05.18-full.diff) inclui os três arquivos de código e teste e a adição deste relatório. Os arquivos da HUD, do carrinho, da sincronização e do Observer ficaram fora do diff.

## 5. Comportamento esperado

| Estado verificado | Antes | Candidata |
| --- | --- | --- |
| Dois slots etiquetados presentes no índice, com uma caixa | `(1/4)` | `(1/4)` |
| Última caixa retirada do slot 2, índice com slot 3, ambas as etiquetas válidas | `—` com `IndexMismatch` | `(0/4)` |
| Slot etiquetado e ocupado sem entrada indexada | `—` | `—` com `IndexMismatch` |
| Slot vazio desatribuído e sem entrada indexada, outro slot válido | Capacidade do slot restante | `(0/2)` no caso de teste |

A quantidade solicitada permanece `1x` na reprodução. A mesma regra vale para um produto com um único slot e para posições de vários racks. Caixa parcial continua ocupando uma posição física.

## 6. Slots vazios e lotação

`BoxCount=0` sozinho é insuficiente. A lista de registros precisa estar disponível e seu tamanho bruto também precisa ser zero. Isso impede que um registro descartado por uma falha de leitura seja interpretado como um slot vazio. A capacidade continua sendo somada individualmente em `WarehouseAudit.AddSlot`. A disponibilidade ainda depende das demais flags de integridade e da validação de categoria.

## 7. Etiquetas, reposição e ciclo de vida

Quando a etiqueta de um slot vazio é removida, a próxima visita deixa de atribuir o slot ao produto. Sua capacidade sai do total. Reatribuir a etiqueta permite contabilizar de novo a capacidade quando as duas enumerações concordam. Ao repor uma caixa, o slot volta a exigir entrada no índice. Estoque sem etiqueta ou uma entrada indexada obsoleta mantém a indisponibilidade enquanto houver uma inconsistência.

A visita reconstrói sua projeção a cada amostra, sem persistir atribuições entre sessões. O cache e a publicação continuam seguindo o ciclo existente. O mesmo leitor atualiza o estoque com carrinho estável, e a HUD aplica o valor quando está elegível. Nenhum timer, hook, reconstrução do índice ou escrita nativa foi acrescentado.

## 8. Testes realizados

- **57 checks de carrinho, HUD e estoque**, incluindo 7 novos. Cobrem dois slots ocupados, vazio presente ou ausente do índice, retirada da última caixa, soma de capacidades entre racks, remoção e recolocação de etiqueta, reposição, associação a outro ID, ausência de slot ocupado, null, duplicatas, contagem inconclusiva e independência da quantidade solicitada.
- **65 checks de sincronização** e **22 checks do Observer** aprovados.
- O teste de transição falhou primeiro com a regra de igualdade anterior, com a mensagem `Expected (0/4), got —`. As execuções finais usaram diretamente as DLLs de checks do diretório novo.
- `git diff --check` passou. A revisão independente confirmou as relações entre conjuntos e levou a exigir contagem bruta zero explícita. A revisão final conferiu o diff e o caminho `Sample → ValidateSlotIndex → WarehouseStock.From`.

[Falha de regressão antes da regra nova](../artifacts/phase05-18/20261212T161018Z-6bd50ce4967c413892ef38e5539e340e/checks-red.txt) · [Checks de carrinho, HUD e estoque](../artifacts/phase05-18/20261212T161018Z-6bd50ce4967c413892ef38e5539e340e/SmartWholesale.Checks.txt) · [Sincronização](../artifacts/phase05-18/20261212T161018Z-6bd50ce4967c413892ef38e5539e340e/SmartWholesale.Sync.Checks.txt) · [Observer](../artifacts/phase05-18/20261212T161018Z-6bd50ce4967c413892ef38e5539e340e/SmartWholesale.Observer.Checks.txt)

## 9. Builds

| Configuração | Bytes | SHA-256 |
| --- | ---: | --- |
| [Debug](../artifacts/phase05-18/20261212T161018Z-6bd50ce4967c413892ef38e5539e340e/build/bin/SmartWholesale/debug/SmartWholesale.dll) | 93.696 | `03ACD1C9EB594CC750303D403ED757B3B44572C5863DDD3CCC7D09E8714B8BF1` |
| [Release](../artifacts/phase05-18/20261212T161018Z-6bd50ce4967c413892ef38e5539e340e/build/bin/SmartWholesale/release/SmartWholesale.dll) | 88.064 | `E07224606E44C149C7D9ACFEA717A30F9EBE648422CBBA2ABF05511BDB9A632F` |

Debug e Release foram compilados no diretório exclusivo da fase, ambos com zero avisos e zero erros. A versão e os metadados de assembly existentes foram mantidos em 0.4.2 e 0.4.2.0. O SHA-256 distingue esta candidata das compilações anteriores.

## 10. Auditoria IL

`scripts/Test-Plugin.ps1` passou, incluindo as 34 assinaturas de hooks existentes, as guardas da HUD, o executor único de redução e a ausência de novas operações nativas de escrita. A comparação com a 0.4.2 funcional anterior encontrou IL idêntico em **345 métodos** fora da validação de estoque, incluindo entrada do plugin, HUD, carrinho e sincronização. O IL de `WarehouseReader.Tick` e `ReadHeldBoxes` também é idêntico. A superfície de assinaturas nativas chamada pelo leitor permaneceu igual. Foram verificadas as assinaturas do registro de racks, atividade e ownership, dados/ID/etiqueta, contagem de caixas, capacidade por slot e ambos os índices. O IL de `Sample` confirma igualdade estrita por etiqueta e tolerância somente no índice operacional.

[Auditoria do plugin](../artifacts/phase05-18/20261212T161018Z-6bd50ce4967c413892ef38e5539e340e/il-test-plugin.txt) · [Comparação com a 0.4.2 funcional](../artifacts/phase05-18/20261212T161018Z-6bd50ce4967c413892ef38e5539e340e/il-stock-comparison.txt)

## 11. Preservação e validação em jogo

A DLL diagnóstica instalada, o backup funcional e o Observer foram conferidos pelos hashes de entrada. A configuração foi comparada ao baseline desta fase. As capturas anteriores verificadas permaneceram intactas. Nenhuma DLL foi instalada e o jogo não foi iniciado ou manipulado nesta fase.

Os checks exercitam a auditoria e a publicação gerenciada. Os ramos de leitura das coleções IL2CPP, incluindo chave ausente versus valor nulo, e a conexão ao ciclo da HUD foram verificados por código e IL. Uma sessão autorizada deve repetir a retirada da última caixa com o ProductID 73 e conferir `(1/4) → (0/4)`, carrinho em `1x`, retorno da HUD após soltar a caixa, retirada da etiqueta vazia, reatribuição e reposição. Também permanece pendente confirmar esses caminhos nativos para produtos com múltiplos racks e nas transições de scanner, tablet e sacola.
