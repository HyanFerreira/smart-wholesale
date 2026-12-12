# Fase 05.3 — auditoria da primeira compra experimental

Data local: 2026-12-11, America/Sao_Paulo. **Auditoria, sem implementar sincronização.**
Caso: compra manual de **Tomate, ProductID 187**, em sessão local/offline. Uma caixa
retornada, **UID 652**, uma chamada financeira Spend com ApplyTransaction aninhada.
Carrinho permaneceu com cinco produtos/35 caixas, sem tomate. Isso valida o caso de
produto ausente; **não decide se o jogo desconta nativamente um produto já listado**.

## 1. Fontes e comparação com a leitura anterior

Fonte original: `BepInEx/LogOutput.log` na instalação do Supermarket Simulator. Foi aberta
somente para leitura compartilhada, sem encerrar o jogo ou bloquear sua escrita normal.

Cópia exclusiva e integral para preservar a evidência, sem sobrescrever logs anteriores:

`artifacts/phase05-2/LogOutput-first-purchase-20261212T001700Z-477bf1f6d1914adaa0f2d60dbe2fca55.log`

- Tamanho: **187.189 bytes**; último evento na linha **1111**.
- SHA-256: `B96270AD7AED0A625FC831023258EE5369ED8972C3CECACE3D581B1D0E02DE0F`.
- Leitura pré-compra auditada na conversa: **165.877 bytes**, encerrando na linha **1092**,
  SHA-256 `FFBEE1029CB0B66F61B99D9A8692DA73B2146E8F21C57557E0FA070CA36BE9BC`.
- Os primeiros **165.877 bytes do arquivo atual** reproduzem exatamente esse hash.
  Portanto, a comparação é com o prefixo integralmente idêntico ao log pré-compra auditado,
  não com uma reconstrução hipotética. Foram acrescentados **21.312 bytes**, linhas 1093–1111.
- Não havia cópia em arquivo da leitura pré-compra feita na auditoria anterior; a identidade
  do prefixo foi verificada contra o hash registrado naquela resposta/tool output.

O backup `LogOutput-before-observer-20261212T000334Z-f8f81b1a9b4d42b0ae701c17d85991a8.log`
é de **antes da instalação do Observer**, não é o log imediatamente anterior à compra.
Essas duas referências não foram confundidas.

Os números de linha abaixo referem-se ao arquivo original auditado e à cópia integral acima.
`monoMs` é timestamp monotônico local do Observer, em milissegundos; não é horário UTC.
A modificação do arquivo era 2026-12-12 00:13:33 UTC, equivalente a 11/12 21:13:33 -03:00;
não há âncora suficiente para atribuir horário civil exato a cada evento.

Também foram consultados somente para leitura: `src/SmartWholesale.Observer/NativeRead.cs`,
o relatório da Fase 05, os ILs preservados de Loading Service em `artifacts/phase05/`,
`artifacts/phase02/loading-patches.cs` e a configuração instalada do serviço.
Nenhum código de terceiro foi incorporado ou alterado.

## 2. Observações fornecidas pelo usuário

Estes são fatos do relato visual, e não campos de saldo capturados pelo Observer:

- Tomate comprado no atacado; preço mostrado **$15,37**.
- Saldo anterior **$13.231,52**, posterior **$13.216,15**; diferença **$15,37**.
- Notificação **“Produto carregado no veículo!”**; Loading Service habilitado.
- HUD continuou funcionando; lista permaneceu com 35 itens e **tomate não estava listado**.

A auditoria separa esses fatos dos eventos do log e das inferências sobre o transporte.

## 3. Identidades e vínculo causal disponível

