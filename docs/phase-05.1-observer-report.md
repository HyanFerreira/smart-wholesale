# Fase 05.1 — observador temporário de compras

Data: 2026-12-11, America/Sao_Paulo. **Preparado para instalação manual futura; não instalado.**
Observador independente **0.1.0**, GUID/Harmony owner `smartwholesale.observer.phase051`,
nome BepInEx `Smart Wholesale Observer`. Não implementa sincronização ou recibo de aquisição.
Compatibilidade dos detours IL2CPP em execução permanece pendente; não foi iniciado o jogo.

## Estado inicial e preservação

HEAD inicial: `f8b342593b72b66146b025c6511d02b9c9a30285`, marco aprovado da 0.3.0.
Única mudança inicial: `?? docs/phase-05-sync-investigation.md`. Seu conteúdo, tamanho e
modificação foram preservados, assim como os demais arquivos preexistentes do repositório.
O relatório da Fase 05 foi lido integralmente e não foi alterado.

Evidências novas ficam em `artifacts/phase05-1/`: plano/decisões, baselines do Git/repositório/
instalação, builds, testes, verificação estática, inspeção de getters e comparação final.
Nenhum reset, clean, stash, checkout destrutivo, commit ou push foi realizado.
Não foram alterados a solução existente, o projeto principal ou suas configurações.

## Arquitetura implementada

| Arquivo novo | Responsabilidade |
| --- | --- |
| `src/SmartWholesale.Observer/SmartWholesale.Observer.csproj` | Biblioteca net6.0 x64, C# 10; referências locais, Private=false; sem PackageReference/ProjectReference |
| `Plugin.cs` | Identidade própria, catálogo de 21 assinaturas, registro isolado de pares Prefix/Postfix e inventário Harmony |
| `Hooks.cs` | Adaptadores tipados; todos void; argumentos, __result e __runOriginal somente por valor; apenas __state próprio é out |
| `ObserverRuntime.cs` | Contenção de falhas, relógio monotônico, thread/frame, captura limitada, emissão e contexto de vida |
| `NativeRead.cs` | Leituras delimitadas de campos/coleções, caixa, comprador, rede e callbacks; nenhum método de compra/redução invocado |
| `TraceCore.cs` | Regras puras de sessão/pilha por thread, epoch, limites, identidades locais, snapshots e formatação |
| `CompilerAttributes.cs` | Atributos locais de compilador para os wrappers Nullable incompletos do Unity instalado |
| `tests/SmartWholesale.Observer.Checks/` | Console net8 com testes das regras reais, sem carregar Unity/jogo |
| `scripts/Build-Observer.ps1`, `Test-Observer.ps1` | Build separado e inspeção Cecil offline; nenhum comando de instalação/execução do jogo |

Não há dependência funcional da HUD principal ou de outros mods, configuração própria,
RPC próprio, transmissão de identidade, telemetria, persistência de compras ou segundo carrinho.
Não foram adicionados componentes Unity nem callbacks Update. Referências nativas existem
somente durante a chamada de observação; __state contém dados gerenciados, números e strings,
não objetos Unity/interop retidos entre Prefix e Postfix. Não há varredura de cena por frame.

## Métodos preparados e assinaturas

**21 alvos com assinaturas conferidas estaticamente. Nenhum foi observado em execução nesta
fase.** O futuro log `REGISTERED` significa registro do patch, não validação do comportamento;
falha de resolução/detour é `SKIPPED`, com motivo. Não há fallback por overload aproximado.

