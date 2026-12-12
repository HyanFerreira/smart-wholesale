# Fase 05.7 — auditoria da primeira sincronização real

Data da operação observada: 11/12/2026, America/Sao_Paulo. Auditoria somente de leitura;
única escrita desta etapa: este relatório. Não houve compras, controle do jogo, alteração
de código, DLL, configuração, estoque, dinheiro, save, commit ou push.

## 1. Resumo executivo

**Resultado geral: parcialmente comprovado, com sincronização nativa desta operação confirmada.**
O log atual contém uma compra de Cenoura, ProductID169, Box UID652, seguida de um candidato
`confirmed` do Smart Wholesale e uma única chamada externa a CartManager.ReduceCart.
O método encaminha para ReduceProduct, cujo pós-estado altera exclusivamente169:9→8;
CartData permanece a mesma e o total passa35→34. Há também um evento `synchronized` com
os mesmos attempt/product/UID do candidato. Não é conclusão baseada apenas na HUD.

A cadeia financeira Spend→ApplyTransaction está diretamente registrada uma vez, com
custo5.0941434, compatível com5,09 exibidos. **Saldos brutos e MoneyTransition não são
impressos pelo log atual**: o débito efetivo é declarado pelo critério interno que emitiu
`confirmed`, mas não pode ser recalculado independentemente dos registros financeiros.
HoldingInteract, inserção no ledger e identidade da caixa recebida pelo veículo também
não possuem eventos diretos. Essas lacunas impedem chamar toda a auditoria de plenamente
comprovada, embora o decremento correto e único esteja confirmado neste caso.

## 2. Fonte atual, identidade da sessão e limites

Fonte exclusiva de eventos: `BepInEx/LogOutput.log` da instalação atual. Não foram usados
backups como fonte de compras ou comparados IDs entre sessões antigas. A leitura foi feita
com FileAccess.Read/FileShare.ReadWrite, sem bloquear a escrita normal do jogo.

Conteúdo lido:206.362bytes;1147 linhas de conteúdo e linha1148 vazia final.
SHA-256 da sequência de bytes lida em memória:
`3C1FE5EAA75825F67B4C32C9AE4727CCB6705012EFE6235AB2073ABDB031FCCA`.
Não foi criada cópia bruta adicional nesta fase. O hash identifica o recorte efetivamente
lido; o processo aberto pode acrescentar mensagens posteriormente.

Última modificação observada:12/12/2026 02:00:16.2101425 UTC, equivalente a
**11/12/2026 23:00:16.2101425 −03:00**. O evento Timestamp na linha395 informa
12/12 01:51:47 GMT (11/12 22:51:47 local), mas não ancora cada linha seguinte.
`monoMs` é relógio monotônico do Observer; não converter em horário civil exato.
Eventos do principal `confirmed`/`synchronized` não imprimem relógio/frame próprios;
seu horário só pode ser delimitado pela ordem das linhas adjacentes.

| Identidade | Valor |
| --- | --- |
| Observer session | `769deda8d0804451b0a18b58eec646bd` |
| Smart Wholesale session | `afdc30f709a1486a985f037f7399e53e` |
| Observer epoch/thread |4/1 |
| Smart Wholesale world |2 (linha1141); não equivale ao epoch do Observer |
| Compra Observer |call/attempt214 |
| Compra Smart Wholesale |attempt4; outro domínio de numeração |
| Interact externo/interno |209/229 |
| PurchasableProduct |`0x214576E0000` |
| IPurchaser/PlayerPurchaser |`0x2145778CF30` |
| PlayerInteraction |`0x214574CBB40` |
| PlayerInstance no Interact |`0x2145778FE00` (tipo distinto do purchaser) |
| Box / BoxData |`0x214B63A57E0` / `0x2149B01CA80` |
| ProductID / UID |169/652 |
| CartData |`0x212BA04B5C0` |
| Compra / compensação |frame73585 / frame73586 |

ViewId e ownerActor da caixa estão vazios; não foram preenchidos por UID ou suposição.
A DLL instalada foi apenas lida para conferir o hash aprovado0.4.0:
`A495691A549F158B647619F5DFC5E31659892BC35FC01056E9A171BF155FC99A`.
Fontes existentes foram consultadas somente para interpretar mensagens; análise de código
não será apresentada como evento independente capturado no jogo.

