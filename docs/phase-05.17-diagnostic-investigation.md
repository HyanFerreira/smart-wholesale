# Fase 05.17 — Investigação correlacionada do estoque, carrinho e HUD

## 1. Resumo executivo

O binário nativo confirma **um caminho que deixa um slot vazio etiquetado fora do índice**. Ao retirar a última caixa por `RackSlot.RemoveBox(Box)`, o ramo de contagem zero chama `RackSlotData.Clear()`, que esvazia os registros e redefine `BoxID`, preservando `ProductID`. Em seguida, `RackManager.RemoveRackSlot(int,RackSlot)` tenta retirar o slot da lista indexada pelo produto ainda atribuído. A rotina de pedidos de atacado tem uma sequência equivalente no ramo em que esvazia o slot. O caminho explica a geometria do incidente de 05.16. A operação que criou a divergência nos slots da sessão histórica ainda não foi observada.

Para o **6 × 7**, `MarketShoppingCart.CartData` e `CartManager.CartData` convergem no mesmo campo do singleton em condições normais. O total 7 estava de fato no modelo nativo nas duas leituras históricas correspondentes. A tela nativa, o tablet e a HUD atualizam widgets por caminhos distintos. O log disponível não contém as três apresentações correlacionadas e as capturas não têm vínculo de frame com os estados do modelo.

Foi preparada uma DLL diagnóstica **opt-in**, em cópia isolada, com registros de transições em intervalos já usados pelo plugin. Ela coleta os conjuntos, a projeção e o estado do TMP, sem instalar hooks. A instalação permanece com a 0.4.2 aprovada. A reprodução em jogo e o encerramento das conclusões dependentes dela aguardam autorização.

## 2. Estado inicial e hashes

Raiz resolvida por `git rev-parse --show-toplevel`, no checkout `smart-wholesale`, ramo `foundation/phase-01`, HEAD `4c1aaff`. O único item de `git status --porcelain=v1 --untracked-files=all` era `?? docs/phase-05.16-cart-hud-indicator-audit.md`. Os diffs do index e da árvore dos arquivos rastreados estavam vazios. A [auditoria anterior](phase-05.16-cart-hud-indicator-audit.md) foi lida integralmente e preservada.

O [baseline](../artifacts/phase05-17-diagnostics/6229da01e101471fa30ffe58fd7b20b9/baseline.json) registra o HEAD completo, status, index, SHA-256 e tamanho de cada arquivo rastreado ou não ignorado no checkout. A cópia isolada foi construída a partir dos bytes locais e cada cópia foi validada contra esse inventário. Os artefatos antigos foram usados como ferramentas ou referência somente de leitura.

| Arquivo local à instalação | Bytes | SHA-256 inicial e final |
| --- | ---: | --- |
| `BepInEx/plugins/SmartWholesale/SmartWholesale.dll` | 87.552 | `6791361EF040BC8EB8EEFBE90F620ED5AF3ED0B1DB1044EDC0BC0CA390A73AFD` |
| `BepInEx/plugins/SmartWholesale.Observer/SmartWholesale.Observer.dll` | 54.784 | `CDEE95E3B0FA12BF6DFCB987EBF172EAA8234DB549C4A739FE24423945895DE9` |
| `BepInEx/config/smartwholesale.plugin.cfg` | 5.540 | `4B460997E54104405AEC728C95A20096423F8BF307D71769024BAF992C67A7A3` |
| `BepInEx/interop/Assembly-CSharp.dll` | 11.423.744 | `7B02586E028541DB4A793D22C8C82246831A644BC7A34253B85E42300951BA33` |
| `GameAssembly.dll` | 82.208.768 | `B24E369FFE86433C198672A5E7A856D7C993BD941D5DB0F8EEDBFD2A4B66DC45` |

O baseline inclui também os dois bancos de endereços e referências cruzadas do interop. O log ativo foi lido com compartilhamento em modo de leitura. A sessão do jogo seguiu sob controle do usuário.

## 3. Evidências do estoque