| Identificador | Valor observado | Evidência |
| --- | --- | --- |
| SessionId | `ac973e541a674f458e378f19465d6bba` | Mesmo startup e mesma sessão pré/pós-compra |
| Epoch / thread / frame | `4` / `1` / `53305` | Eventos 1095–1111, sem reset no intervalo |
| Interact externo | call `184`, parent `0` | Linhas 1095 e 1111 |
| Purchase / tentativa local | call e attempt `189`, parent `184` | Linhas 1098 e 1110 |
| ProductID | **187** | Gates/Purchase e produto da caixa, linhas 1096–1108 |
| PurchasableProduct | `0x174559EDE00` | Mesma instância nos dois gates e no Purchase |
| IPurchaser / PlayerPurchaser | `0x174552A79C0` | Mesmo ponteiro em Purchase, Spend e ApplyTransaction |
| PlayerInteraction | `0x17454FE9B40` | Mesmo componente no Interact externo e no interno |
| PlayerInstance observado no Interact | `0x174552ABE00` | Campo buyer dos registros de interação |
| Box retornada | **`0x1729FA6ED20`** | Spawn Postfix e Interact interno Prefix, 1107–1108 |
| BoxData | **`0x174A4470740`** | Mesma referência em 1107–1108 |
| UID bruto da caixa | **652** | Mesmo UID positivo em 1107–1108 |
| ViewId / ownerActor | **Não disponíveis, campos vazios** | Não interpretar como zero nem como UID 652 |
| CartData | `0x172AF8247C0` | Snapshots anteriores e posteriores da compra |

O campo buyer representa **PlayerPurchaser/IPurchaser** em Product/Money e **PlayerInstance**
em Interact, conforme NativeRead. São tipos distintos: seus ponteiros não devem ser igualados
nem sua diferença tratada como conflito de comprador. A ligação entre os eventos usa a
árvore parent/call, a mesma instância de produto/comprador e a identidade da caixa, não só tempo.

Os vínculos diagnósticos são hipóteses de pilha no Observer (`correlation=INFERIDO`). Neste
intervalo há entrada/saída correspondente de todas as chamadas, escopos consistentes e a
observação manual independente. Isso sustenta a auditoria deste caso sem criar um recibo
universal. `purchaseConclusion=NAO_IDENTIFICADO` permanece constante por projeto do Observer.

## 4. Reconstrução cronológica

Base relativa: Interact externo, linha 1095, `monoMs=35657087.768`. Δ é o intervalo entre
registros, incluindo custo de observação/logging; não é medição isolada de desempenho nativo.

| Linha | monoMs | Δ ms | Evento | Identificação / resultado |
| --- | ---: | ---: | --- | --- |
| 1095 | 35657087.768 | 0.000 | Interact Prefix | call184, profundidade1, sem tentativa ainda |
| 1096 | 35657091.497 | 3.729 | CanBePurchased Prefix | call186, parent184, produto187 e purchaser acima |
| 1097 | 35657091.766 | 3.998 | CanBePurchased Postfix | gate=True, originalRan=True |
| 1098 | 35657091.960 | 4.192 | Purchase Prefix | call189, parent184, attempt189, profundidade2 |
| 1099 | 35657092.878 | 5.110 | CALLBACK_FIELDS | Apenas ponteiros dos delegates; não são invocações |
| 1100 | 35657092.951 | 5.183 | CanBePurchased Prefix | call192, parent189, revalidação dentro de Purchase |
| 1101 | 35657092.997 | 5.229 | CanBePurchased Postfix | Segundo gate=True, originalRan=True |
| 1102 | 35657093.559 | 5.791 | Spend Prefix | call195, parent189, cost=15.366757 |
| 1103 | 35657093.743 | 5.975 | ApplyTransaction Prefix | call197, parent195, mesmo purchaser/cost |
| 1104 | 35657095.193 | 7.425 | ApplyTransaction Postfix | originalRan=True, scopeConsistent=True |
| 1105 | 35657095.253 | 7.485 | Spend Postfix | Retorno normal da mesma chamada195 |
| 1106 | 35657096.365 | 8.597 | SpawnBoxLocalMarket Prefix | call201, parent189, product187 |
| 1107 | 35657100.597 | 12.829 | SpawnBoxLocalMarket Postfix | Box 0x1729FA6ED20, BoxData 0x174A4470740, product187, UID652 |
| 1108 | 35657101.515 | 13.747 | Interact interno Prefix | call204, parent189, profundidade3; **mesma Box/Data/UID** |
| 1109 | 35657134.405 | 46.637 | Interact interno Postfix | originalRan=True; currentInteractable já não é Box |
| 1110 | 35657164.562 | 76.794 | Purchase Postfix | call189, retorno normal, mesmo produto/purchaser |
| 1111 | 35657216.904 | 129.136 | Interact externo Postfix | call184, retorno normal; snapshots ainda idênticos |

