# Fase 05.8 — auditoria da segunda compra: maçã

Data da operação observada: 11/12/2026, America/Sao_Paulo. Auditoria somente de leitura
do log atual; única escrita autorizada desta etapa: este relatório. Nenhuma compra,
interação no jogo, reinicialização, alteração de código, DLL, configuração, save, commit
ou push foi realizada.

## 1. Resumo executivo

**A redução nativa correta e única da segunda compra está comprovada na captura. A cadeia
integral permanece parcialmente comprovada pelas limitações de instrumentação.**

O produto identificado no Purchase e na caixa é **ProductID 165**, associado à Maçã pelo
relato visual do usuário. A compra tem tentativa **245 no Observer** e **14 no Smart
Wholesale**, com caixa **UID 653**. Spend251 contém ApplyTransaction253, ambos com custo
**24.696**, compatível com **$24,70** exibidos e com a diferença dos saldos informados.

Há um candidato `confirmed` para165/UID653 e uma invocação de ReduceCart265 contendo
ReduceProduct267. Ambos registram a mesma redução **165:5→4**, sem alteração dos outros
quatro produtos. O total passa **34→33** e o principal emite `synchronized` para a mesma
tentativa14/produto165/UID653. A cenoura permanece8: os eventos da compra anterior não
foram contados como uma segunda redução da maçã.

Os registros não expõem MoneyTransition, saldos em memória, entrada HoldingInteract ou
conteúdo do ledger. A ligação UID→chamada de redução usa as mensagens do coordenador e
seu contrato, pois o hook ReduceCart não imprime UID/AttemptId do principal. Não foi
inventada uma prova independente desses elementos.

## 2. Fonte, preservação e relógios

Fonte de eventos: `BepInEx/LogOutput.log` da instalação atual do Supermarket Simulator.
Leitura compartilhada com FileAccess.Read/FileShare.ReadWrite; sem gravação, limpeza,
truncamento, renomeação ou bloqueio da escrita normal do jogo. Nenhum backup antigo
foi utilizado como fonte da segunda compra.

| Propriedade da leitura | Valor |
| --- | --- |
| Bytes lidos em memória |230.500 |
| Linhas |1171 de conteúdo, mais linha1172 vazia final |
| SHA-256 dos bytes lidos |`FADC444E4AA9CEDD210016776F4D5797A5F98D3939699AD9D7714371957A346C` |
| Última modificação observada |12/12/2026 02:08:11.5727796 UTC, ou **11/12/2026 23:08:11.5727796 −03:00** |
| Novo trecho da segunda compra |Linhas1148–1171;24.138 bytes acrescentados à leitura da05.7 |

Os primeiros206.362 bytes do arquivo atual têm SHA-256
`3C1FE5EAA75825F67B4C32C9AE4727CCB6705012EFE6235AB2073ABDB031FCCA`, igual ao hash
documentado na [auditoria05.7](phase-05.7-first-purchase-audit.md). Assim, a primeira
compra está preservada como prefixo idêntico do log atual, não reconstruída de backup.
Somente o relatório anterior foi consultado como referência interpretativa.

Os timestamps da tabela seguinte são **monoMs**, relógio monotônico do Observer. Não são
UTC nem horários civis. O Timestamp da linha395 informa12/12 01:51:47 GMT, mas não fornece
âncora exata por evento. Não foi atribuído horário civil à compra a partir do mtime do
arquivo. As mensagens confirmed/synchronized/Cart observed não imprimem relógio próprio;
seus instantes são delimitados apenas pela ordem das linhas adjacentes.

## 3. Identidades e escopo da correlação

| Identificador | Segunda compra |
| --- | --- |
| Observer session |`769deda8d0804451b0a18b58eec646bd` |
| Smart Wholesale session |`afdc30f709a1486a985f037f7399e53e` |
| Observer epoch / thread |4 / 1 |
| Smart Wholesale world |2 |
| Interact externo |call240, parent0 |
| Purchase / tentativa Observer |call245 / attempt245, parent240 |
| Tentativa Smart Wholesale |attempt14; numeração independente do Observer |
| PurchasableProduct |`0x21457BD6300` |
| ProductID |**165** |
| IPurchaser / PlayerPurchaser |`0x2145778CF30` |
| PlayerInteraction |`0x214574CBB40` |
| PlayerInstance nos registros Interact |`0x2145778FE00` |
| Box retornada |`0x214B63A5620` |
| BoxData |`0x214800EB4C0` |
| UID bruta |**653** |
| ViewID / ownerActor |Ausentes; não derivados da UID |
| CartData antes/depois |`0x212BA04B5C0` |
| Frame da compra / redução |155228 / 155229 |

