# Fase 05.4 — compra presencial de produto listado

Data local: 2026-12-11, America/Sao_Paulo. **Auditoria sem implementação.**

## Resumo executivo

**A compra de Cenoura, ProductID 169, não produziu redução persistente do carrinho nesta
experiência.** O produto já estava na CartData com quantidade9 e permaneceu9; o total
continuou35. Os snapshots completos da mesma CartData e as evidências visuais informadas
pelo usuário concordam. Portanto, o resultado não é apenas uma quantidade antiga na HUD.

A nova tentativa é **214**, com uma operação financeira aninhada Spend220→ApplyTransaction222,
valor float **5.0941434**, compatível com **$5,09** exibidos e debitados. Spawn226 retornou
uma Box de ProductID169, **UID653**, também identificada no começo do Interact interno229.
Não foram registradas chamadas de redução, remoção, compra delivery ou sincronização de
CartData, nem perdas declaradas na captura desta operação.

Conclusão delimitada: **sessão offline, instalação/mods atuais, uma caixa de um produto
listado, Loading Service habilitado**. Não é prova universal para todas as categorias,
modos de rede ou rotas de compra. A identidade da caixa no veículo e o instante da flag
do serviço continuam sem observação direta. Nenhuma decisão arquitetural foi executada.

## Fontes, preservação e comparação de arquivos

Log original: `BepInEx/LogOutput.log` na instalação do jogo. Foi aberto somente para leitura
compartilhada; nenhum truncamento, edição, renomeação ou encerramento do processo ocorreu.

Cópia integral exclusiva:

`artifacts/phase05-4/LogOutput-second-purchase-20261212T002512Z-fe4123652d0b4818abb11a96e1959f26.log`

| Evidência | Bytes | SHA-256 |
| --- | ---: | --- |
| Nova captura integral | 206.200 | `A48B6440525DA65A9724F1023D69E55C8C52FB7F04A6D0C68DD7250BE9121EA5` |
| Captura integral da Fase05.3 | 187.189 | `B96270AD7AED0A625FC831023258EE5369ED8972C3CECACE3D581B1D0E02DE0F` |

A evidência anterior foi relida e seu hash conferido. Os primeiros **187.189 bytes do log
atual são idênticos à captura da Fase05.3**; o hash desse prefixo também é B96270AD…DE0F.
O acréscimo contém **19.011 bytes, linhas1112–1128**, sem reescrever a primeira experiência.
As referências de linha deste relatório valem para o original auditado e a cópia integral.

Modificação do original no momento da coleta: **2026-12-12 00:22:37.7304678 UTC**, equivalente
a **11/12 21:22:37.7304678 -03:00**. O nome da cópia usa UTC. Os timestamps monoMs abaixo
são monotônicos locais, não horários civis; não foram convertidos arbitrariamente em UTC.

Referências adicionais: `docs/phase-05.3-purchase-audit.md`, sua cópia de log preservada em
`artifacts/phase05-2/`, `docs/phase-05-sync-investigation.md` e fontes existentes do Observer
para interpretar campos, amostragem e sequências. Todos foram consultados somente para leitura.

## Evidência visual independente

As duas capturas referidas pelo usuário são consideradas evidência visual independente do
log, **pelos valores apresentados na solicitação**. Esses valores não foram extraídos dos
snapshots nem usados como substitutos de UID/ViewId:

| Dado visual informado | Antes | Depois |
| --- | ---: | ---: |
| Cenoura na lista/HUD | 9x | 9x |
| Total da lista | 35 | 35 |
| Saldo | $13.216,15 | $13.211,06 |

Preço mostrado e diferença financeira: **$5,09**. Notificação relatada:
**“Produto carregado no veículo!”**. O nome Cenoura vem da identificação visual do usuário;
o ProductID169 vem dos eventos da compra/caixa, **não foi inferido pela quantidade9**.
Este relatório não atribui às imagens identificadores técnicos que não foram informados.

## Identificação da operação

