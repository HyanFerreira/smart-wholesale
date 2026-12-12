# Fase 05.9 — robustez e prontidão da Smart Wholesale 0.4.0

Auditoria posterior às experiências05.7/05.8. **Somente análise; nenhuma correção implementada.**
Única entrega nova versionável: este relatório. Sem alteração de fontes, testes, DLLs,
configurações existentes, saves, logs ou Observer; sem compra, interação, início/encerramento
do jogo, commit ou push. Não se iniciou a próxima fase.

## 1. Parecer executivo

**A0.4.0 permite continuar a validação controlada da rota física offline já observada,
mas ainda não deve ser considerada estável nem validada para todos os cenários anunciados.**

As compras de cenoura169/UID652 e maçã165/UID653 comprovaram, em janelas distintas, um
decremento nativo correto por aquisição, com preservação dos outros quatro produtos.
Isso não comprova todos os caminhos negativos, última unidade, troca de mundo, replay,
interferência de outros mods ou compra promocional.

A revisão encontrou uma **lacuna alta de verificação**: diversos testes negativos usam
um executor que lança exceção para indicar chamada indevida, porém Flush captura essa
exceção. O teste pode passar com Synchronized=0 mesmo que o executor tenha sido chamado.
Não é evidência de que a0.4.0 reduziu incorretamente nos experimentos; é evidência de que
parte da suíte não prova a ausência de chamada que seu nome promete.

Não foi identificado um caminho demonstrado de corrupção nas duas compras aprovadas.
Há riscos residuais de classificação de promoções que reutilizem a rota física, cobertura
incompleta de mutações, cancelamento reentrante e perda conservadora de sincronização.
As ofertas nativas WholeSaleManager foram distinguidas de um simples preço reduzido no
Local Market: a primeira rota é separada; a segunda não tem filtro promocional explícito.

**Recomendação:** manter a0.4.0 como referência experimental, sem substituir DLL agora.
Planejar uma0.4.1 focada em fortalecer provas negativas e os limites descritos, antes de
declarar estabilidade. Não reimplementar a arquitetura nem adicionar suporte a promoções,
delivery ou multiplayer como parte dessa recomendação.

## 2. Material, métodos e linhas analisadas

As linhas referem-se ao estado atual dos arquivos, preservado nesta auditoria.

| Arquivo | Métodos / linhas analisados | Finalidade |
| --- | --- | --- |
|`src/SmartWholesale/WholesaleSyncCore.cs` |SyncCart19–39; Enter96–128; DebitMatches130–136; Exit138–163; Flush165–191; lifecycle79–95 |Correlação, snapshot, dedupe, fila e pós-condição |
|`src/SmartWholesale/WholesaleSyncNative.cs` |RequireOffline17–20; ContextClear21–31; Product33–38; Interaction39–52; Money59–68; ReadCart75–98; Reduce101–114 |Origem, finanças, instância atual e único mutador |
|`src/SmartWholesale/WholesaleSyncRuntime.cs` |Start29–56; CheckPatches63–77; Stop79–86; ConfigurationChanged88–91; Enter92–119; Exit120–136; Mutation137–147; Lifecycle148–155; Tick165–182; Targets185–209; Behaviour213–217 |Hooks, thread, lifecycle, configuração e despacho |
|`src/SmartWholesale/WholesaleSyncHooks.cs` |7–33 |Adaptadores e parâmetros de observação |
|`src/SmartWholesale/WholesaleSyncConfiguration.cs` |5–11 |Padrão false e cancelamento sem reset de UID |
|`src/SmartWholesale/Plugin.cs` |Load20–45; Unload48–56; SyncSettingChanged59–60 |HUD independente, inscrição/remoção de handler |
|`tests/SmartWholesale.Sync.Checks/Program.cs` |Helper Buy9–33; cenários35–147 |O que os52 checks realmente fazem |
|`tests/SmartWholesale.Checks/Program.cs` |21–135;140–364 |42 checks de projeção/visibilidade/layout/estoque |
|`tests/SmartWholesale.Observer.Checks/Program.cs` |5–123 |22 checks diagnósticos, não do sincronizador |
|Projetos dos três testes |Itens Compile/Reference |Quais fontes de produção são executadas |
|`scripts/Test-Plugin.ps1` |Bindings/evento23–33; varredura de chamadas; manifesto89–121 |Auditoria Cecil sem carregar plugin no jogo |
|`src/SmartWholesale/CartReader.cs` |Read7–34 |Fonte nativa e ausência de mutação própria |
|`src/SmartWholesale/HudBehaviour.cs` |Update35–85; ReadAndRefresh136–193; ResetSession216–228 |Polling, render e descarte independentes |
|`src/SmartWholesale/WarehouseReader.cs` |Tick48–70; Sample73 em diante |Leitura física e indisponibilidade conservadora |
|ShoppingHud, HudLayout, HudVisibility, ProductLabel, CartSnapshot, WarehouseAudit/Stock |Comparação com marco aprovado `f8b3425` |Preservação das funcionalidades0.3.0 |