O nome Maçã vem da identificação visual fornecida;165 é observado em gate/Purchase,
Spawn e BoxData, não inferido apenas pela quantidade5. PlayerInstance e PlayerPurchaser
são tipos diferentes: seus ponteiros não são igualados. Spawn não recebe comprador no
registro; sua associação usa parent245/attempt245 e o ProductID, não só o horário.

## 4. Cronologia completa

| Linha | monoMs | Evento e evidência |
| --- | ---: | --- |
|1148 |42535397.756 |Interact Prefix240, parent0, hold=True/custom=False; maçã165:5, total34 |
|1149 |42535398.094 |Gate externo Prefix242, parent240; produto165 e comprador identificado |
|1150 |42535398.243 |Gate242 retornaTrue, originalRan=True |
|1151 |42535398.344 |Purchase Prefix245, parent240, attempt245 |
|1152 |42535398.363 |CALLBACK_FIELDS: apenas leitura de ponteiros de delegates |
|1153 |42535398.393 |Gate interno Prefix248, parent245 |
|1154 |42535398.461 |Gate248 retornaTrue, originalRan=True |
|1155 |42535398.572 |Spend Prefix251, parent245, cost=24.696 |
|1156 |42535398.619 |ApplyTransaction Prefix253, parent251, mesmo comprador/custo |
|1157 |42535399.010 |ApplyTransaction Postfix253, originalRan=True, scopeConsistent=True |
|1158 |42535399.053 |Spend Postfix251, originalRan=True; fecha operação financeira |
|1159 |42535399.127 |SpawnBoxLocalMarket Prefix257, parent245, product165 |
|1160 |42535400.535 |Spawn Postfix257: Box/Data acima, boxProduct165, UID653 |
|1161 |42535401.529 |Interact interno Prefix260, parent245: mesmos Box/Data/ProductID/UID |
|1162 |42535402.648 |Interact interno Postfix260; interação atual já não é Box, carrinho inalterado |
|1163 |42535402.709 |Purchase Postfix245, retorno normal, originalRan=True;165:5,total34 |
|1164 |42535403.951 |Interact externo Postfix240, originalRan=True; mesma CartData,165:5,total34 |
|1165 |Sem relógio próprio; entre1164 e1166 |Principal: `confirmed|attempt=14|product=165|uid=653|world=2` |
|1166 |42535411.517 |ReduceCart Prefix265, parent0/attempt0; frame155229, salesType0, FirstItemID165, item165:5 |
|1167 |42535411.592 |ReduceProduct Prefix267, parent265; mesmos argumentos e estado anterior |
|1168 |42535411.799 |ReduceProduct Postfix267: delta165:-1;165:4, outros pares intactos |
|1169 |42535411.828 |ReduceCart Postfix265: originalRan=True, scopeConsistent=True, mesmo delta165:-1 |
|1170 |Sem relógio próprio; após1169 |Principal: `synchronized|attempt=14|product=165|uid=653` |
|1171 |Sem relógio próprio; após1170 |Cart observed: cinco IDs,33, native box total matches=True |

Árvore registrada:

```text
Interact240
├─ CanBePurchased242 → true
└─ Purchase245 [produto165]
   ├─ CanBePurchased248 → true
   ├─ Spend251
   │  └─ ApplyTransaction253
   ├─ Spawn257 → Box UID653 / produto165
   └─ Interact260 → mesma caixa no Prefix

Frame seguinte: ReduceCart265
└─ ReduceProduct267 → delta165:-1
```

ReduceCart começa7,566ms após o registro de retorno externo, no frame seguinte.
Os tempos incluem logging/Observer e não medem isoladamente desempenho do jogo.
HoldingInteract e MoneyTransition não possuem eventos independentes nessa captura.

## 5. Financeiro: fatos, relato visual e lacunas

**Fatos registrados:** uma invocação Spend251 contém uma ApplyTransaction253. Cada método
tem um Prefix e um Postfix, mesmo purchaser/attempt/custo, ambos retornam normalmente com
original executado. O parâmetro float é **24.696**, que arredonda para **24,70**.
Não contar Spend e Apply, nem Prefix e Postfix, como cobranças independentes.

**Evidência visual fornecida:** saldo13.226,43→13.201,73. A subtração dos valores exibidos
é24,70, igual ao preço exibido. Isso corrobora uma cobrança compatível, sem transformar
valores arredondados em saldo bruto de precisão Single ou identificador da compra.