| Tipo | Métodos / parâmetros | Observação preparada |
| --- | --- | --- |
| PurchasableProduct | `bool CanBePurchased(IPurchaser)` | Produto/comprador, entrada, bool retornado e __runOriginal; gate, não recibo |
| PurchasableProduct | `void Purchase(IPurchaser)` | Nova tentativa local diagnóstica, produto/comprador, entrada/saída e snapshots |
| BoxGenerator | `Box SpawnBoxLocalMarket(ProductSO, Vector3, Quaternion)` | ProductID de entrada e Box retornada, m_Data, ProductID, m_UID e viewIdField; fora da tentativa não vira aquisição |
| PlayerPurchaser | `void Spend(float)` | Valor recebido, papel de rede e contexto local; não significa aceite |
| PlayerPurchaser | `void ApplyTransaction(float)` | Entrada/saída da execução observada; não é recibo específico sem correlação |
| PlayerPurchaser | `void RequestPurhcase_RPC(float)` | Grafia real preservada; não associa recebimento a envio remoto por horário/valor |
| NetworkBox | `void Setup_Broadcast(int id, bool newBox)` | Dados antes/depois; referência de Box, m_BoxData, UID e ViewId separados |
| PlayerInteraction | `void Interact(bool holdInteraction, bool customInteraction)` | Contexto, reentrada, jogador, currentInteractable se for Box, UID/ViewId quando legíveis |
| CartManager | `void AddCart(ItemQuantity, SalesType)`; `void ReduceCart(ItemQuantity, SalesType)` | Argumento e snapshots completos dentro do limite; calls aninhadas têm parent próprio |
| MarketShoppingCart | `void ReduceProduct(ItemQuantity, SalesType)`; `void ReduceProductNetwork(ItemQuantity, SalesType)` | Variação observada, sem executar desconto ou tratar ambos como dois fatos de compra |
| MarketShoppingCart | `void RemoveProduct(ItemQuantity, SalesType)`; `void RemoveProductNetwork(ItemQuantity, SalesType)` | Remoção observada separada de aquisição |
| MarketShoppingCart | `void SetItemCountNetwork(int amount, int productID)` | Quantidade/ID recebidos e snapshots; sem criar protocolo novo |
| MarketShoppingCart | `void Purchase(bool fromTablet)`; `void CleanCart()` | Identifica fluxo delivery/limpeza, sem confundi-lo com atacado físico |
| CartManager | `void SyncCartData_RPC(string json)` | Observa efeito nos pares; não lê/loga o JSON |
| CartManager | `void Initialize()` | Fronteira diagnóstica e novo inventário de patches |
| SaveManager | `void Clear()`; `void ApplySaveData()` | Fronteiras diagnósticas de mundo/save, sem ler conteúdo do save ou chamar esses métodos |

O catálogo está em `Targets.All`, resolvido por tipo/nome/parâmetros exatos. Harmony.Patch
recebe somente Prefix e Postfix; Transpiler, Finalizer e IL manipulator são null.
Não são atribuídos priority/before/after. Prefixes retornam void e não podem retornar false
para pular o original. Não há ref nos argumentos/retornos originais nem __args modificável.
__runOriginal é lido por valor; seu reconhecimento existe no HarmonyX instalado, mas a
marshaling/detour IL2CPP de cada alvo ainda exige validação real. Um Postfix não é recibo.

Falhas de captura/log são isoladas. Falha de registro tenta remover somente o owner próprio
naquele alvo; Unload usa apenas UnpatchSelf da instância exclusiva. Resultado de remoção é
registrado depois da tentativa, e falha vira UNPATCH_FAILED, sem afirmar sucesso indevido.
Não se utiliza UnpatchAll, nem se removem patches dos outros mods.

## Leituras e snapshots

O snapshot lê `CartManager.m_CartData`, campo subjacente de CartData, para evitar inicialização
preguiçosa. Percorre `ProductInCarts` e **todos os pares Products de cada registro**, preservando
índice do registro, FirstItemID, ProductID e quantidade bruta. Não usa apenas o primeiro ID.
Antes/depois são registrados separadamente; delta agregado só é calculado se ambos forem
completos e tiverem a mesma identidade de CartData. Delta é diferença de valores, não causa.
Preço, nomes pessoais, UserId e JSON de sincronização não são coletados.