Referências obrigatórias consultadas: [implementação05.6](phase-05.6-implementation-report.md),
[cenoura05.7](phase-05.7-first-purchase-audit.md) e [maçã05.8](phase-05.8-second-purchase-audit.md).
Os registros históricos “não instalada” da05.6 descrevem aquela entrega, não o estado
atual após instalação autorizada. Não foram reescritos.

Inspeção adicional **offline** dos binários existentes por Mono.Cecil e pelo disassembler
já presente em `artifacts/phase05/disasm-tool/`: ofertas WholeSaleManager, GetCost e getters
de preço. Não se executou código desses métodos no processo do jogo. Mapas interop e
xrefs são auxiliares incompletos; ausência de referência não foi usada como prova universal.

Release no repositório mantém SHA-256
`A495691A549F158B647619F5DFC5E31659892BC35FC01056E9A171BF155FC99A`.
Não houve rebuild do plugin nesta etapa nem alteração da DLL instalada.

## 3. Ciclo completo auditado

### Identificação e confirmação

Native.Interaction39–51 exige hold=true/custom=false, ContextClear, jogador local e
currentInteractable convertido a PurchasableProduct; captura o comprador do componente.
Runtime.Enter102–116 verifica a opção e offline, obtém o snapshot na entrada externa,
antes do corpo/gates. Core.Enter exige Holding como pai imediato de Purchase e mesma
instância/produto/comprador. O gate externo anterior não substitui o gate interno.

Core.Exit154 exige um gate interno true, uma Spend, uma Apply, uma Money, débito aceito,
um spawn, um Interact interno concordante e retorno normal de Purchase. Original pulado,
caixa nula/UID inválida/ID divergente ou escopo inválido bloqueiam. Hooks não retornam
false, não escrevem argumentos/retornos do jogo e não engolem exceções nativas por Finalizer.

**Limite:** o modelo contabiliza sinais e vínculos parent, mas não valida uma ordem total
de todos os irmãos. Uma instrumentação que entregasse spawn antes do financeiro, com os
demais vínculos/retornos válidos, não seria recusada apenas por essa inversão. A ordem
observada nas duas compras é a esperada; esse caso adverso não foi testado. Não há falha
financeira demonstrada decorrente disso, mas contadores não equivalem a FSM estrita completa.

### Financeiro

Spend precisa ser filho de Purchase; Apply, de Spend; Money, de Apply. Mesmos comprador
e custo, valor finito positivo, transição2 e delta negativo correspondente. Money retorna
normalmente com original executado; Apply lê saldo antes/depois na mesma Progression.
DebitMatches exige queda e resultado compatível com a subtração Single em duas ULP, com
custo maior que a tolerância. Retorno void, MoneyTransition sem débito e gate true isolado
não confirmam. Caixa sem pagamento suficiente ou pagamento sem caixa não libera redução.