**Limitação:** o Observer não imprime saldos antes/depois de ApplyTransaction nem evento
MoneyTransition. A linha1165 declara aprovação pelo classificador do principal, cujo
contrato exige transição financeira e débito compatível na mesma Progression. É confirmação
interna da condição, não uma segunda trilha independente com valores para recalcular o
débito em memória. Não reconstruir saldos brutos a partir do custo ou do saldo visual.

Há zero RequestPurhcase_RPC e NetworkBox.Setup_Broadcast na segunda compra; os eventos
mostram connected=False. Isso confirma contexto local observado, sem validar multiplayer.

## 6. Sincronização e integridade dos produtos

Há exatamente **um confirmed** (1165) e **um synchronized** (1170) de attempt14/165/UID653.
Entre eles, o Observer registra **uma invocação de ReduceCart265** e seu filho
**ReduceProduct267**, cada um com Prefix/Postfix. Trata-se de uma operação encaminhada,
não duas compensações.

Argumento observado: `salesType=0`, equivalente a PRODUCT; `first=165,id=165,q=5`.
O retorno normal inclui delta `165:-1`. Não houve RemoveProduct, ReduceProductNetwork,
RemoveProductNetwork, SetItemCountNetwork, AddCart, MarketShoppingCart.Purchase/CleanCart
ou CartManager.SyncCartData_RPC registrado no novo trecho.

| Produto na lista | ID / FirstItemID | Antes | Depois | Delta |
| --- | --- | ---: | ---: | ---: |
|Maçã |165 / 165 |5 |4 |−1 |
|Outro produto |176 / 176 |6 |6 |0 |
|Outro produto |175 / 175 |6 |6 |0 |
|Outro produto |183 / 183 |9 |9 |0 |
|Cenoura da primeira compra |169 / 169 |8 |8 |0 |
|**Total** | |**34** |**33** |**−1** |

Identidade CartData `0x212BA04B5C0` permanece estável. Os snapshots1148–1164 e os Prefixes
1166/1167 ainda mostram5/34. Os Postfixes1168/1169 mostram4/33 e os demais quatro pares
iguais. A leitura1171 também confere com o total nativo em caixas. Nenhuma linha sumiu
ou foi acrescentada. Os nomes dos outros três produtos não foram presumidos pelo ID.

**Correlação qualificada:** spawn/interação usam a mesma identidade física de caixa;
confirmed/synchronized usam a mesma sessão, attempt14, produto165 e UID653. O hook de
redução, executado fora de Purchase, registra attempt0/parent0 e não carrega UID. A ligação
call265→UID653 é sustentada pelos eventos do coordenador e pelo contrato de sua emissão,
corroborados pelo delta entre eles, mas não há token comum explícito nos dois emissores.
Não atribuir artificialmente attempt14 ou parent245 ao ReduceCart do Observer.

`item=data=0` é o formato do snapshot do argumento, não evidência de ItemQuantity nulo.
O ponteiro de ItemQuantity/CartManager nesse hook não é publicado. O código usa o registro
nativo existente, mas essa identidade específica não pode ser conferida independentemente
por ponteiro no log. Preços e listas de outras categorias também não são publicadas pelo
Observer; o principal declara sua pós-verificação sem expor esses snapshots.

## 7. Comparação com a primeira compra de cenoura

Ambas estão na mesma sessão atual, epoch4/world2 e mesma CartData, sem confundir os
domínios de AttemptId. A segunda inicia aproximadamente475,5s após a primeira.

| Aspecto | Primeira: Cenoura | Segunda: Maçã |
| --- | --- | --- |
|Linhas do ciclo principal |1124–1147 |1148–1171 |
|ProductID |169 |165 |
|Tentativa Observer / principal |214 / 4 |245 / 14 |
|Interact externo / interno |209 / 229 |240 / 260 |
|PurchasableProduct |`0x214576E0000` |`0x21457BD6300` |
|Spend → ApplyTransaction |220 → 222 |251 → 253 |
|Custo float / exibição |5.0941434 /5,09 |24.696 /24,70 |
|Spawn / UID |226 /652 |257 /653 |
|Box |`0x214B63A57E0` |`0x214B63A5620` |
|BoxData |`0x2149B01CA80` |`0x214800EB4C0` |
|ReduceCart → ReduceProduct |234 → 236 |265 → 267 |
|Frames compra → redução |73585 → 73586 |155228 → 155229 |
|Argumento FirstItemID / SalesType |169 /0 |165 /0 |
|Delta observado |169:−1 |165:−1 |
|Quantidade do produto |9→8 |5→4 |
|Total |35→34 |34→33 |
|confirmed / synchronized |1141 /1146 |1165 /1170 |