| Elemento | Valor observado | Referência |
| --- | --- | --- |
| SessionId | `ac973e541a674f458e378f19465d6bba` | Mesma sessão da primeira compra |
| Epoch / thread / frame | `4` / `1` / `125377` | Todos os eventos deste ciclo |
| Interact externo | call209, parent0 | 1112/1128 |
| Purchase / tentativa diagnóstica | call214 / attempt214, parent209 | 1115/1127 |
| PurchasableProduct | `0x174552A2600` | Gates e Purchase |
| ProductID | **169** | Produto comprado e BoxData, 1113–1125 |
| IPurchaser / PlayerPurchaser | `0x174552A79C0` | Purchase, Spend e ApplyTransaction |
| PlayerInteraction | `0x17454FE9B40` | Interact externo e interno |
| PlayerInstance nos eventos Interact | `0x174552ABE00` | Tipo distinto de PlayerPurchaser |
| Box retornada | **`0x1729FA6EB60`** | 1124/1125 |
| BoxData | **`0x1747C0206C0`** | 1124/1125 |
| UID bruto da caixa | **653** | 1124/1125 |
| ViewId e ownerActor da caixa | **Não disponíveis: campos vazios** | Não converter em zero nem em UID653 |
| CartData | **`0x172AF8247C0`** | Mesma referência em todos os snapshots |

A correlação usa parent/call/attempt, a mesma instância de produto/comprador e a mesma
Box/Data/UID, além da observação visual. Não depende só de tempo ou custo. O factory não
recebe comprador no registro; sua ligação com a compra é parent214/attempt214 e product169.
O campo buyer em Interact contém PlayerInstance, enquanto no financeiro contém PlayerPurchaser;
ponteiros desses dois tipos não são comparados como se identificassem a mesma instância.

O Observer mantém correlation=INFERIDO e purchaseConclusion=NAO_IDENTIFICADO por projeto.
A auditoria classifica fatos da experiência pelo conjunto de evidências, sem transformar
o identificador de tentativa em recibo universal ou contador funcional de compras.

## Cronologia completa

Base: Interact externo, monoMs **36201571.065**. Δ representa tempo entre registros,
incluindo o custo do observador/log; não é benchmark isolado dos métodos nativos.

| Linha | monoMs | Δ ms | Evento e ligação | Resultado |
| --- | ---: | ---: | --- | --- |
| 1112 | 36201571.065 | 0.000 | Interact Prefix, call209, depth1 | Carrinho já contém169:9 |
| 1113 | 36201571.470 | 0.405 | CanBePurchased Prefix, call211, parent209 | Mesmo produto/purchaser |
| 1114 | 36201571.648 | 0.583 | CanBePurchased Postfix, call211 | Gate=True, originalRan=True |
| 1115 | 36201571.689 | 0.624 | Purchase Prefix, call214, parent209, depth2 | Cria attempt214 |
| 1116 | 36201571.704 | 0.639 | CALLBACK_FIELDS, attempt214 | Ponteiros de delegates; não invocações |
| 1117 | 36201571.762 | 0.697 | CanBePurchased Prefix, call217, parent214 | Revalidação dentro de Purchase |
| 1118 | 36201571.825 | 0.760 | CanBePurchased Postfix, call217 | Segundo gate=True |
| 1119 | 36201571.874 | 0.809 | Spend Prefix, call220, parent214, depth3 | cost=5.0941434 |
| 1120 | 36201571.902 | 0.837 | ApplyTransaction Prefix, call222, parent220, depth4 | Mesmo purchaser/cost |
| 1121 | 36201572.211 | 1.146 | ApplyTransaction Postfix, call222 | Original executado, retorno normal |
| 1122 | 36201572.328 | 1.263 | Spend Postfix, call220 | Fecha a operação financeira |
| 1123 | 36201572.374 | 1.309 | SpawnBoxLocalMarket Prefix, call226, parent214 | ProductID169 |
| 1124 | 36201573.442 | 2.377 | SpawnBoxLocalMarket Postfix, call226 | Box/Data acima, UID653 |
| 1125 | 36201574.218 | 3.153 | Interact interno Prefix, call229, parent214, depth3 | Mesma Box/Data/UID653 |
| 1126 | 36201575.204 | 4.139 | Interact interno Postfix, call229 | currentInteractable já não é Box |
| 1127 | 36201575.255 | 4.190 | Purchase Postfix, call214 | Mesmo produto/purchaser; carrinho igual |
| 1128 | 36201576.719 | 5.654 | Interact externo Postfix, call209 | Carrinho continua169:9, total35 |