A leitura usa Progression.Money já em memória, sem arquivo de save/setter. MoneyManager.Money
e cache de saldo não são usados como recibo. Nas experiências05.7/05.8 o log não imprime
saldos brutos/MoneyTransition; a aceitação desse predicado é declarada por confirmed,
não reproduzível independentemente nos registros. O relato de maçã traz saldo visual
compatível24,70; não substitui a trilha financeira bruta ausente.

### Reserva, compensação e finalização

Após confirmar, Core.Exit157–162 consulta `_seen`, registra UID **antes** de testar mapping
e enfileirar. Produto ausente/ambíguo termina sem compensação e sem reabrir UID. Não há
reserva persistente, segunda lista ou dedupe por produto/tempo.

Tick174–180 revalida opção, cena/player, contexto/offline e patches. Flush só processa em
frame posterior, sem contexto aberto, com idade até5s e revisão inalterada. Relê snapshot
atual e exige igualdade com o esperado e mapping inequívoco. Native.Reduce reobtém manager,
m_CartData e ItemQuantity existente, FirstItemID e count; chama **somente ReduceCart**.

Após retorno, nova leitura precisa satisfazer ReducedTo: identidade de manager/componente/
CartData, mesma coleção de pares/identidades e delta unitário exclusivo. Última unidade
é ausência de registro esperada; outros preços/UI são responsabilidade da operação nativa.
Só depois emite synchronized. Não chama ReduceProduct/Network/RemoveProduct adicional,
setter, callback ou atualização artificial de UI.

Se a chamada foi tentada e lança, ou o pós-estado é errado, desliga integração, cancela
fila e mantém reserva; não repete, restaura snapshot ou “corrige” a quantidade. Isso evita
retry nosso após resultado incerto, mas **não desfaz** um efeito incorreto que outro código
já produziu durante a chamada. Pós-verificar detecta dano, não fornece transação/rollback.

## 4. UID, mundo, concorrência e cancelamento

| Aspecto | Avaliação |
| --- | --- |
|UID por sessão/mundo |HashSet<int> da instância Core; SessionId muda na carga; Clear/ApplySaveData renova WorldEpoch e limpa set. Equivale a `(sessão,mundo,UID)` operacionalmente, sem ID real de slot persistido |
|Mesma UID com outro produto/tentativa |Bloqueia nova compensação, mas guarda só UID; não diagnostica conflito detalhado de produto/Box/comprador. Pode perder sincronização se UID for reutilizada indevidamente no mesmo mundo |
|Troca apenas de CartData/cena/player |Cancela/invalida candidatos, sem liberar UIDs consumidas. Protege contra reaproveitar candidato num carrinho novo |
|Replay e exceção após escrita |Reserva anterior à chamada e desligamento impedem retry automático. Não garante exatamente uma alteração global feita por todos os mods |
|Compras consecutivas serializadas |UIDs distintas são independentes; sem janela temporal por produto. Confirmado no modelo e duas compras reais de produtos distintos |
|Duas compras antes do flush |Rebase do segundo snapshot só se igual ao pré-estado da primeira e mesma revisão; usa o pós-estado próprio já verificado, evitando interpretar nosso−1 como mutação externa |
|Compras aninhadas |Segundo Purchase no mesmo root invalida; não tenta compensar parcialmente |
|Simultaneidade real |Hooks/Unity restritos à thread conhecida; lock serializa estado. Isso não valida multiplayer, dados nativos mutados por threads externas ou ordem arbitrária de callbacks |
|Mutação externa instrumentada |Revisão monotônica invalida mesmo delta revertido9→8→9; snapshot também bloqueia mudança persistente sem hook |
|Mudança de opção para false |SettingChanged chama Allow→Suspend sob lock: limpa pilha/fila, preserva `_seen`; true não reabre candidatos. Gate também existe na entrada, retorno e Tick |
|Pausa/menu/perda de foco/caixa em contexto inadequado |Tick pode cancelar uma aquisição paga pendente. É perda conservadora da compensação, não invalidação/reembolso da compra |
|Exceção sem Postfix |Pilha pode ficar aberta no mesmo frame; expira em frame novo/5s ou é invalidada por nesting/ordem incompatível. Não vira sucesso por ausência de erro |
|Save/Initialize |Clear/ApplySaveData resetam mundo; Initialize invalida sem liberar UID. As chamadas são observadas, não invocadas pelo plugin |
|Unload/encerramento |Plugin.Unload remove handler, chama Stop, cancela fila e remove só owner próprio. Processo encerrado perde estado transitório; não há replay de caixas existentes ao carregar |