Na sessão completa são duas compras e duas reduções externas, uma de cada produto/UID.
No trecho da maçã há somente uma de cada. A diferença de UID652→653 não foi usada como
contador de compras; cada identidade foi capturada separadamente no retorno de seu spawn.
Não inferir outras compras da diferença entre attempt4 e14: são tokens internos de chamadas,
não um contador de aquisições concluídas.

## 8. Deduplicação, timeout e qualidade da captura

No novo trecho não há duplicate_uid, outcome_unknown, stale_or_changed, inconclusive_or_rejected,
reset, bloqueio, timeout declarado, Warning/Error/Fatal/Exception, perda declarada de
captura, snapshot incompleto, scopeConsistent=False, supressão positiva ou truncamento.
Todas as invocações do ciclo têm entrada/saída, no mesmo frame/thread/epoch; somente a
compensação ocorre no frame seguinte. Não se interpreta a ausência de erros como a prova
do sucesso: a prova da redução são os eventos e os deltas nativos observados.

Não há candidato repetido nem segunda redução de165 até a última linha1171. A UID653
reaparece no Interact interno como a mesma Box/Data, não como outra caixa. A inserção no
ledger acontece antes da mensagem confirmed pelo contrato do núcleo, mas não possui
evento/dump próprio. Deduplicação por replay real, erro após reserva, concorrência e
desconto assíncrono de outro mod não foram exercitados por este experimento.

CALLBACK_FIELDS1152 registra OnProductPurchased=0 e OnPurchaseCompleted=`0x2147A97FAB0`.
Não mostra assinantes ou invocações; não permite concluir ausência de callbacks repetidos.
O Observer mantém correlação diagnóstica INFERIDO e conclusão de compra NAO_IDENTIFICADO
por projeto, sem invalidar os fatos específicos de entrada/saída/identidades que registrou.

O arquivo termina logo após a confirmação de total33; não há janela extensa posterior
para excluir efeitos tardios. Escritas diretas transitórias revertidas entre snapshots
podem escapar aos hooks. A manutenção do conteúdo anterior por hash não representa
congelamento do log: o jogo permanece livre para acrescentar registros.

Não foram detectadas exceções novas no trecho da maçã. Os avisos de inicialização da
mesma sessão já descritos na05.7 não são atribuídos à segunda compra nem repetidos como
uma falha nova. Configuração atual lida: `PhysicalPurchases = true` na linha35 do cfg do
Smart Wholesale; eventos confirmados/despachados também são compatíveis com seus gates.
Não há histórico por chave/timestamp de SettingChanged para auditar todas as alterações.

## 9. Resultado por objetivo e conclusão

| Objetivo | Resultado |
| --- | --- |
|Identificar maçã |ProductID165 diretamente capturado; nome fornecido visualmente |
|Tentativa e caixa |Observer245 / principal14; UID653, Box/Data identificadas |
|Cadeia financeira |Uma Spend251→Apply253; custo24.696 compatível com débito visual24,70. MoneyTransition/saldos brutos não publicados |
|Candidato confirmado |Linha1165: attempt14,165,UID653,world2 |
|Chamadas de redução |Uma ReduceCart265 contém uma ReduceProduct267;1166–1169 |
|FirstItemID / SalesType |165 /0(PRODUCT), diretamente no argumento |
|Redução exata |Delta165:−1, quantidade5→4; total34→33 |
|Outros quatro produtos |176:6,175:6,183:9,169:8 permanecem intactos |
|Duplicidade/repetição/timeout/incerteza |Nenhuma registrada na nova compra; replay e casos adversos não testados |
|Comparação com cenoura |Operações distintas por produto, instância, tentativa, Box/Data/UID e chamadas; cenoura não sofre nova redução |

**Conclusão técnica: compensação desta segunda compra aprovada quanto ao delta nativo
correto e único observado; cadeia integral parcialmente comprovada.** A experiência
corrobora o mesmo fluxo validado na cenoura, agora com outro produto, UID e custo, sem
diminuir os demais itens. O relato de saldos acrescenta evidência financeira independente
em valores exibidos, sem preencher a ausência de transição/saldos brutos no log.

Pendências permanecem: prova independente do hook MoneyTransition e débito bruto,
HoldingInteract, ledger/reserva e vínculo explícito entre UID e call de compensação;
validação de replay/reentrada, falhas e efeitos tardios. O log não instrumenta destino
veicular; nenhuma chegada de UID a veículo foi inferida nesta auditoria.
Não implementar correções nem executar novos testes no jogo nesta etapa.