Árvore identificada: Interact184 contém gate186 e Purchase189; Purchase189 contém gate192,
Spend195→ApplyTransaction197, Spawn201 e Interact204. São **dois gates e dois Interact na
operação**, não duas compras. As linhas 1093–1094 são outro Interact, call181, sem tentativa,
cerca de 11,3 s antes: não foi atribuído à compra por proximidade temporal.

## 5. Financeiro e autoridade

Foi observada **uma invocação de Spend e uma de ApplyTransaction**, cada uma com seu Prefix
e Postfix. ApplyTransaction é filha de Spend, não uma segunda cobrança independente.
O mesmo purchaser `0x174552A79C0` e `attempt=189` ligam esses eventos ao Purchase.

O parâmetro float é **15.366757**, compatível com exibição a duas casas de **15,37**.
A diferença dos saldos fornecidos pelo usuário é exatamente **15,37**. O Observer não
registrou os valores reais do saldo nem hook de MoneyManager.MoneyTransition: a confirmação
do débito combina esse relato com a execução financeira aninhada, sem usar saldo isolado
como identificador da compra.

Todos os registros pertinentes mostram `connected=False` e `master=not_applicable`.
Não houve registro de invocação de RequestPurhcase_RPC ou NetworkBox.Setup_Broadcast.
Isso é compatível com o caminho offline identificado na Fase 05; não demonstra falha dos
hooks nem valida autoridade remota. O método local Box.Setup não faz parte dos alvos atuais.
ViewId vazio não foi convertido em UID, zero ou identificador remoto presumido.

**Não foi observada cobrança adicional atribuível ao Loading Service neste caso.** Os
dois nomes financeiros são a cadeia de uma operação, e a diferença visual corresponde ao
preço. Isso não prova ausência universal de outros efeitos financeiros em outros cenários.

## 6. Loading Service: observado, inferido e não identificado

**Observado:** configuração instalada ModToggle=true, EnableDebugLogs=false, distância50.
PATCH_INFO registra seus postfixes em PurchasableProduct.Purchase e PlayerInteraction.Interact
(linhas 81/83, 106/108; inventário da sessão em 1056/1059). Prioridade400 e before/after
vazios. O usuário relatou a notificação de carregamento. Não há evento direto no log atual
para PostfixPurchase do serviço, escrita da flag, GetNearestVehicle ou AddBox no veículo.

**Confirmado por código/IL anterior, não por evento novo:** Patches.PostfixPurchase pode
marcar Helper.successfullInterationFlag ao encontrar objeto segurado; Postfix de Interact
consome/limpa a flag antes da busca de veículo e tenta PlaceBoxInPlacementArea. O helper
consulta BoxInteraction.m_Box, testa capacidade e chama DropBox/limpeza do holder/AddBox/Sort.
Referências: `docs/phase-05-sync-investigation.md`, seção4; IL_0038 de PostfixPurchase,
IL_0016/IL_001B do Postfix Interact e IL_003E–IL_0056 do helper em evidências da Fase05.

**Não identificado:** instante exato de ativação/consumo da flag e qual chamada Interact
executou efetivamente o transporte. Ambos os Interact passam por um alvo com postfix do
serviço. A lista de patches com igual prioridade não fornece, sozinha, timestamp ou prova
da ordem efetiva entre postfixes nesta operação.

**Inferência plausível:** seguindo o fluxo estático, uma flag nova poderia ser marcada no
postfix de Purchase e consumida ao concluir o Interact externo184, após o corpo de Purchase.
O Interact interno204 também atravessa o alvo patchado; flag anterior/reentrada continuam
possíveis, sem leitura direta que permita escolher definitivamente o caminho. Não atribuir
carregamento a 1109 ou 1111 como fato confirmado.

**Caixa do veículo:** a caixa gerada e a encontrada no começo do Interact interno são
inequivocamente a mesma referência/Data/UID652. Porém nenhum registro do destino veicular
contém esse UID. A notificação e o código do serviço sustentam a hipótese de transporte,
mas **não comprovam por identidade que a caixa recebida pelo veículo é UID652**.
`current_interactable_is_not_a_box` no Postfix interno significa só mudança da interação,
não prova de transporte, destruição ou perda da caixa.

Não há chamada direta de cobrança/redução no helper estático estudado, nem nova chamada
financeira ou mutação instrumentada do carrinho observada aqui. Não generalizar isso como
garantia sobre todo mod, callback ou futura situação.

## 7. Carrinho: produto ausente e lista preservada