**Limites de continuidade:**4096 UIDs no mundo;16 pendências;16 níveis síncronos;
128 registros por lista/512 pares. Ao saturar UID, Core.Disable é permanente para aquela
instância. ResetWorld **não limpa Disabled**: trocar save ou false→true não recupera o
sincronizador depois de saturação/outcome_unknown. Pode exigir nova carga do plugin/sessão;
não é corrupção, mas o alcance dessa suspensão precisa ficar claro ao usuário.

WholesaleSyncBehaviour não tem OnDestroy/OnDisable cancelando a integração; Stop vem de
Plugin.Unload. Destruição isolada do componente pode deixar hooks ativos e compras sem
dispatcher. A fila/idade limitada evita crescimento ilimitado; próximo Tick/retorno válido
é necessário para descarte. Sem validar esse lifecycle, não afirmar disponibilidade total
após recriação de objetos ou falha do componente.

## 5. Rotas excluídas e promoções

**Delivery/tablet:** não possuem a ancestralidade física esperada; Purchase/PurchaseNetwork,
CleanCart e sync do carrinho são apenas invalidação. Não há adaptador de entrega ou compra
automática. **Scanner conhecido:** Scannable chama Purchase de Update e desliga o scanner
antes; por isso scanner.Enable=false isolado não bastaria. A exigência de HoldingInteract
ancestral e Interact físico prévio barra a rota conhecida, mesmo já tendo desativado device.
**Multiplayer:** RequireOffline usa IsConnected na captura/saída/leitura/executor; conectado
ou leitura que falha bloqueiam. IsMasterClient não libera autoridade. Esses gates existem,
mas a suíte pura não executa Photon, scanner ou delivery reais.

### Ofertas Wholesale versus desconto no produto físico

Inspeção do Assembly-CSharp e do código nativo existente:

- `WholeSaleManager.Buy` RVA0xA70D10 prepara dados, chama **DeliveryManager.Delivery(CartData)**
  em0xA70DE3 e MoneyTransition em0xA70E1D, depois ResetManager. AcceptOffer0xA70980 também
  possui esse caminho de entrega e transação. Não fornece, no trecho examinado, a cadeia
  PurchasableProduct→Holding→Spend/Apply→SpawnBoxLocalMarket exigida pelo sincronizador.
- `PurchasableProduct.GetCost` e `get_DiscountedPrice` compartilham RVA0x6CADD0 nesta
  compilação, encaminhando à base LocalMarketProductDatabase.GetCost0x6C7790. Esse método
  usa entrada Product/Rate e multiplicação pelo custo do produto. `get_ActualPrice` está
  em0x6CBCB0. Esses nomes/getters não provam sozinhos uma compra promocional executada.
- Native.Product33–37 rejeita bakery, mas **não examina promoção, preço reduzido, origem
  da base, HasActiveOffer ou pertencimento a um LocalMarketStoreController específico**.
  Core.SyncFacts tampouco possui marcador de promoção. Não há veto explícito correspondente.

**Conclusão delimitada:** a rota nativa de **ofertas pelo WholeSaleManager** identificada
é separada e não satisfaz o recibo físico esperado. Porém, se uma promoção reutilizar
PurchasableProduct/Holding/Spend/Box com ID direto, poderá satisfazer todos os predicados
e ser compensada. Não é possível afirmar “toda promoção é excluída” com este código.
Não foi observado um desconto indevido real; é uma lacuna de classificação e escopo,
dependente do significado e caminho concreto de “promoção” no jogo.