Árvore resultante:

```text
Interact209
├─ CanBePurchased211 → true
└─ Purchase214 [attempt214, produto169]
   ├─ CanBePurchased217 → true
   ├─ Spend220
   │  └─ ApplyTransaction222
   ├─ SpawnBoxLocalMarket226 → Box UID653
   └─ Interact229 → mesma Box no Prefix
```

São **oito invocações com oito Prefix e oito Postfix**, mais um registro de callbacks.
Dois gates, dois Interact e os pares Prefix/Postfix não representam compras adicionais.

## Reconstrução financeira e rede

Spend220 contém ApplyTransaction222, com o mesmo purchaser `0x174552A79C0`, valor
**5.0941434** e attempt214. Portanto os dois métodos são etapas aninhadas de **uma operação
financeira observada**, não duas cobranças independentes. Ambos retornam com originalRan=True
e scopeConsistent=True. O float é compatível com exibição de **5,09** a duas casas decimais.

As capturas/valores informados mostram **13.216,15 − 13.211,06 = 5,09**. O débito efetivo
visual é evidência independente; o Observer não leu o saldo nem observou diretamente
MoneyManager.MoneyTransition. Não há evidência de cobrança adicional nesta experiência.

Todos os eventos mostram connected=False e master=not_applicable. Não há invocação
registrada de RequestPurhcase_RPC ou NetworkBox.Setup_Broadcast no novo ciclo. Isso é
compatível com o caminho local descrito na Fase05, sem exercitar aceite remoto ou esses
detours. ViewId ausente não foi preenchido a partir do UID. A experiência não valida multiplayer.

## Carrinho nativo: comparação integral

Os **16 registros Prefix/Postfix** do novo ciclo têm snapshot anterior completo. Todos os
**oito Postfix** têm snapshot posterior completo e **textualmente igual ao respectivo
anterior**, com a mesma identidade de CartData, `0x172AF8247C0`. Não houve substituição
observada da estrutura para mascarar a comparação.

| Registro | FirstItemID | ProductID | Quantidade antes | Quantidade depois |
| --- | ---: | ---: | ---: | ---: |
| r0 | 165 | 165 | 5 | 5 |
| r1 | 176 | 176 | 6 | 6 |
| r2 | 175 | 175 | 6 | 6 |
| r3 | 183 | 183 | 9 | 9 |
| **r4 — Cenoura** | **169** | **169** | **9** | **9** |
| **Total** | | | **35** | **35** |

Referências centrais: 1112/1115 antes; 1124 após spawn; 1126 após Interact interno;
1127 após Purchase; 1128 após Interact externo. Os demais Postfix também foram comparados.
O delta agregado é vazio, pois não há diferenças. O produto169 está explicitamente em r4,
não é inferido apenas pelo total. Nenhum par foi filtrado por ser posterior ao primeiro ID.

Isso resolve a lacuna da Fase05.3: **o produto comprado já estava listado e, ainda assim,
a compra não produziu redução persistente da quantidade nativa observada**. As capturas
independentes mostram também9x/35 depois, confirmando o comportamento funcional visível.

### Operações instrumentadas de carrinho

A contagem abaixo considera somente eventos reais, não mensagens REGISTERED/PATCH_INFO.
No acréscimo1112–1128, cada alvo teve **zero Prefix e zero Postfix observados**:

| Alvo | Prefix | Postfix |
| --- | ---: | ---: |
| CartManager.ReduceCart | 0 | 0 |
| MarketShoppingCart.ReduceProduct | 0 | 0 |
| MarketShoppingCart.ReduceProductNetwork | 0 | 0 |
| MarketShoppingCart.RemoveProduct | 0 | 0 |
| MarketShoppingCart.RemoveProductNetwork | 0 | 0 |
| MarketShoppingCart.SetItemCountNetwork | 0 | 0 |
| MarketShoppingCart.Purchase(bool fromTablet) | 0 | 0 |
| MarketShoppingCart.CleanCart | 0 | 0 |
| CartManager.SyncCartData_RPC | 0 | 0 |
| CartManager.AddCart — controle adicional | 0 | 0 |