## 3. Evidência visual informada

Relato independente do usuário: Cenoura,9→8caixas, total35→34, estoque anterior(0/8),
valor5,09, caixa carregada no veículo e atualização da HUD/lista nativa. Não foi realizada
nova inspeção visual ou extração de identificadores a partir de imagens nesta etapa.

O estado anterior de estoque é corroborado nas linhas1098–1100: ProductID169, zero caixas,
duas posições etiquetadas, capacidade4+4=8, problems=None. Isso não é evidência de chegada
ao veículo nem de alteração posterior dos racks. Não houve conversão de conteúdo/peso em caixas.

## 4. Cronologia completa da operação

Todos os horários abaixo são `monoMs` do Observer. A captura não registra HoldingInteract
nem MoneyTransition como eventos independentes; não foram inseridos horários fictícios.

| Linha | monoMs | Evento e relação |
| --- | ---: | --- |
|1123 |Não impresso |Principal: `blocked=scene changed`; reset anterior à interação elegível, sem indicar falha da compra seguinte |
|1124 |42059726.373 |Interact Prefix209, parent0, hold=True/custom=False; CartData169:9,total35 |
|1125 |42059731.335 |CanBePurchased Prefix211, parent209; produto169/purchaser identificado |
|1126 |42059731.553 |Gate211 retornaTrue, originalRan=True |
|1127 |42059732.267 |Purchase Prefix214, parent209, attempt214; mesma instância/produto/comprador |
|1128 |42059733.168 |CALLBACK_FIELDS; somente ponteiros de delegates, não invocações |
|1129 |42059733.239 |Gate interno Prefix217, parent214 |
|1130 |42059733.277 |Gate217 retornaTrue, originalRan=True |
|1131 |42059734.124 |Spend Prefix220, parent214, cost5.0941434 |
|1132 |42059736.499 |ApplyTransaction Prefix222, parent220, mesmo purchaser/cost/attempt |
|1133 |42059738.436 |ApplyTransaction Postfix222, originalRan=True, escopo consistente |
|1134 |42059739.126 |Spend Postfix220, originalRan=True; fecha a cadeia financeira |
|1135 |42059740.430 |SpawnBoxLocalMarket Prefix226, parent214, produto169 |
|1136 |42059744.318 |Spawn Postfix226: Box/Data acima, ProductID169, UID652, originalRan=True |
|1137 |42059745.678 |Interact interno Prefix229, parent214: mesma Box/Data/UID652 |
|1138 |42059778.506 |Interact interno Postfix229; currentInteractable já não é Box, carrinho ainda9/35 |
|1139 |42059808.307 |Purchase Postfix214; retorno normal/originalRan=True, carrinho ainda9/35 |
|1140 |42059859.787 |Interact externo Postfix209; originalRan=True, mesma CartData, ainda9/35 |
|1141 |Entre1140 e1142; sem relógio próprio |Principal: `confirmed|attempt=4|product=169|uid=652|world=2` |
|1142 |42059873.384 |ReduceCart Prefix234, parent0/attempt0, frame73586; SalesType0, FirstItemID169, item169:9 |
|1143 |42059873.621 |ReduceProduct Prefix236, parent234; mesmos argumentos e baseline |
|1144 |42059873.941 |ReduceProduct Postfix236: delta169:-1, mesma CartData, demais pares iguais |
|1145 |42059874.028 |ReduceCart Postfix234: delta169:-1, originalRan=True e escopo consistente |
|1146 |Após1145; sem relógio próprio |Principal: `synchronized|attempt=4|product=169|uid=652` |
|1147 |Após1146; sem relógio próprio |Cart observed: cinco IDs,34, native box total matches=True |

O início de ReduceCart ocorre13,597ms após o registro de retorno externo; frame seguinte
73586 versus73585. Esses tempos incluem custo do logging/Observer, não são benchmark nativo.

Árvore diretamente observada:

```text
Interact209
├─ Gate211 → true
└─ Purchase214
   ├─ Gate217 → true
   ├─ Spend220
   │  └─ ApplyTransaction222
   ├─ Spawn226 → Box UID652, ProductID169
   └─ Interact229 → mesma Box/Data/UID no Prefix

Frame seguinte: ReduceCart234
└─ ReduceProduct236 → delta169:-1
```