Não recomendar comparar preços arbitrariamente ou usar HasActiveOffer global como solução
sem validar semântica: poderia excluir compra física normal enquanto há oferta não relacionada.
Recomendação futura: identificar as rotas/campos corretos e documentar exatamente o veto,
ou restringir formalmente o suporte às ofertas já comprovadamente separadas. Nenhuma
alteração foi feita nesta auditoria.

## 6. Cobertura efetiva dos116 testes

Foram lidos os três Program.cs e seus csproj. As suítes são consoles com Check/Equal,
não testes de integração carregando a DLL no jogo.

| Suíte | Executados/aprovados | Código real compilado pelos testes | O que não executam |
| --- | ---: | --- | --- |
|SmartWholesale.Sync.Checks |52/52 |WholesaleSyncCore e WholesaleSyncConfiguration; ConfigFile real BepInEx em um cenário |Runtime, Hooks, Native, Plugin, Harmony/Unity/Photon, ReduceCart real |
|SmartWholesale.Checks |42/42 |CartSnapshot, HudVisibility/Layout, ProductLabel, WarehouseAudit/Stock/Cache |CartReader, WarehouseReader e HudBehaviour/ShoppingHud no mundo vivo |
|SmartWholesale.Observer.Checks |22/22 |TraceCore, budgets, BoxLinks, CartTrace/formatação |Hooks do Observer e financeiro/autoridade reais; não são22 testes de sincronização |

###52 checks de sincronização: alcance e fraquezas

| Cenários / linhas do Program.cs | Cobertura efetiva e limites |
| --- | --- |
|Compra listada35–39 |Fluxo do núcleo, ID/record do executor e delta correto; fake representa a fronteira nativa, não testa IL2CPP |
|Rejeição, sem débito, UID inválida, produto divergente, origem desconhecida, Interact ausente40–45 |Entradas adversas reais do núcleo; muitos asserts de “zero dispatch” são fracos conforme seção7/R1 |
|Ausente46, última unidade47, mesmo frame48 |No-op/modelo de remoção/frame; última unidade não executa remoção/UI nativa |
|UID repetida49, duas pendentes50, sequenciais78 |Dedupe/rebase no modelo; não há duas threads executando compras reais nem fila de produtos diferentes comprovada |
|Mutação51–54,86, trocas72, multichave/duplicados70–71 |Revisão/snapshot/mapping sintético;72 altera manager, apesar do nome também citar componente; componente isolado não testado |
|Exceção55/74, resultado errado56, outro item73/categoria100–103 |Desligamento após chamada incerta é exercitado; não prova recuperação de UI/mundo depois de erro nativo |
|Reset57/75/76, expiração68/80, saturação81 |Métodos reais do Core; não eventos de SaveManager/cena/Unity nem recuperação após saturação |
|“Connected”58 |Chama Suspend("connected") diretamente. Não testa RequireOffline, mudança real de Photon ou conexão entre leitura e execução |
|Cheio/distante/falha de transporte60–61 |Três execuções **idênticas** de Buy; demonstra independência do contrato, não simula transporte nem exceção do Loading Service |
|“unsafe arbitrary event between financial stages”62–67 |Na realidade injeta mutações repetidas **no callback de redução**, depois da compra; não testa intervalo financeiro indicado pelo nome |
|UID ausente de lista69; debit77; nested82–85; originais pulados87–88; money extra89 |Proteções do modelo, com limites dos asserts negativos; não valida precisão em ampla faixa de saldo/custo, outro comprador ou Progression substituída |
|Sequência de mutações próprias90–94, reentrada Flush95–99 |ObserveMutation e IsDispatching; não sequência concreta de callbacks nativos da última unidade |
|Config104–147 |False, cancelamento pendente/em andamento, UID preservada, reativação e ConfigFile Bind/Save/Reload reais; o handler do Plugin é reproduzido por lambda equivalente, não executado com Unity |