Também não há invocações registradas desses alvos no trecho anterior das duas compras;
CartManager.Initialize pertenceu ao carregamento inicial, não à nova transação. Não há
evidência de delivery, remoção manual, nova adição ao scanner ou sync de CartData neste ciclo.
Uma chamada não observada não é formalmente provada inexistente; os snapshots e as capturas
são a evidência adicional de que o estado final não foi reduzido.

### Escritas que não passem pelos hooks

**Nenhuma alteração direta persistente foi identificada nos dados coletados.** Contudo, o
Observer não monitora cada instrução de escrita, Dictionary.set_Item, escrita de campo ou
todos os callbacks. Não é possível afirmar que nenhuma escrita ocorreu apenas porque os
hooks de mutação ficaram silenciosos.

Uma alteração transitória9→8→9 entre snapshots, uma escrita de preço/outro campo não
coletado ou efeito posterior à janela não seriam necessariamente identificados. O log
termina no Postfix externo1128; não há amostragem contínua nem um marco automático tardio
de vários segundos. Outros postfixes podem executar depois do Postfix do Observer. As
capturas posteriores confirmam o estado no momento visual informado, sem provar toda a
história entre amostras ou excluir mudanças futuras. Nada disso fornece evidência de uma
redução persistente: o resultado observado continua **169:9 e total35**.

## Transporte e Loading Service

**Observado diretamente:** o usuário informou a notificação de carregamento; os patches do
serviço em Purchase e Interact estão documentados no mesmo log (81/83, 106/108 e1056/1059).
O factory retorna Box `0x1729FA6EB60`, Data `0x1747C0206C0`, UID653; o Prefix de Interact229
captura exatamente essa mesma caixa. No seu Postfix, currentInteractable já não é Box.

**Não observado diretamente:** ativação/consumo da flag do serviço, início/fim de
PlaceBoxInPlacementArea, veículo escolhido, AddBox e UID efetivamente recebido pelo veículo.
A instrumentação não adicionou hooks nesses helpers nem leu a flag privada.

**Inferido:** o transporte relatado é compatível com a cadeia já estudada do serviço. Uma
flag marcada pelo postfix de Purchase pode ser consumida ao concluir Interact externo209.
Interact interno229 também atravessa o alvo patchado e não deve ser confundido com nova
aquisição. A prioridade400 compartilhada, sem before/after explícitos, não estabelece por
si só a ordem real de cada postfix. Não há timestamp direto para escolher definitivamente
qual invocação executou o carregamento ou provar que o destino recebeu UID653.

Assim, notificação é evidência visual confirmada; identidade da caixa até o Interact é
confirmada pelo log; **transporte da mesma UID para o veículo é parcialmente confirmado**.
O desaparecimento da Box do currentInteractable não prova sozinho destino, destruição ou
carregamento. Não foi observado segundo débito nem alteração do carrinho pelo serviço.

## Cobertura, perdas e falhas

No novo trecho não foram encontrados Warning/Error/Fatal, OBSERVER_FAILURE, LOAD_FAILED,
SKIPPED, RATE_LIMIT, captura falsa, snapshot incompleto, truncamento, reset de escopo,
scopeConsistent=False ou conflito de identidade. Os contadores de supressão são zero,
todos os pares de entrada/saída estão presentes e o epoch/thread/frame permaneceu estável.

Os números seq não precisam ser contíguos entre linhas: TraceCore reserva números também
para call IDs. A reserva dos oito call IDs e os17 registros explica a passagem de seq208
ao final da Fase05.3 para seq233 ao final desta captura; não é evidência de perda de logs.

Isso não valida todo hook ainda não exercitado. REGISTERED demonstra registro; não prova
que um método silencioso não foi inlinado, contornado ou não chamado. Os limites de amostragem
existem, embora não tenham sido sinalizados neste ciclo. Ausência de Finalizers limita a
observação de exceções sem Postfix; aqui os oito Postfix foram registrados normalmente.

CALLBACK_FIELDS1116 mostra OnProductPurchased=0 e OnPurchaseCompleted=0x1747B135240, como
na compra anterior. Esses ponteiros não demonstram invocação, assinantes ou recibo. Há
lacunas de callbacks, escrita direta, transporte por UID, saldo instrumentado e rede remota.