Antes da compra,1111–1122 contêm Interact191/193,197,200,203/205 sem Purchase, com snapshots
inalterados. Não foram atribuídos à aquisição por proximidade temporal. Interact interno229
e os pares Prefix/Postfix não representam compras adicionais.

## 5. Aquisição e financeiro

**Comprovado diretamente:** um Purchase214 de169 e uma Box retornada pelo Spawn226 filho
dessa tentativa; a mesma referência de Box e BoxData, ProductID e UID reaparece no Interact229.
Gates externo e interno true; todos os pares do ciclo fecham com original executado e
scopeConsistent=True, no mesmo epoch/frame/thread. O Observer continua emitindo
correlation=INFERIDO/purchaseConclusion=NAO_IDENTIFICADO por seu contrato diagnóstico.

Spend220 contém Apply222. Há **um Prefix e um Postfix de cada**, mesmo comprador e custo;
não são duas cobranças. Custo float5.0941434 arredonda para5,09, compatível com o relato.
Não houve outro Spend/Apply ou RequestPurhcase_RPC registrado na sessão. connected=False.

**Confirmação interna, sem valores independentes de saldo no log:** linha1141 só é emitida
quando o núcleo0.4.0 aceita a cadeia, inclusive uma MoneyTransition filha, débito compatível
na mesma Progression e retornos normais. A implementação exige essa verificação, mas a
mensagem não imprime saldos antes/depois, instância Progression, delta real ou transição.
Logo, não é possível recalcular o débito efetivo a partir do log ou auditar separadamente
o hook MoneyTransition apenas com esses registros. O usuário informou o valor observado,
não forneceu um par novo de saldos para comparação independente.

HoldingInteract como ancestral físico também é requisito do classificador, mas não integra
os21 alvos do Observer nem recebe linha própria no principal. Há declaração interna de
aprovação desse requisito; não uma árvore de HoldingInteract diretamente reconstruível no log.

## 6. Candidato, compensação e ligação entre identificadores

Linha1141 registra um candidato confirmado para attempt4/169/UID652;1146 registra sucesso
para o mesmo trio e sessão. Box169/UID652 havia sido observada diretamente em1136/1137.
Há **uma** confirmação e **uma** sincronização em toda a sessão lida.

A redução aparece em1142–1145: uma invocação de ReduceCart234 contendo ReduceProduct236.
Argumentos observados: `salesType=0` (PRODUCT), `first=169,id=169,q=9`.
O Postfix registra delta169:-1 e o principal emite `synchronized` somente após pós-verificação.
ReduceProduct é encaminhamento interno, não segunda compensação. Não há RemoveProduct,
ReduceProductNetwork, SetItemCountNetwork ou outra API de redução observada.

**Limite explícito da correlação:** o Observer vê o despacho fora de Purchase, com
parent0/attempt0; ReduceCart não recebe UID e o log não grava o token de despacho vinculando
call234 a attempt4. A atribuição usa o mesmo produto/UID nos eventos do coordenador,
o contexto único da sessão e o contrato do emissor `synchronized`, corroborado pelo delta
nativo entre eles. Não foi inventado parent214 ou attempt4 no evento do Observer.
É ligação sustentada pelos registros de aplicação e implementação, não apenas pelo intervalo
de tempo; falta identificador comum explícito entre o call234 e a UID para prova independente total.

O campo `item=data=0` é o CartTrace usado para formatar os pares do argumento: não comprova
ItemQuantity nulo. O Observer não registra o ponteiro original do ItemQuantity/CartManager
nesse hook; uso da instância nativa existente é garantido pelo caminho implementado, não
auditável por comparação de ponteiros de argumento nesse log. CartData global é registrada.

## 7. Integridade do carrinho

Snapshots completos de1124 até1140 mantêm CartData `0x212BA04B5C0`,169:9,total35.
Prefix1142/1143 ainda lê esse estado; Postfix1144/1145 mantém identidade e muda só169.