Helper Buy9–33 fixa produto169, custo5.0941434 e identidades de teste, informa fatos já
extraídos e fornece ordem ideal. Isso é válido para testar o núcleo, mas não cobre a
extração de fatos nem substitui os experimentos reais de dois produtos. Não há teste
automatizado específico de promoção, delivery real, scanner físico, conexão real,
limite de fila16/profundidade16/snapshot512, precedência de patches, PriceDatabase ou
cancelamento reentrante durante leitura final. A ausência não foi deduzida só dos nomes.

###42 checks de HUD/estoque

17 checks de projeção/visibilidade/layout/localização (21–135), incluindo somas long,
pares repetidos, reset,64 combinações de visibilidade e dimensões/resoluções/escala.
25 checks físicos/publicação/cache (140–364), incluindo UID/ponteiro, contagem/capacidade,
slots vazios/sem etiqueta, inconsistência, excesso, categorias marcadas unsupported e
invalidação de cache. Não executam teclas F8, wheel, recursos TMP, polling Unity, leitor
de racks ou render. “Weighted/bakery” aqui é regra pura/marcação, não catálogo nativo real.

###22 checks do Observer

Cobrem budget, pilha diagnóstica, threads/epochs, retornos tardios, profundidade, UID/ViewID,
snapshots incompletos, delta/formatação e overflow (Program5–123). Não transferir a
proteção de retorno tardio desse TraceCore para WholesaleSyncCore: são implementações
distintas e o Observer é deliberadamente não autoritativo.

## 7. Achados e riscos por criticidade

Nenhum achado **crítico com corrupção demonstrada** foi identificado. “Alta” abaixo indica
bloqueio à declaração de estabilidade, não dano observado nem ordem para alterar o jogo.

### R1 — Alta: asserts negativos não provam zero invocações

**Local:** testes Sync/Program40–58,68–72,76,79,82–89,104–138 (conforme cenário);
Core.Flush179–189.

Vários callbacks de “não deve reduzir” lançam Exception; Flush captura a exceção após
invoked=true, marca Disabled e deixa Synchronized=0. O Check externo então vê o valor0
esperado e passa. Exemplo: o teste de produto ausente46 pode passar se uma regressão
chamar seu executor, desde que a exceção seja capturada. Não é necessário que a exceção
chegue ao runner. O mesmo risco vale para verificar incorretamente “não repetiu” na
segunda chamada se ela for capturada e o contador acumulado permanecer igual.

**Efeito:** uma regressão que invoca indevidamente ReduceCart pode passar na suíte sem
ser denunciada por esse assert. **Recomendação, não implementada:** contar invocações
fora do núcleo, conferir zero nos cenários proibidos e conferir cart/Disabled/HasWork
esperados. Não usar somente executor que lança ou Synchronized=0 como prova de não chamada.
Os testes positivos com contagem/delta e os de desligamento esperado continuam úteis;
o achado não invalida os116 resultados de execução, mas limita o que demonstram.

### R2 — Média/alta de escopo: exclusão promocional genérica não comprovada

**Local:** Native33–51; Core.SyncFacts8–9 e Enter103–126; relatório05.6, escopo.
Condição e evidência detalhadas na seção5. O código não distingue “promoção que usa a
mesma compra física” de compra normal. **Recomendação:** fechar classificação antes de
validar genericamente esse cenário; para ofertas Wholesale separadas, não há motivo para
inventar adaptador ou correção de redução que não foi observada.

### R3 — Média, impacto potencial alto: cobertura finita de mutações/compatibilidade

**Local:** Runtime.CheckPatches63–77, Targets195–209; Core80–87,175–181.
Hooks de alto nível não veem escrita direta transitória revertida nem desconto assíncrono
posterior de outro mod. Allowlist verifica **nome do assembly**, não hash/versão/corpo de
cada patch conhecido. Priority.First/Last não são exclusividade global; prefix de mesma
ou maior precedência pode agir antes do baseline. Pós-verificação não desfaz outra redução.
**Recomendação:** validar conjunto/versões/ordens realmente suportados e manter bloqueio
de conflitos; não anunciar garantia contra qualquer mod. Diagnosticar alterações tardias.