## Comparação das experiências

| Aspecto | Fase05.3 — Tomate | Fase05.4 — Cenoura |
| --- | --- | --- |
| ProductID | 187 | 169 |
| Presença anterior no carrinho | Ausente | **Presente, quantidade9** |
| Attempt / Purchase | 189 | 214 |
| UID / Box | 652 / 0x1729FA6ED20 | 653 / 0x1729FA6EB60 |
| BoxData | 0x174A4470740 | 0x1747C0206C0 |
| Financeiro | Spend195→Apply197 | Spend220→Apply222 |
| Float registrado / débito visual | 15.366757 / $15,37 | 5.0941434 / $5,09 |
| Quantidade do produto na lista | Ausente antes/depois | **9→9** |
| Total | 35→35 | **35→35** |
| CartData | 0x172AF8247C0 | Mesma0x172AF8247C0 |
| Redução/mutação instrumentada | Nenhuma registrada | Nenhuma registrada |
| Modo / Loading Service | Offline / habilitado | Offline / habilitado |
| Transporte | Notificação; UID do destino não observado | Mesma limitação |
| O que testa | Produto ausente não é adicionado pela compra | **Produto listado não sofre redução persistente nesta compra** |

As compras têm tentativas, instâncias de produto, BoxData e UIDs distintos; não são
repetições da mesma aquisição. O fato de os UIDs serem652/653 não foi usado como contador
de compras nem como prova universal de unicidade entre saves.

## Conclusão e recomendação técnica

**Confirmado para o cenário observado:** houve uma compra local de cenoura, uma operação
financeira compatível com o preço/débito visual e uma caixa identificada; o carrinho nativo
mantinha ProductID169 em9 e permaneceu9, total35. Não foi observada redução nativa funcional
nessa rota com os mods ativos. A primeira experiência não poderia decidir isso por produto
ausente; a segunda fornece evidência direta para o caso listado.

**Não estabelecido:** comportamento universal do jogo sem esses mods, multiplayer, outras
categorias, compra por scanner/delivery, casos rejeitados e efeitos fora das janelas de
captura. Não foi provada ausência de toda escrita transitória ou criado recibo universal.

Para uma futura decisão arquitetural, os resultados **sustentam avaliar uma compensação
pela operação nativa de carrinho para essa rota local**, pois a redução desejada não ocorreu.
Esta é uma recomendação de análise, não autorização de implementação nem seleção definitiva
de hook. Antes de aprovar um desenho, considerar:

- Um único fato de aquisição correlacionado a produto/comprador/caixa, sem tratar Spend,
  ApplyTransaction, Prefix/Postfix e Interact aninhado como descontos independentes.
- Identidade e ciclo de vida por sessão/UID, sem deduplicação apenas por produto+tempo e
  sem supor segurança de rede a partir destes testes offline.
- Checagem de eventual desconto nativo já ocorrido; confirmação não pode depender somente
  do retorno void, da variação de saldo ou da notificação de transporte.
- A semântica anteriormente inspecionada de ReduceCart é uma unidade por chamada e usa
  FirstItemID. Não chamar ReduceCart e ReduceProduct como duas operações nem editar Products
  diretamente. O caminho de escrita e seu efeito continuam sem teste autorizado nesta fase.
- Preservar a fonte nativa e o polling da HUD, mantendo delivery/limpeza separados e os
  casos sem confirmação suficiente sem mutação automática.

O ponto após fechamento de Purchase com evidência de caixa/financeiro é um candidato a
avaliar; não é declarado ponto universal seguro com base em duas compras bem-sucedidas.
Nenhuma sincronização, novo hook ou compra adicional foi implementada/executada.

## Preservação final

Somente este relatório e a nova cópia exclusiva da evidência foram escritos no workspace.
Código, DLLs, configurações, demais relatórios e logs anteriores foram preservados. O
LogOutput.log original foi conferido contra o hash integral acima após a auditoria.
O jogo não foi encerrado; o Codex não comprou, moveu caixas, alterou carrinho, dinheiro,
estoque, etiquetas ou saves. Sem instalação/remoção de mods, commits ou push.