| Registro | FirstItemID / ProductID | Antes | Depois | Delta |
| --- | --- | ---: | ---: | ---: |
|r0 |165/165 |5 |5 |0 |
|r1 |176/176 |6 |6 |0 |
|r2 |175/175 |6 |6 |0 |
|r3 |183/183 |9 |9 |0 |
|r4 — Cenoura |169/169 |9 |8 |−1 |
|Total dos cinco produtos | |35 |34 |−1 |

Linha1147 confirma total34 com o total nativo em caixas. São cinco IDs antes e depois;
nenhuma linha removida/adicionada e nenhum dos outros quatro produtos perdeu quantidade.
O relato visual da HUD/lista nativa corrobora os snapshots; não é a única evidência.

O Observer cobre ProductInCarts e seus pares; não publica preços nem todas as listas de
furniture/buckets/floorboxes. A pós-verificação do principal lê essas categorias, porém o
log `synchronized` não imprime seus snapshots. Integridade independente dessas categorias
e ausência de toda escrita transitória entre amostras não são comprovadas pelo Observer.
O arquivo termina logo após1147: não há janela posterior extensa para excluir efeitos tardios.

## 8. Deduplicação, transporte e segurança

**Observado:** UID652 aparece no spawn e no Interact interno como a mesma caixa; no segundo
evento o Observer informa `identity_seen_again_not_another_purchase`. Não é um segundo spawn.
Há uma compra, um candidato confirmado, uma redução externa e uma sincronização nesta sessão.
Não há duplicate_uid, outcome_unknown, nova tentativa ou segunda compensação registrada.

**Comprovado por código, declarado indiretamente pela execução:** `confirmed` é emitido
depois de `_seen.Add(uid)` e enfileiramento; o ledger permanece em memória até fronteira
de mundo. UID é reservada antes do despacho e não é reaberta por falha/desabilitação.
`synchronized` exige delta exato e revisão consistente. Portanto a linha1141 declara um
caminho que já registrou UID652, mas não há dump/evento específico do ledger que permita
inspecionar seu conteúdo independentemente. Nenhuma repetição controlada foi realizada
para exercitar dedupe no jogo nesta auditoria.

Uma repetição da mesma UID no mesmo mundo deve ser recusada pelo código. Não afirmar
impossibilidade universal de segunda redução: hooks podem ter lacunas, outro mod pode
escrever diretamente/mais tarde, mundo/sessão pode mudar e UID não é universal entre saves.
A única compra real não testa reentrada, replay, falha após redução ou compras rápidas.

CALLBACK_FIELDS1128 contém OnProductPurchased=0 e OnPurchaseCompleted=`0x2147A97FAB0`;
ponteiros não são invocações nem assinantes. Não há evidência de callback repetido, mas
também não há cobertura que prove ausência de toda invocação de callback.

**Transporte:** o usuário relata caixa no veículo; log comprova identidade até o Prefix
do Interact interno. Seu Postfix já não encontra Box na interação, o que não prova destino.
Não há evento AddBox/veículo com UID652 nem ativação/consumo da flag do Loading Service.
Transporte da mesma UID ao veículo permanece relato visual, sem prova técnica de identidade
do destino. O sucesso de sincronização não depende desse transporte pelo desenho implementado.

## 9. Configuração, falhas e qualidade da captura

Config atual `BepInEx/config/smartwholesale.plugin.cfg`: seçãoSynchronization na linha30,
`PhysicalPurchases = true` na35. Modificação observada11/12/2026 22:58:11.1096442−03:00.
Outros valores atuais: Warehouse=true, ShowByDefault=true, ToggleKey=F8, Scale=1.
Não há histórico de mudanças por chave no log; mtime não prova sozinho o instante de
ativação em memória ou ausência de outras edições transitórias.

O código instalado verifica ConfigEntry.Value na captura/retorno/dispatcher. A confirmação
e o sucesso1141/1146 são evidência de aplicação de true no fluxo, não só do conteúdo do cfg.
Não há evento explícito com valor/horário de SettingChanged; não é possível reconstruir
seu instante ou certificar ausência de alteração inesperada em toda a sessão.

No trecho1111–1147: nenhum Warning/Error/Fatal/Exception, perda declarada de captura,
scopeConsistent=False, complete=False, truncamento, supressão positiva, duplicate_uid ou
outcome_unknown. Todos os Prefix/Postfix pertinentes fecham. Isso descreve a qualidade
do trecho, não prova universal de cobertura de hooks ainda não exercitados.