Campos utilizados: PurchasableProduct.m_ProductSO, ProductSO.ID, Box.m_Data/NetworkBox,
BoxData.ProductID/**m_UID**, NetworkBox.m_Box/m_BoxData/m_PhotonView,
PlayerInteraction.m_PlayerInstance/m_CurrentInteractable, PlayerInstance.m_PhotonView,
PhotonView.viewIdField/ownerActorNr. O currentInteractable é consultado por TryCast<Box>,
sem criar caixa ou trocar interação. GetComponent<PhotonView> é consulta local do comprador,
não busca de cena nem AddComponent.

O checker recusou o getter calculado BoxData.UID; foi usado o campo **m_UID**. Igualmente,
Box.Data e os getters possivelmente preguiçosos de PhotonView não são invocados: leem-se os
campos existentes. UID zero/ausente fica não identificado; não se cria UID nem se deriva de
ViewId. O ViewId registrado vem do campo viewIdField, podendo ainda não estar inicializado.
BuyerViewId/buyerOwnerActor são separados de ViewId/ownerActor da caixa.

FirstItemID foi inspecionado nos bytes nativos (RVA 0xB4BA50); consulta o primeiro par, sem
decrementar/gravar a lista. IsConnected/IsMasterClient foram inspecionados na mesma instalação
(RVAs 0x26D61B0/0x26D62A0). `read-getters-native.txt` preserva a inspeção. Os demais acessores
de campos de jogo passam pela checagem de acesso gerado de campo. **get_HasInstance e
get_Instance são exceções explícitas de singleton no checker**, além de FirstItemID;
Instance só é consultado após HasInstance. Usam as famílias já identificadas na instalação
(PunCallbacks para CartManager, NoktaSingleton para InventoryManager), sem prova de acesso
field-backed por esse checker. A inspeção estática não prova efeitos universais desses
getters/frameworks, cuja integração permanece sujeita à validação em execução.

Leituras Unity/nativas são limitadas à thread identificada em Plugin.Load. Em outra thread
elas são omitidas e frame=-1; valores escalares já recebidos, como float de custo e bool/int,
podem ser registrados sem consulta nativa. Não são inferidos actor ou aceite remoto ausentes.
O estado de rede usa IsConnected/IsMasterClient; localActor fica não identificado. Actor
disponível nos registros é ownerActorNr observado, sem assumir que seja o remetente do RPC.

## Correlação e significado dos logs

Prefixo exclusivo **`[SW-OBSERVER]`**, com sessão GUID nova em cada Load, sequência global e
tempo Stopwatch monotônico. Cada call tem ID, parent, epoch, thread, frame de entrada e
profundidade; a saída também registra o frame de emissão. Purchase cria um ID de tentativa
apenas para os logs; chamadas síncronas aninhadas podem herdá-lo. Purchase reentrante cria
outra tentativa e restaura o contexto pai ao retornar.

Esse ID não é recibo, contador de caixas/compras, dado do save ou valor transmitido ao jogo.
Pilha é por thread; RPC remoto sem contexto local permanece sem tentativa correlacionada.
Não se ligam máquinas por horário, custo ou proximidade temporal. Sync/replicação não é nova
compra. UID e ViewId permanecem campos diferentes; caixa repetida é sinalizada como identidade
já vista, **sem suprimir eventos ou executar deduplicação funcional de carrinho**.

SessionId, epoch e call são validados na saída. SaveManager.Clear/ApplySaveData,
CartManager.Initialize e mudança de identidade de CartData capturada invalidam contexto.
Sem coleta por orçamento, uma mudança de CartData pode ser percebida só na próxima captura;
as fronteiras explícitas continuam observadas. Não há cache persistido entre saves.

| Campos principais | Interpretação |
| --- | --- |
| session, epoch, seq, monoMs, thread, frame, entryFrame | Identificadores/relógio local, sem sincronização entre máquinas |
| event, stage, call, parent, attempt, depth, scopeReset | Método e pilha diagnóstica; Interact interno pode estar dentro de Purchase, externo posterior não recebe ligação artificial |
| instance, product, buyer, buyerOwnerActor, buyerViewId | Identidades locais/atributos disponíveis do produto e comprador |
| box, boxData, boxProduct, uid, viewId, ownerActor | Caixa/UID/ViewId separados; valores ausentes não são preenchidos por estimativa |
| connected, master, localActor, remoteCorrelation | Papel observado e lacunas de rede; não significa recebimento/aceite pelo host |
| cost, costEvidence, financialMeaning | Parâmetro observado; ApplyTransaction genérico não é compra específica |
| salesType, item, amount, productArg, fromTablet | Argumentos pertinentes; ItemQuantity inclui seus pares/FirstItemID |
| before, after, delta, complete, reason | Snapshots e diferenças; não demonstram por si só quem causou a mudança |
| originalRan, observedResult, scopeConsistent | Execução do original informada por Harmony e resultado por valor; void e gate true não são recibos |
| capture, suppressedEvents, suppressedSinceLastLog, messageTruncated | Cobertura/limites; qualquer perda impede interpretar silêncio como ausência de evento |

As quatro categorias são emitidas como `CONFIRMADO`, `INFERIDO`, `NAO_IDENTIFICADO`
(NÃO IDENTIFICADO) e `INCONSISTENTE`. `evidence=CONFIRMADO` confirma somente entrada/saída
observada; `identityEvidence=CONFIRMADO` significa concordância local dos campos. A causalidade
da pilha é **INFERIDO**. **purchaseConclusion é sempre NAO_IDENTIFICADO nesta versão**: nenhuma
combinação de sinais é promovida automaticamente a compra confirmada.

## Callbacks e outros mods: cobertura e impossibilidades

InventoryManager.OnProductPurchased e OnPurchaseCompleted são campos de delegate no wrapper,
não eventos C# com ponto de invocação seguro identificado. Na entrada de Purchase, quando
há orçamento/thread apropriados, registram-se apenas os ponteiros atuais. Não se chama Invoke,
GetInvocationList, não se enumeram internals de MulticastDelegate e não se adiciona assinante.
Não se tenta patch global de Action.Invoke ou patch em offset nativo arbitrário.

Assim, **invocação e lista real de assinantes desses callbacks permanecem NÃO IDENTIFICADO**.
Os call sites indiretos da Fase 05 não viraram alvos seguros independentes. O log emite
CALLBACK_LIMITATION, subscribers=NAO_IDENTIFICADO e invocation=NAO_IDENTIFICADO. Não há
callback classificado como confirmação só pelo nome ou payload bool.

Harmony.GetPatchInfo registra alvo, tipo de patch, owner, priority e listas before/after,
antes/depois do registro. GetAllPatchedMethods é consultado no Load e em Postfixes de
fronteiras de vida, com limite de 512 métodos, filtrando patches dos assemblies Loading
Service, Scannable, SmartScanner, Notepad e Customer Counter. Não se carregam DLLs desses
mods por conta própria nem se chama seu código. A ausência no inventário pode significar
ausência de patch ou timing de carregamento, não prova de ausência do mod.

O observador não patcha os helpers privados desses mods nem lê a flag do Loading Service.
A interferência deverá ser analisada pela cadeia nativa, snapshots e inventário real de
patches. Mod carregado depois do último inventário pode não aparecer até outra fronteira;
owners/prioridades efetivos ainda não foram coletados em execução nesta fase.

## Limites e falhas

- Até **40 registros de eventos/s**, mais até **256 registros de metadados/s**. No primeiro
  descarte da janela há RATE_LIMIT explícito; o próximo registro aceito informa supressões.
- Coleta nativa pesada é limitada **antes** dos snapshots: 20 entradas/s, com orçamento
  separado de 4/s para CanBePurchased. Postfix reutiliza a decisão da entrada. Mesmo sem
  captura, o controle leve Begin/End é mantido; capture=false e razões explícitas sinalizam perda.
- Até 128 registros e 64 pares por snapshot, linha de 9000 caracteres, 32 níveis por thread,
  64 threads em contexto e 512 identidades por epoch. Limite de pares/registro, linha e cache
  são explícitos nos campos de diagnóstico; não há soma parcial apresentada como total completo.
- BoxLinks não suprime observações. Conflitos UID/produto/ponteiro ou ViewId/UID são
  INCONSISTENTE; saturação dá NAO_IDENTIFICADO/identity_budget. Não deduz aquisição.
- Contexto sem Postfix expira em novo frame ou após 5 s; ordem incompatível invalida a pilha.
  Postfix antigo não apaga uma pilha nova nem repõe identidades de outro epoch/sessão.
- **Sem Finalizers, uma exceção pode deixar contexto aberto no mesmo frame antes da expiração.**
  Um evento posterior pode herdar hipótese de contexto; por isso a ligação é INFERIDO,
  nunca confirmação. Ausência de Postfix pode ser exceção, hook indisponível ou perda de log.
- A thread de Load é usada como referência Unity; marshaling, custo real e adequação desse
  pressuposto ainda precisam de validação no carregador instalado. Fora dela não há leitura Unity.
- Taxa limitada e amostragem podem omitir partes da mesma tentativa. **Trace incompleto não
  prova ausência de compra, callback, cobrança ou redução nativa.** Não aumentar limites sem
  medir custo e revisar a captura. Não há scans por frame ou reconstrução de HUD.

## Referências, versões e validação

SDK existente 8.0.428; alvo net6.0 x64, C#10; testes net8.0. BepInEx.Core e
BepInEx.Unity.IL2CPP AssemblyVersion 6.0.0.0; HarmonyX/0Harmony 2.10.2.0;
Il2CppInterop.Runtime 1.5.1.0 (instalação já investigada 1.5.1-ci.829);
Assembly-CSharp/PhotonUnityNetworking/UnityEngine.CoreModule interop 0.0.0.0;
Il2Cppmscorlib 4.0.0.0. Versões de assembly interop não são versões comerciais desses produtos.
Referências locais via GameDir e Private=false, sem copiar bibliotecas para a saída/pasta do jogo.
Não há pacote novo ou atualização de SDK/carregador/ferramentas.

Resultados executados:

- Debug e Release: **zero erros e zero avisos**.
- **22 testes próprios aprovados**, incluindo nesting/reentrada, threads independentes,
  expiração por frame/tempo, ordem inválida, reset de save/sessão, Postfix atrasado,
  orçamento/supressão, UID/ViewId independentes, conflito/limite de identidades, multichave,
  delta condicionado a snapshot completo/mesma CartData, overflow Int32 e sanitização/truncamento.
- **42 testes existentes da HUD aprovados**; total 64 verificações puras. Não foram executados
  testes que iniciem o jogo. Testes sintéticos não comprovam comportamento nativo ou transação.
- Test-Observer.ps1: **21 assinaturas**, GUID exclusivo perante os plugins instalados,
  referências permitidas, sem dependência de mod, hooks void, byref somente __state próprio,
  barreiras de exceção, sem chamada artificial de compra/redução/setters nativos/PInvoke,
  remoção limitada ao owner, nenhum Transpiler/Finalizer/IL manipulator passado à API.
  Não modifica os assemblies inspecionados. Isso não equivale a testar detours em execução.
- Revisão independente de código e correções: **sem bloqueios remanescentes identificados**.
  Foram corrigidos coleta sem orçamento, isolamento de threads, identificação de caixa na
  interação, inventário de startup limitado pelo orçamento de eventos e afirmação prematura
  de remoção de patches. Regressões adicionais cobrem Postfix antigo, nova sessão e motivos
  de cache/identidade. Limites de exceção no mesmo frame e perda de amostra foram mantidos
  explícitos; não se declarou validação de runtime.

Reproduzir, sem iniciar o jogo:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Build-Observer.ps1 -GameDir 'D:\Games\Supermarket Simulator' -Configuration Debug
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Build-Observer.ps1 -GameDir 'D:\Games\Supermarket Simulator' -Configuration Release
& .tools/dotnet/dotnet.exe run --project tests/SmartWholesale.Observer.Checks -c Release
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Test-Observer.ps1 -GameDir 'D:\Games\Supermarket Simulator'
```

## DLL e instalação manual futura

Release no repositório: **`src/SmartWholesale.Observer/bin/Release/net6.0/SmartWholesale.Observer.dll`**.
Tamanho: **54.784 bytes**. SHA-256:

`CDEE95E3B0FA12BF6DFCB987EBF172EAA8234DB549C4A739FE24423945895DE9`

**Não foi instalada. Não executar os passos seguintes nesta fase.** Após nova autorização,
com o jogo fechado, o usuário poderá:

1. Preservar o LogOutput.log atual e conferir o hash da DLL aprovada 0.3.0.
2. Criar uma pasta própria `BepInEx/plugins/SmartWholesale.Observer/` na instalação.
3. Copiar manualmente **somente SmartWholesale.Observer.dll** da Release para essa pasta.
   Não substituir SmartWholesale.dll, copiar dependências ou alterar configs de mods.
4. Comparar SHA-256 da origem e destino com o valor acima. Iniciar o jogo manualmente apenas
   na etapa autorizada e conferir carregamento, REGISTERED/SKIPPED e CALLBACK_LIMITATION.
5. Encerrar o jogo antes de desinstalar; retirar somente a DLL/pasta própria do observador.
   Nunca retirar a HUD aprovada nem alterar patches/configs de terceiros.

Não há comando automático de instalação ou lançamento nos scripts fornecidos.

## Roteiro manual e pendências para 05.2

Na próxima etapa, primeiro confirmar carga sem erros, os 21 status de registro, owners reais,
limites e integridade da HUD 0.3.0. Se houver SKIPPED, capture=false, RATE_LIMIT ou snapshot
incompleto, registrar a lacuna; não interpretar falta de linha como ausência de redução.
Começar por ações isoladas, aguardando cerca de 2 s entre cenários para separar janelas de
captura. Não realizar qualquer compra automaticamente.

Com participação/autorização do usuário, seguir o roteiro da Fase 05: uma compra válida por
interação física e outra pelo Scannable, produto ausente da lista, gate rejeitado/licença/saldo
insuficiente, veículo distante/cheio, caixa já existente, compras rápidas legítimas, remoção
manual concorrente, delivery, host/cliente e troca de save. Identificar produto, UID, papel
de rede e snapshots; preservar logs e fatos observados sem editar save/dinheiro para fabricar casos.

Pendências: detours/marshaling de __state/__result/__runOriginal; status real dos 21 alvos;
ordem de patches; ligação entre caixa e aceite na autoridade; efeitos nativos no carrinho;
callbacks/assinantes sem ponto seguro; contagem e IDs de categorias especiais; desempenho;
exceções/reentradas e limites; correlação entre máquinas sem novos RPCs. Se houver desconto
nativo comprovado, futura integração só deverá acompanhá-lo. Nenhuma compensação foi criada.

## Estado final

A comparação final preservou **48 arquivos preexistentes do repositório**, incluindo o
relatório não commitado da Fase 05, e **579 arquivos da instalação**, sem alteração de hash,
tamanho ou modificação e sem arquivo novo na instalação. A DLL 0.3.0 continua com SHA-256
`419B22899EF079BC6A48D8A9D4A8BEAEABE1957B2BA5EA9182FA93568B198AF8`.

HEAD permanece no commit de referência. Mudanças versionáveis novas: este relatório,
`src/SmartWholesale.Observer/`, `tests/SmartWholesale.Observer.Checks/`,
`scripts/Build-Observer.ps1` e `scripts/Test-Observer.ps1`. O relatório da Fase 05 continua
não commitado e intacto. Artefatos/builds permanecem ignorados. Nenhum commit/push.

Nenhuma DLL instalada, jogo iniciado, compra efetuada, caixa movimentada, estoque, etiqueta,
dinheiro, carrinho, save ou configuração do jogo/mods alterados. **Encerrado na preparação;
instalação e validação em jogo dependem da próxima autorização. Fase 05.2 não iniciada.**