### R4 — Média condicional: cancelamento durante um Flush já em andamento

**Local:** Runtime88–90,165–180; Core89,165–180; Native101–114.
False cancela fila/pilha pelo handler, mas não retira a variável local `candidate` já
dequeued no Flush. Não há nova checagem da opção/Suspend entre read() e reduce().
Se houver mudança **reentrante** durante read(), o candidato local pode prosseguir; se
ConfigEntry for alterado em outra thread, o handler aguarda Gate enquanto o Flush síncrono
está em execução. Isso não foi observado e a UI normal na mesma thread não intercala
arbitrariamente um clique dentro de um método síncrono. Uma redução já iniciada também
não pode ser cancelada/rollbackada pela opção.
**Recomendação:** formalizar o ponto de cancelamento e, numa versão futura, invalidar por
geração/revalidar imediatamente antes de cada despacho. Não prometer preempção retroativa.

### R5 — Média de disponibilidade: skip definitivo e lifecycle incompleto

**Local:** Core159–171,188; Runtime99/127/153/174–179; Behaviour213–217.
Reserva permanece consumida mesmo se item ausente, fila/tempo/contexto inviáveis ou leitura
falha. É intenção conservadora contra duplicidade, mas uma compra paga pode deixar a
lista sem compensação e sem retry. Reentradas, menus, trocas de player ou destruição do
dispatcher podem causar essa perda. Saturação não se recupera por ResetWorld.
**Recomendação:** mensagens por motivo/UID e comportamento operacional claros; validar
lifecycle real. Não consertar perda com compensação estimada ou liberação indiscriminada de UID.

### R6 — Média para auditabilidade: recibo interno resumido

**Local:** Core147/154/163/184; Hooks17–26; relatórios05.7/05.8.
confirmed/synchronized omitem saldo bruto, MoneyTransition, pontas do vínculo de chamada
e evento próprio de reserva. O Observer não os completa. Duas experiências comprovam
delta, não permitem auditoria independente completa do financeiro/ledger/proveniência.
**Recomendação:** diagnóstico mínimo e delimitado desses fatos em futura etapa autorizada,
sem transformar Observer em dependência e sem log de save/dados pessoais.

## 8. Preservação da HUD e execução da validação

`git diff f8b3425 --` nos dez módulos aprovados CartReader, CartSnapshot, HudBehaviour,
ShoppingHud, HudLayout, HudVisibility, ProductLabel, WarehouseReader, WarehouseAudit e
WarehouseStock retornou **vazio**. Estão intactos em relação ao marco0.3.0.
Plugin.Load31 cria HUD independentemente da opção de sincronização; falha do startup
é isolada. HudBehaviour mantém gate100ms, polling350ms e chamada WarehouseReader.Tick;
WarehouseReader mantém2s. Não há publicação de estoque previsto pela compra ou escrita
manual na UI nativa pelo sincronizador. Cenoura/maçã reais corroboram acompanhamento da
lista, mas não substituem regressão visual completa de todos os contextos.

Suítes existentes executadas **sem build e sem restore**, para não modificar DLLs:

```powershell
& .tools/dotnet/dotnet.exe run --no-build --no-restore --project tests/SmartWholesale.Checks -c Release
& .tools/dotnet/dotnet.exe run --no-build --no-restore --project tests/SmartWholesale.Observer.Checks -c Release
& .tools/dotnet/dotnet.exe run --no-build --no-restore --project tests/SmartWholesale.Sync.Checks -c Release
```

Resultados: **42 +22 +52 =116 checks aprovados**, todos com exit0. São os binários Release
existentes da validação anterior; leitura das fontes dos testes complementou a execução.
Não foi adicionado teste, instrumentação, fixture ou alteração corretiva. O teste ConfigFile
existente cria seus próprios cfgs novos em artifacts/phase05-6-default-off/config-tests;
não acessa nem modifica configurações instaladas ou arquivos anteriores do usuário.