Na sessão inteira há zero linhas de nível Error/Fatal e zero avisos/erros do principal;
zero eventos Observer SKIPPED/LOAD_FAILED/OBSERVER_FAILURE/RATE_LIMIT. Há avisos anteriores:

- Linha14: substituição de assinatura Class::Init pelo Il2CppInterop.
- Linhas21–27: UniverseLib/TypeLoadException no cache de tipos.
- Linhas189–580:23 avisos HarmonyX de enumeração/resolução de tipos, incluindo ThreadingHelper580.
- Linhas985–990: patch/iCalls de AssetBundle indisponíveis e bundle moderno UniverseLib não carregado.
- Linhas992–996: categoria SmartScanner duplicada no Configuration Manager.

Esses avisos não são atribuídos à compra ou tratados como prova de falha da compensação.
Também não foram omitidos sob a afirmação genérica “nenhuma exceção na sessão”.

## 10. Resultado individual e conclusão

| Verificação | Resultado | Evidência / limitação |
| --- | --- | --- |
|Versão0.4.0 carregada |Comprovado |180/182/184 e hash instalado aprovado |
|Compra169 por interação externa |Comprovado no trace; proveniência completa parcial |1124–1140; HoldingInteract não tem evento próprio |
|Compra retornou com original executado |Comprovado |1139, call214 |
|Box169/UID652 gerada e reencontrada |Comprovado |1136/1137, mesmas referências |
|Uma cadeia financeira |Comprovado |Spend220 contém Apply222,1131–1134 |
|Custo compatível com5,09 |Comprovado |float5.0941434 e relato visual |
|Débito efetivo e MoneyTransition |Parcialmente comprovado |Critério interno aceito; saldos/delta/transição não expostos no log |
|Candidato169/UID652 |Comprovado |1141, attempt4/world2 |
|Uma chamada externa ReduceCart |Comprovado na captura |1142/1145; ReduceProduct236 é filho |
|FirstItemID169 / PRODUCT0 |Comprovado |Argumentos1142/1143 |
|Mesmo ItemQuantity nativo por ponteiro |Não comprovado independentemente |Hook não imprime essa referência; código utiliza registro existente |
|Cenoura9→8, total35→34 e outros quatro preservados |Comprovado |Snapshots1142–1145 e total1147 |
|Vínculo compensação→UID |Parcialmente comprovado |confirmed/synchronized mesmo trio; call234 não carrega UID/attempt4 |
|UID inserida/consumida no ledger |Parcialmente comprovado |Caminho emissor após `_seen.Add`; sem evento direto do ledger |
|Sem segunda compensação nesta captura |Comprovado |Uma invocação externa, um synchronized; nenhuma adicional até1147 |
|Deduplicação em repetição real |Não exercitado |Sem replay autorizado/real capturado |
|Mesma caixa recebida pelo veículo |Não comprovado por identificadores |Relato visual; sem UID de destino |
|PhysicalPurchases ativo na operação |Comprovado pelo caminho funcional e cfg atual |true na35, confirmação e despacho sob gates; sem timestamp do SettingChanged |
|Ausência de mudança inesperada de configuração |Não comprovada universalmente |Valores atuais coerentes, histórico por chave ausente |
|Falha/inconsistência na operação |Nenhuma registrada |Trecho completo e pós-estado exato; não inferir sucesso apenas desse silêncio |

**Conclusão: parcialmente comprovado para a cadeia integral solicitada; compensação correta
e única da compra169/UID652 comprovada na janela observada.** Não há evidência de reprovação
ou desconto incorreto neste experimento. O principal declarou aquisição e sucesso, e o
Observer corroborou uma redução nativa−1 no produto correto com os demais quatro intactos.
As lacunas de financeiro bruto, ledger, HoldingInteract, vínculo explícito UID→call de
redução e destino veicular impedem uma comprovação independente completa de todos os hooks.

Nenhuma correção ou ampliação de instrumentação foi realizada. Se for necessária prova
independente dessas lacunas, uma etapa futura deverá autorizar diagnóstico adicional e
preservação de eventos correspondentes; esta auditoria não autoriza nova compra ou mudança.