Snapshots completos antes/depois (1095, 1098, 1107–1111) preservam CartData `0x172AF8247C0`:

| ProductID | Antes | Depois |
| --- | ---: | ---: |
| 165 | 5 | 5 |
| 176 | 6 | 6 |
| 175 | 6 | 6 |
| 183 | 9 | 9 |
| 169 | 9 | 9 |
| **Total** | **35** | **35** |

**187 não aparece nos pares**, de acordo com o relato do usuário. Os registros relevantes
têm complete=True, mesma identidade e delta vazio (sem diferenças), sem clamp ou conversão.
A observação visual do usuário confirma a manutenção de 35 e o funcionamento da HUD.

Filtrando apenas eventos reais Prefix/Postfix, e excluindo REGISTERED/PATCH_INFO, foram
encontradas **zero invocações registradas** de cada método abaixo no log coletado:

| Método | Invocações registradas |
| --- | ---: |
| CartManager.AddCart | 0 |
| CartManager.ReduceCart | 0 |
| MarketShoppingCart.ReduceProduct | 0 |
| MarketShoppingCart.ReduceProductNetwork | 0 |
| MarketShoppingCart.RemoveProduct | 0 |
| MarketShoppingCart.RemoveProductNetwork | 0 |
| MarketShoppingCart.SetItemCountNetwork | 0 |
| MarketShoppingCart.Purchase(bool fromTablet) | 0 |
| MarketShoppingCart.CleanCart | 0 |
| CartManager.SyncCartData_RPC | 0 |

CartManager.Initialize só aparece antes da compra, durante carregamento do save (1031–1049),
e não foi tratado como operação dessa aquisição. Não foi observado delivery nem outro fluxo
de compra do carrinho para explicar a transação de tomate.

**Limite central:** se o jogo possuir uma regra de redução condicionada à presença do
produto na lista, ela não foi exercitada por este caso. Não se pode concluir “o jogo nunca
reduz compras presenciais”, nem liberar uma compensação automática com base neste teste.
Também não se provou nesta experiência o comportamento de compras além da quantidade listada.

## 8. Qualidade da captura e lacunas

No acréscimo pós-auditoria não há Error/Fatal/Warning novo, OBSERVER_FAILURE, SKIPPED,
LOAD_FAILED, RATE_LIMIT, capture=False, scopeConsistent=False, truncamento de linha ou
supressão declarada. As chamadas do ciclo têm entrada/saída, mesmo frame/epoch e captura
habilitada. Nenhuma mudança de CartData foi observada durante a compra.

Isso aumenta a confiança nesta captura, mas ausência de evento não é prova universal de
cobertura: alguns hooks só foram exercitados agora, há callbacks não observados e escrita
direta em dados por código alheio não teria necessariamente evento de mutação. Aqui os
snapshots completos e o relato do usuário também confirmam lista inalterada.

CALLBACK_FIELDS em 1099 leu OnProductPurchased=0 e OnPurchaseCompleted=0x1747B135240.
São ponteiros naquele instante, não invocações, conteúdo de assinantes ou recibos. As
limitações de callbacks e correlação remota documentadas em 05.1 continuam válidas.

O log não fornece notificação do serviço com timestamp/UID do veículo, saldo antes/depois
instrumentado, identidade global de transação ou teste de rejeição/multiplayer. Não há
conclusão segura sobre esses elementos só por alinhamento de timestamps e valores.

## 9. Tabela de resultado técnico

“Confirmado” abaixo se limita à evidência descrita; relatos visuais são identificados.