Auditoria estática existente também executada, exit0: false compilado, inscrição no
SettingChanged/gates,34 assinaturas exatas, acessores de campos e único executor de mutação.
Essa auditoria não valida cenários adversos em runtime. Não houve leitura/limpeza do log
ativo nesta revisão de código nem controle do processo do jogo.

## 9. Experimentos reais pendentes

Somente mediante autorização futura, isolando um fator por experiência e preservando
identidades/snapshots. Não executar automaticamente a lista abaixo.

1. Última unidade1→ausente: RemoveProduct, callbacks/UI e integridade dos outros itens.
2. Produto ausente com sincronização ligada: aquisição paga e **zero chamadas** de redução.
3. Duas compras rápidas do mesmo produto e de produtos diferentes, inclusive antes do flush;
   duas UIDs, deltas certos, nenhuma estimativa/rebase de efeito externo.
4. Rejeição financeira/licença e retorno normal sem débito; evidência de saldo/transição,
   não apenas ausência de synchronized. Não editar dinheiro/save para fabricar cenário.
5. Transporte cheio/distante/falho e caixa já segurada: compra válida versus cadeia incompleta.
6. Remoção/edição manual concorrente, troca de CartData/save/cena, pausa/foco e false→true
   com pendência; confirmar cancelamento sem reabrir UID e manutenção da HUD.
7. Scanner/Scannable, tablet/delivery e oferta Wholesale em operações legítimas necessárias:
   demonstrar zero compensações extras. Distinguir desconto físico de oferta de entrega.
8. Reconexão/multiplayer: apenas verificar bloqueio do recurso, sem desenvolver autoridade.
9. Repetição/UID, exceção após escrita e lifecycle do dispatcher em ambiente controlado:
   podem exigir harness/instrumentação futura; não provocar corrupção no save do usuário.
10. Janela posterior às reduções para alterações tardias e matriz visual0.3.0: F8/Shift,
    scroll, escala, localização, foco/menus/scanner/tablet/itens na mão e estoque consistente/—.

## 10. Decisão objetiva

1. **Pronta para validação ampliada?** Sim, **controlada e limitada à rota física offline
   conhecida**, mantendo as exclusões e registrando o que não é observável. Não significa
   aprovação de uso irrestrito; cenários de promoção/conflito devem ser esclarecidos antes
   de habilitar compensação neles. Os dois experimentos continuam aprovados em seu alcance.
2. **Há bloqueios à estabilidade?** Sim: força insuficiente dos asserts de zero chamada,
   rotas promocionais não integralmente classificadas e falta de experimentos adversos
   reais. Revalidação/pós-verificação não dão atomicidade contra mutações ocultas. Nenhuma
   corrupção real foi constatada, mas ainda falta evidência para declarar estabilidade.
3. **Quais testes reais faltam?** Os da seção9, prioritariamente última unidade, produto
   ausente, compras rápidas, rejeição sem débito, cancelamento e exclusões físicas versus
   ofertas/scanner/delivery. Replay/falhas não devem ser improvisados no save atual.
4. **0.4.1 ou manter0.4.0?** Recomenda-se **planejar0.4.1 antes do marco estável**, sem
   substituir agora a0.4.0 experimental: fortalecer assertions e definir os limites de
   promoção/cancelamento/auditabilidade. Se “promoções” significar exclusivamente a rota
   WholesaleManager já separada, não há bug comprovado que imponha um veto global novo;
   a decisão deve seguir a investigação dessa rota. Correções devem ser pequenas e
   aprovadas separadamente. Não iniciar versão/implementação/instalação nesta fase.

## 11. Preservação final

Inventário em memória de75 arquivos preexistentes rastreados/não ignorados antes da revisão;
comparação final por SHA-256, tamanho e modificação: **75 de75 preservados**, zero alterações
inesperadas. Única adição versionável: este documento. Relatórios das
Fases05.6–05.8 e todos os trabalhos anteriores permanecem no estado original.
HEAD de referência: `f8b342593b72b66146b025c6511d02b9c9a30285`.
Nenhuma recomendação acima foi implementada; aguardar decisão do usuário sobre próximo passo.