| Origem | Critério observado | O que conferir em jogo |
| --- | --- | --- |
| Visita física | `WarehouseReader.Sample` valida rack ativo, fora de posicionamento, slot ativo, ownership, identidades e `HasLabel` com `RackSlotData.ProductID`. As capacidades são obtidas por slot e a auditoria reconcilia registros com `BoxCount`. | Conjunto de ponteiros de slots em `physical`, detalhes da visita original e `Problems`. |
| Enumeração nativa | `GetAllRackslotsWithLabel(int)` (`0x0600353B`, RVA `0x714630`) constrói lista temporária, percorre os racks e seus slots e compara o campo `ProductID` ao argumento em `0x714859`. O trecho comparado não aplica os filtros explícitos de atividade, colocação e ownership usados pelo plugin. | Identidades em `labels`. Um rack inativo/em movimento pode produzir diferença própria nessa comparação. |
| Índice operacional | Rotas nativas alteram `RackManager.RackSlots` separadamente do campo `ProductID`. A HUD compara a identidade de cada registro existente ao conjunto físico via `SetEquals`. | Identidades em `index`, ordem bruta, null, ausência de chave, repetições e atribuições trocadas. |

O log local ainda contém o prefixo da sessão auditada. Linhas 1501 e 1558 confirmam `assignedSlots=2`, `RackSlotsIndexRaw=1`, `IndexMismatch` e `HUD=—` para os IDs 139 e 24. No ID 139, a linha 1599 mostra um slot atribuído, uma entrada no índice, `Problems=None` e `(0/2)`. A recuperação reaparece em 1804, 1855, 1920 e 1939. A deduplicação do log impede calcular a duração exata da divergência por silêncio entre os registros. Os ponteiros antigos e a equivalência do conjunto por etiqueta durante as amostras inválidas não foram registrados. [WarehouseReader.Sample](../src/SmartWholesale/WarehouseReader.cs#L97)

## 4. Operações nativas e condições de divergência

Os tokens são do wrapper IL2CPP e os endereços são RVAs do corpo nativo. A tabela distingue o ramo examinado da execução histórica. O [resumo de referências](../artifacts/phase05-17-diagnostics/6229da01e101471fa30ffe58fd7b20b9/native-xref-summary.txt) preserva as assinaturas e os locais de chamada, sem distribuir o binário do jogo.

| Método | Rastreio estático | Estado que pode produzir |
| --- | --- | --- |
| `RackSlot.RemoveBox(Box)`, `0x060049ED`, RVA `0x7E3290` | Após retirar o registro, `get_BoxCount` em `0x7E350A`. Se a contagem for positiva, o salto em `0x7E3511` evita o clear e a remoção do índice. Se for zero, chama `RackSlotData.Clear` em `0x7E3522`, carrega o ID preservado em `0x7E3549` e chama `RemoveRackSlot` em `0x7E3555`. `TakeBoxFromRack` chama esse método em `0x7E50BB`. | Slot ainda atribuído, vazio, porém retirado do índice se havia entrada para removê-lo. A divergência pode sobreviver ao retorno e às próximas amostras. |
| `RackSlotData.Clear()`, `0x0600175D`, RVA `0xB4DEB0` | Zera a contagem da lista, avança sua versão, limpa o array quando havia registros e grava `-1` em `+0x1C` (`BoxID`). `Setup(int,int)` em `0xB4EB40` distingue os offsets `+0x18` e `+0x1C`. `RackSlot.get_HasLabel` (`0x7E5D50`) testa `ProductID > 0` no primeiro. | Caixas removidas com a atribuição ainda presente. A chamada isolada não limpa o índice nem a etiqueta. |
| `RackSlot.WholesaleOrderRemoveProductFromBox(int)`, RVA `0x7E53C0` | Se ficar sem caixas, `Clear` em `0x7E59F6`, leitura do ID em `0x7E5A1B`, `RemoveRackSlot` em `0x7E5A21` e `UpdateRackedBoxDatas` em `0x7E5A2B`. | Outra origem possível para slot vazio ainda atribuído e fora do índice. |
| `RackManager.RemoveRackSlot(int,RackSlot)`, `0x06003534`, RVA `0x7171E0` | Busca pela chave do argumento em `0x717257`, tenta remover o slot da lista em `0x717274` e retira a chave se a lista ficar vazia (`0x71729B`). | A chave pode desaparecer ao remover sua última entrada. A lógica de atribuição física fica fora desse método. |
| `RackManager.AddRackSlot(int,RackSlot)`, `0x06003533`, RVA `0x7142D0` | Lê o ID já gravado no slot em `0x714360`, tenta retirar a entrada desse bucket, encontra/cria a lista da chave do argumento e insere a referência (`0x7144B0–0x71450F`). | A garantia de ausência de duplicatas e de IDs conflitantes depende dos chamadores fornecerem chave e estado coerentes. O caminho de inserção não valida todos os buckets. Nenhuma duplicata histórica foi demonstrada. |
| `RackSlot.AddBox(int,Box,bool)` e `RackSlot.SetLabel()` | O ramo de reatribuição chama remove, clear, setup, add e set label entre `0x7E09F9` e `0x7E0A80`. `SetLabel` chama `Label.RackSetup` em `0x7E4588`; `RefreshLabel` atualiza a contagem visual. | Podem existir estados intermediários diferentes. A amostra pós-operação evita ler no meio desse encadeamento. |
| `RackSlot.ClearLabel()` / `ClearLabelNetwork()` → `Label.ClearLabel()` / `ClearLabelNetwork()` | Delegações em `0x7E15B3` e `0x7E1593`. Os ramos de rack gravam `ProductID=-1` em `0x6C63E8` e `0x6C618B`, desativam a etiqueta e agendam máscara. Sem remoção explícita do dicionário nesse ramo. | Se o slot já estava fora do índice, os conjuntos podem convergir. Se ainda estava indexado, esse corpo permite uma entrada stale até outra operação limpar a chave. |
| `RackSlot.ResetSlot()`, carregamento e movimento de rack | `ResetSlot` desvincula dados de caixas e limpa listas/máscara (`0x7E442C`, `0x7E44AC`, `0x7E44CC`). `RackSlot.Initialize` tem refs para `SetLabel` e `AddRackSlot` (`0x7E238F`, `0x7E23C2`). As rotas de rack carregado/reposicionado chamam remove/add em `0x7E7074` e `0x7E61A4`. | Load, reset e reposicionamento precisam de casos próprios. Um registro existente pode deixar de ser fisicamente elegível durante movimentação, mesmo sem troca de etiqueta. |

**Conclusão para o caso de omissão.** A retirada da última caixa é um produtor demonstrável pelo código nativo, de estado que pode permanecer estável até uma nova operação. Isso refina e sustenta a hipótese da 05.16. A duração e a origem dos casos históricos seguem pendentes. Nenhum caminho foi executado para testar esta conclusão.

## 5. Evidência da cadeia visual

1. `WarehouseReader.Sample` publica o resultado de `WarehouseStock.From` no cache por ID. O marcador `HUD=—` do log histórico é gerado pelo leitor e prova que ele publicou indisponibilidade nas duas amostras. Sem amostra e amostra inválida compartilham a mesma representação pública de estoque.
2. `ShoppingHud.Refresh` lê o cache mesmo quando a quantidade solicitada permanece igual. A diferença em disponibilidade, caixas ou capacidade atualiza `row.Stock.text`, cor e `LastStock`. O texto tem alfa 0,45 em estado indisponível. O viewport pode recortar a linha e os gates podem ocultar a HUD inteira.
3. O registro `hud-tmp` da candidata coleta cache, `LastStock`, texto, cor/alfa, identidade e ativação do TMP, área, posição, bounds, máscara e culling das linhas do intervalo visível. A coleta ocorre após a chamada normal de visibilidade e antes do fim do `Update` da HUD. O vídeo é necessário para confirmar pixels, glyphs, frames posteriores e falhas puramente visuais.

Não há evidência histórica de que o cache tenha publicado valor válido para uma célula comprovadamente vazia no mesmo frame. [WarehouseStock](../src/SmartWholesale/WarehouseStock.cs#L7) · [ShoppingHud.Refresh](../src/SmartWholesale/ShoppingHud.cs#L147)

## 6. Evidências do carrinho e das apresentações

- `CartManager.get_CartData` (`0x060010A0`, RVA `0xAD7810`) retorna `this+0x30` e inicializa o campo a partir da progressão quando nulo (`0xAD785E`). `MarketShoppingCart.get_CartData` (`0x06001139`, RVA `0xAE3810`) obtém o singleton em `0xAE3839`, lê o mesmo campo em `0xAE3894` e tem o mesmo fallback em `0xAE388B`. No caminho estável ambos usam a fonte compartilhada. A candidata registra identidade de manager, ponteiro devolvido ao leitor, componente e campo bruto do manager após a chamada original do total. Ela não invoca uma segunda vez o getter que pode inicializar o campo. A identidade retornada dentro do getter do componente é inferida pelo corpo nativo nessa compilação.
- `CartManager.AddCart` e `ReduceCart` delegam a `TryAddProduct` e `ReduceProduct`. `MarketShoppingCart.ReGenerateCartUI` consulta `CartData` em `0xADF451` e chama `UpdateTotalPrice` em `0xAE020C`. `UpdateTotalPrice` tem ref para `UpdateUI(bool)` em `0xAE351D`. O tablet reconstrói sua própria lista em `CreateList` por `OnAddItem` e consulta o modelo do manager em `0x82253E` e `0x822A2F`. Essas UI têm caminhos distintos sem exigir modelos distintos.
- `CartReader.Read` reinicia e agrega todos os pares positivos em `CartSnapshot.Add/Complete`; o total nativo, em `0xADC311–0xADC316`, usa `FirstItemCount` por registro. O mesmo total pode esconder diferenças por ID. A candidata registra identidades de registros, primeiros pares, todos os pares até os limites e a projeção após a guarda nativa. Preserva repetições para diagnóstico.
- Nomes, IDs e números de widgets nativos são coletados de `SalesUIElement.m_ProductID/m_ProductNameText/m_ItemCountInput`. Os contadores são `MarketShoppingCart.m_CartItemCountText` e `TabletDevice.m_UnityAmount`. A semântica por categoria do texto nativo precisa ser validada no vídeo. Esses campos não devem ser confundidos com os textos monetários. A HUD normalmente fica oculta enquanto a janela nativa ou o tablet bloqueia o contexto.

| Linhas Observer / HUD | Frame do Observer | Pares nativos após a mutação | Total observado e validado na HUD |
| --- | ---: | --- | ---: |
| 1602 / 1603 | 165456 | 139:2, 24:3, 67:1 | 6 |
| 1608 / 1609 | 166198 | 139:2, 24:3, 67:2 | 7 |
| 1613 / 1614 | 166260 | 139:2, 24:3, 67:1 | 6 |
| 1616 / 1617 | 166301 | 139:2, 24:3, 67:2 | 7 |
| 1621 / 1622 | 167279 | 139:2, 24:3, 67:1 | 6 |

Os três pares históricos são simples e condizem com os totais. A equivalência com os nomes das capturas segue sem prova. Não foi vinculada a revisão exibida na tela nativa ao frame em que a HUD mostrou sete.

## 7. Instrumentação implementada na cópia isolada

| Canal | Quando e o que registra |
| --- | --- |
| `cart-model` e `native-ui` | Após o total nativo já calculado por `CartReader.Read`, durante a passagem existente. Layouts nativos são inspecionados quando abertos. Até 16 registros/linhas e 64 pares observados, com limites indicados. |
| `warehouse` | Após `WarehouseReader.Sample` retornar com sucesso, durante o ciclo existente de 2 s. Usa o conjunto físico e os detalhes da amostra original, inclusive a capacidade já lida. Compara com uma leitura diagnóstica consolidada da lista temporária de etiquetas e do índice. Retém ordem, entradas repetidas, elementos nulos e estado da chave. Até 16 slots e 32 caixas por lista. |
| `hud-context` e `hud-tmp` | No final de `HudBehaviour.ReadAndRefresh`, após aplicar a visibilidade. Registra o contexto e lê as linhas do viewport quando a HUD está visível. |

Cada linha `[SW-DIAG]` inclui frame, tempo não escalado e thread. A opção `SMART_WHOLESALE_DIAG_PRODUCT` recebe um único ID positivo no ambiente do processo. Sem ela a coleta fica desarmada. A janela abre na primeira passagem disponível, termina após **240 s** de tempo não escalado, **256 transições** ou falha diagnóstica. Só mudanças são emitidas, além das marcações de início e término. Uma exceção de coleta desativa a própria instrumentação. O guard exige a mesma thread gerenciada de `Plugin.Load`, e as chamadas de coleta são feitas na rota síncrona do `Update`. Nenhum wrapper nativo é retido.

**Escopo da leitura extra.** A consulta consolidada de etiquetas cria uma lista temporária a partir dos racks, conforme o corpo nativo verificado. Ela não altera `RackSlots`. As leituras de membros, listas e TMP são adicionais dentro dos ciclos existentes. Podem consumir tempo em execução e precisam de validação prática. A capacidade vem do diagnóstico já calculado por slot físico, correlacionável por índice de rack e slot. Para slots presentes apenas no conjunto físico e ausentes nas duas outras listas, a coleta tem identidade física e detalhes por ordinal, mas não garante todos os ponteiros de rack, dados e caixa. Entradas indexadas sem atribuição validada não recebem uma consulta adicional de capacidade.

**Hooks por mutação foram deixados fora da candidata.** Assinaturas, endereços e ramos foram verificados. Ainda faltam a garantia de thread em todos os chamadores originais e RPCs, o estado das listas no prefixo/postfix de operações aninhadas e a prova de que a coleta ali não interferiria. A alternativa é isolar um gesto por vez, aguardar amostras estáveis, usar o vídeo e correlacionar com o Observer existente. Assim se localiza a transição em torno de uma ação observável. Mutações internas entre amostras exigiriam confirmação adicional, antes de qualquer autorização para hooks.

## 8. Testes e resultados

| Verificação | Resultado |
| --- | --- |
| Build isolado da solução | Debug e Release com 0 erros e 0 avisos. |
| Checks de HUD/carrinho/estoque | 50 existentes e check adicional de transições, deduplicação por canal, limite e encerramento sem rearme. |
| Checks de sincronização e Observer | 65 e 22 aprovados, respectivamente. |
| Auditoria IL existente | Aprovada, incluindo 34 assinaturas de hooks já existentes, executor único de redução e leitura da HUD/estoque. |
| Comparação de IL com a instalada | Igualdade em 13 métodos, incluindo `WarehouseReader.Sample`, `ShoppingHud.Refresh`, criação e reuso de linha, gates e `HudBehaviour.Update`. Métodos de primeiro nível da sincronização iguais. A auditoria adicional verifica que a classe diagnóstica não contém hooks, chamadas de escrita no jogo, chamada extra ao getter de `CartData` ou à capacidade. |
| Diff e SHA-256 | `git diff --check` na raiz e `git diff --no-index --check` nos arquivos alterados da cópia isolada sem erro. Inventário inicial de checkout e instalação conferido após a preparação. |

O check adicional exercita o comportamento real de admissão e término do coletor. As provas de IL e os checks não executam Unity, hardware gráfico, widgets nativos ou os ramos IL2CPP durante gameplay. [Auditoria existente](../artifacts/phase05-17-diagnostics/6229da01e101471fa30ffe58fd7b20b9/il-audit.txt) · [Comparação de IL](../artifacts/phase05-17-diagnostics/6229da01e101471fa30ffe58fd7b20b9/il-comparison.txt)

## 9. Hipóteses descartadas no recorte examinado

- Zero caixas como motivo por si só para esconder o indicador. O ID 139 publica `(0/2)` depois da convergência.
- Acúmulo entre snapshots como explicação necessária para o 6 × 7 registrado. O modelo nativo já continha sete caixas e três registros simples nessas duas transições.
- Dois modelos nativos independentes como explicação padrão. Os dois getters leem o mesmo campo do manager sob identidade estável.
- Uma notificação de etiqueta obrigatória para a HUD retomar sua leitura. O fluxo existente usa amostragem e o clear pode mudar a atribuição que ela observa.

## 10. Hipóteses ainda abertas

- A retirada da última caixa é um produtor estático identificado. Falta saber se ela, o caminho de atacado, a inicialização ou um ciclo de movimento produziu a divergência nos slots históricos.
- A omissão de slot vazio pode ser duradoura. Falta medir o estado antes/depois e por quantas amostras consecutivas persiste na reprodução. A concordância da enumeração por etiqueta com a visita precisa ser aferida pelas identidades.
- Se ocorrer célula visualmente vazia com publicação válida, comparar TMP/culling/bounds e vídeo no mesmo intervalo. As amostras antigas só confirmam o descarte no leitor.
- Falta provar a origem da discrepância visual 6 × 7. Verificar o instante dos snapshots, as quantidades dos widgets nativos visíveis e o retorno da HUD após as transições de contexto. O material existente não exclui toda forma de registro duplicado em outros caminhos nativos.

## 11. Correção recomendada para cada problema

**Estoque.** A tolerância restrita à omissão de slots vazios tem respaldo no ramo nativo identificado e é uma candidata conservadora. Ela depende de demonstrar em jogo que o slot omitido continua fisicamente atribuído, que o helper por etiqueta concorda por identidade e que `BoxCount=0` e a lista de caixas está vazia e legível. Comparar `index ⊆ físico` e `ocupados ⊆ index`, preservar a igualdade `labels = físico` e rejeitar elemento nulo, duplicado, ID conflitante, excesso de entradas, ocupados ausentes, capacidade inválida, categoria sem suporte e inconsistências da visita. A validação de duplicidades deve ocorrer antes de converter para conjuntos, pois `SetEquals` elimina multiplicidade. A proposta estática tem um recorte defensável. Sua adoção geral permanece condicionada à reprodução estável nos caminhos de carga, movimento, reset e remoção.

**HUD.** A investigação atual indica publicação intencional de indisponibilidade. Se a reprodução demonstrar perda visual com cache e `LastStock` válidos, restringir o ajuste à transição de bind, máscara ou ciclo de vida comprovadamente responsável. Preservar dimensões, cores, reuso e polling.

**Carrinho.** Se a HUD ficar defasada além de uma leitura elegível com modelo estável, usar a transição nativa comprovada para invalidar e reler uma vez na thread principal. Se a UI nativa for a camada defasada e a projeção estiver correta, documentar o caminho e preservar a leitura nativa. Corrigir a projeção apenas mediante evidência de pares ou identidades interpretados incorretamente. Preservar agregação legítima de registros e o mecanismo de compras físicas.

## 12. Plano de validação em jogo

1. **Preparação após autorização explícita.** Com o jogo encerrado pelo usuário, conferir versão, tamanho e hash da DLL instalada na tabela da seção 2. Preservar uma cópia com hash conferido fora da pasta de plugins. Substituir somente `BepInEx/plugins/SmartWholesale/SmartWholesale.dll` pela candidata de hash na seção 14. Manter a identidade de plugin existente e apenas uma cópia carregável. O usuário inicia o jogo pelo seu fluxo normal, assegurando que o processo herde a variável de ambiente `SMART_WHOLESALE_DIAG_PRODUCT` com o ID alvo. Não alterar o ambiente global nem arquivos de configuração. Confirmar o marcador `[SW-DIAG] armed`. Se o launcher já aberto não propagar a variável, a captura ficará desativada e a sessão pode ser encerrada pelo usuário para preparar a herança correta.
2. **Estoque.** Selecionar um produto comum com dois slots etiquetados e manter o carrinho estável. Registrar ambos os slots com caixas e esperar pelo menos duas amostras estáveis. Filmar a retirada da última caixa de apenas um slot e aguardar duas amostras com o resto constante. Conferir `physical/labels/index` com as mesmas identidades, detalhe/capacidade e publicação. Depois remover a etiqueta vazia e repetir as observações. Reatribuir com nova caixa. Em capturas separadas, testar carga, movimento do rack e o caminho de atacado para diferenciar o ramo efetivo. Cada gesto deve ficar isolado no tempo.
3. **Carrinho.** Com duas quantidades fixas e uma variável, fazer **6 → 7 → 6 → 7 → 6** por controles do usuário, sem comprar. Gravar vídeo contínuo e anotar o momento de cada comando e abertura/fechamento. Em cada total, manter o estado sem editar por tempo suficiente para amostrar janela nativa, tablet e HUD. Acessar cada superfície sequencialmente dentro da mesma revisão estável, pois os gates normais ocultam a HUD quando as janelas bloqueantes abrem. Em um segundo teste, fazer a transição rapidamente e registrar a sequência exata. Isso separa defasagem transitória de discrepância após estabilização.
4. **Correlação.** Comparar vídeo com os canais `cart-model`, `native-ui`, `warehouse`, `hud-context`, `hud-tmp` e os frames das mutações do Observer já existentes. Usar os nomes e IDs dos widgets observados para ligar os produtos. Anotar se uma linha faltou por fechamento de contexto ou limite do coletor. Uma linha de log marca a primeira amostra em que a transição foi detectada. O momento real de atualização do widget pode ter sido anterior dentro da janela.
5. **Encerramento.** O usuário encerra a sessão. Restaurar a DLL de referência a partir do backup verificado, conferir os hashes da principal, Observer e configuração e retirar o opt-in do ambiente da próxima execução. Preservar os logs originais e transportar para o relatório somente evidências resumidas e necessárias. Se a janela de 240 s ou o teto de eventos terminar antes do caso investigado, repetir o cenário isolado em nova sessão diagnóstica autorizada.

## 13. Arquivos modificados

Na raiz do checkout foi acrescentado somente este relatório. A auditoria anterior segue com os mesmos bytes e o mesmo status local. Em `workspace/` da pasta exclusiva foram modificadas apenas as cópias de `Plugin.cs`, `CartReader.cs`, `WarehouseReader.cs` (observação em `Tick`), `HudBehaviour.cs`, `ShoppingHud.cs` (método observador), `tests/SmartWholesale.Checks/Program.cs` e seu `.csproj`. Foram acrescentados `DiagnosticTrace.cs`, `DiagnosticWindow.cs` e `DiagnosticsChecks.cs`. O Observer, o corpo de `WarehouseReader.Sample`, o ciclo de render e a sincronização das compras físicas foram preservados.

## 14. Artefatos e hashes

- [SmartWholesale.dll diagnóstica](../artifacts/phase05-17-diagnostics/6229da01e101471fa30ffe58fd7b20b9/SmartWholesale.dll), variante Release com os mesmos metadados de versão 0.4.2.0, **97.280 bytes**, SHA-256 `1A63A39CF62709928667B4EEA4289E4879C3A882A5DD4224356E5C8C3A8655EE`. A variante está somente em `artifacts/phase05-17-diagnostics/`, junto da cópia isolada e seus outputs.
- [Manifesto de hashes](../artifacts/phase05-17-diagnostics/6229da01e101471fa30ffe58fd7b20b9/artifacts-sha256.json) da candidata, baseline, resumo nativo e verificações de IL. Os resultados de build e checks estão no mesmo diretório.

## 15. Limitações e critérios pendentes

| Critério | Estado |
| --- | --- |
| Operação que produz divergência, persistência e slots vazios | Ramo capaz de produzir omissão persistente identificado no binário. Operação e duração dos casos históricos, ainda pendentes de reprodução. |
| Enumeração por etiqueta e tolerância | Condições de segurança definidas. Comparação das identidades e confirmação em jogo ainda pendentes. |
| Leitor, cache e apresentação | Publicação indisponível confirmada para duas amostras históricas. Pixel incorreto com dado válido não demonstrado. |
| Mesmo modelo, pares e projeção do carrinho | Getter compartilhado confirmado estaticamente. Pares e totais históricos consistentes nas cinco transições. Falta a comparação de interfaces em passagem correlacionada. |
| Qual UI se defasou e reprodução sincronizada | Roteiro preparado. Captura sincronizada ainda pendente. Polling e deduplicação podem omitir transições intermediárias. |
| Segurança e suficiência da captura | Builds, checks e IL auditados. Efeito em runtime, coleta concluída e suficiência para encerrar a investigação dependem de execução autorizada. A candidata não registra prefixo/postfix de mutações de rack. |

A preparação técnica está pronta para revisão. A investigação do incidente em jogo permanece aberta. Nenhuma DLL foi instalada e nenhuma correção funcional foi implementada.