| Evento | Confirmado | Evidência | Limitação |
| --- | --- | --- | --- |
| Compra manual concreta de tomate concluída | **Confirmada neste caso** | Relato de compra/débito/notificação + produto/comprador consistentes, cadeia189 e Box/UID652 | Não constitui recibo universal ou classificador automático |
| Gates aprovados | **Confirmada** | 1097 e1101, gate=True e originalRan=True | Gate isolado não é sucesso financeiro |
| Entrada/retorno normal de Purchase | **Confirmada** | 1098/1110, call189, mesma instância/purchaser | Retorno void sozinho não confirma compra |
| Chamada financeira causalmente aninhada | **Confirmada** | Spend195→Apply197, parent/attempt/purchaser/cost consistentes | Saldo não é lido pelo Observer |
| Débito visual de $15,37 | **Confirmada pelo relato** | $13.231,52−$13.216,15; float15.366757 compatível | Evidência visual fornecida pelo usuário |
| Uma Box retornada para essa tentativa | **Confirmada** | 1106/1107, call201, parent189, product187 | Não generaliza a todos os produtos/categorias |
| Identidade UID652 no Interact interno | **Confirmada** | 1107/1108, mesmos Box e BoxData | Não estabelece destino veicular |
| ViewId da caixa | **Não identificada** | Campo vazio | Não derivar de UID ou do ponteiro |
| Duas chamadas Interact relacionadas | **Confirmada** | Externa184 contém Purchase189, que contém interna204 | Não são duas compras |
| Serviço habilitado e patches presentes | **Confirmada** | Config e PATCH_INFO, relato de notificação | Registro do patch não demonstra execução de cada helper |
| Ativação/consumo exatos da flag | **Não identificada** | Nenhum evento direto | Ordem proposta é inferência do IL |
| Carregamento efetivo e mesma caixa no veículo | **Parcialmente confirmada** | Notificação relatada, código e identidade até Interact | Falta UID/estado do destino e evento direto de transporte |
| Ausência de cobrança extra observada | **Confirmada neste caso** | Uma cadeia financeira e diferença visual igual ao preço | Não garante todos os fluxos/callbacks |
| Carrinho preservado em35 | **Confirmada** | Pares completos iguais, mesma CartData, relato da HUD | Produto comprado não estava na lista |
| Redução nativa de produto presente | **Não identificada** | Nenhum caso de produto presente foi realizado | Teste necessário antes de decidir compensação |
| RPC/aceite por autoridade remota | **Não identificada** | connected=False, sem eventos RPC/setup broadcast | Experiência offline não valida multiplayer |
| Momento universal seguro para sincronizar | **Não identificada** | Há pontos candidatos, sem teste do desconto nativo/casos negativos | Não implementar nesta etapa |

## 10. Respostas e próximo experimento recomendado

1. **Identificamos uma compra concluída?** Sim, **esta compra experimental local**, pelo
   conjunto do relato e da cadeia consistente de produto/comprador, financeiro e caixa.
   Não por void, saldo ou tempo isolados; ainda não existe regra universal de confirmação.
2. **Identificamos a caixa?** Sim: Box `0x1729FA6ED20`, Data `0x174A4470740`, ProductID187,
   UID652, também vista no Interact interno. A identidade da caixa no veículo não foi provada.
3. **Identificamos momento seguro para sincronizar?** Ainda não. Spawn Postfix1107 e
   Purchase Postfix1110 são pontos candidatos de observação, mas produto ausente não testa
   redução nativa condicional. O transporte pode ocorrer depois por outro postfix; não deve
   ser requisito para reconhecer toda compra válida. Nenhum hook de escrita foi liberado.
4. **Há risco de descontar duas vezes?** Sim, numa implementação futura que trate Spend e
   Apply como duas cobranças, Prefix/Postfix ou os dois Interact como aquisições distintas,
   misture sinais da mesma UID, ignore eventual desconto nativo ou duplique execução em rede.
   Não foi observado desconto duplo nesta compra; não havia tomate na lista para reduzir.
5. **Próxima experiência mais segura:** mediante nova autorização/participação do usuário,
   escolher **um produto já presente no carrinho, com pelo menos duas caixas e realmente
   necessário**, manter a mesma sessão offline e Loading Service habilitado. Registrar nome/
   ProductID, quantidade e HUD antes; comprar manualmente uma caixa pela interação normal;
   aguardar cerca de2s sem outra compra, scanner ou remoção manual; registrar HUD/quantidade
   depois e auditar novo log. Assim se testa a condição que faltou, sem alterar código ou
   configuração. Esta auditoria não executou nem autorizou automação dessa compra.

## Preservação

Nenhum log original, código, DLL, configuração, carrinho, dinheiro, estoque, etiqueta ou
save foi modificado pelo Codex, e o jogo não foi encerrado. Únicas saídas desta auditoria:
este relatório e a cópia exclusiva de evidência no diretório já previsto para a Fase05.2.
HEAD permaneceu `f8b342593b72b66146b025c6511d02b9c9a30285`; sem commits/push.
Não foi implementada sincronização nem realizada outra compra.
