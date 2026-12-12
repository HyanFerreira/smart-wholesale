# Fase 05 — investigação da sincronização de compras no atacado

Data: 2026-12-11, America/Sao_Paulo. **Somente investigação; nenhuma sincronização implementada.**
Referência aprovada: Smart Wholesale **0.3.0**, commit
`f8b342593b72b66146b025c6511d02b9c9a30285` (`docs(project): record validated Smart Wholesale 0.3.0 milestone`).
`git status --short` estava vazio antes da investigação. Os quatro commits do marco estavam
concluídos; não havia mudanças inesperadas. Nenhum commit/push nesta fase.

## 1. Conclusão para decisão

- **Confirmado por código/IL:** `Purchase(IPurchaser)` testa novamente `CanBePurchased` e
  pode retornar sem criar caixa. Seu retorno `void` não é recibo. No ramo que prossegue há
  uma chamada a `BoxGenerator.SpawnBoxLocalMarket`, configuração da caixa e interação nativa.
- **Confirmado por código/IL:** `PlayerPurchaser.Spend` aplica a cobrança diretamente offline
  ou no master; no cliente conectado envia RPC ao master. O retorno local não prova aceite
  remoto. `ApplyTransaction` usa custo negativo e `SUPPLY_COSTS`, também não identifica produto/UID.
- **Confirmado por código/IL:** `CartManager.ReduceCart` encaminha a `MarketShoppingCart.ReduceProduct`.
  Este decrementa **uma unidade**, comparando `FirstItemID`, não N unidades do argumento.
  A interface `ItemQuantity` aceita quantidade, mas esse método não a usa como delta N.
- **Não identificado:** um recibo universal que una compra aceita na autoridade, ProductID,
  quantidade física e identidade da caixa, sem confundir tentativa, transporte ou repetição.
- **Não identificado:** redução automática presencial de ponta a ponta pelo jogo/callbacks
  na instalação atual. Não há chamada direta a ReduceCart/ReduceProduct no corpo nativo de
  PurchasableProduct.Purchase examinado; isso não exclui efeitos de delegados/outros caminhos.
- **Inferido / proposta:** observar a caixa gerada dentro do contexto de Purchase é melhor
  candidato que saldo, mão ocupada ou flag do Loading Service. Primeiro instrumentar somente
  leitura, mediante nova autorização; não usar ReduceCart automaticamente nesta entrega.

## 2. Classificação e fontes reproduzíveis

As marcações usadas em todo o documento são:

| Marca | Classificação | Alcance |
| --- | --- | --- |
| C | Confirmado por código/IL | Metadados, IL gerenciado ou instruções nativas lidas estaticamente; não significa que o ramo executou |
| E | Confirmado por execução | Log existente ou confirmação explícita do usuário; não foi iniciada nova execução nesta fase |
| I | Inferido | Interpretação, risco ou proposta a validar; não tratar como contrato do jogo |
| N | Não identificado | Evidência insuficiente para decidir; não substituir a lacuna por heurística |

Neste documento **C inclui o assembly x64 do GameAssembly**, explicitamente diferenciado
do IL gerenciado. O wrapper interop contém runtime_invoke, não o corpo original do jogo.
Não foi executado código dos assemblies de jogo/mods pelas ferramentas de inspeção.

| Ref. | Fonte / arquivo de evidência local, ignorado pelo Git | Uso |
| --- | --- | --- |
| S1 | `BepInEx/interop/Assembly-CSharp.dll`; `artifacts/phase05/game-signatures.txt`, `native-wrappers.il.txt` | Assinaturas, propriedades e atributos dos wrappers |
| S2 | `GameAssembly.dll`; `artifacts/phase05/native-disassembly.txt` | Corpo nativo decodificado offline; endereços abaixo são RVAs, não endereços de memória de uma sessão |
| S3 | `BepInEx/interop/MethodAddressToToken.db`, `MethodXrefScanCache.db`; `artifacts/phase05/native-xrefs.txt` | Resolução de RVAs e referências de chamadas |
| S4 | `artifacts/phase05/LocalMarketLoadingService.il.txt` e `.calls.txt` | Fluxo gerenciado, flag, transporte e patches |
| S5 | `artifacts/phase05/ScannableLocalMarketProducts.il.txt` e `.calls.txt` | Entrada por scanner e sequência de chamadas |
| S6 | `artifacts/phase05/SmartScanner.il.txt` e `.calls.txt` | Adição ao carrinho e patch de dicas |
| S7 | `artifacts/phase05/Notepad.il.txt`, `CustomerCounter.il.txt`, respectivos `.calls.txt` | Ausência de integração direta de compra nesses corpos e patches encontrados |
| S8 | `artifacts/phase05/plugins.json`, demais `*.calls.txt` | Inventário atualizado e busca de chamadas diretas nos demais plugins |
| S9 | `BepInEx/LogOutput.log`; `artifacts/phase05/existing-log-excerpts.txt` | Carregamento histórico dos plugins, sem recibos correlacionáveis de transação |
| S10 | `artifacts/phase05/baseline.json`; verificação final desta fase | Hash, tamanho e modificação dos arquivos preservados |
| S11 | `artifacts/phase05/read-xrefs.ps1`, `disasm-tool/Program.cs`, fontes de inspeção do Il2CppInterop no mesmo diretório | Procedimento local de extração, sem integração ao plugin |
| S12 | `src/SmartWholesale/CartReader.cs`, `HudBehaviour.cs`, `WarehouseReader.cs`; commit de referência | Comportamento preservado da HUD 0.3.0 |

**C — Identidade dos binários examinados (SHA-256):**

| Arquivo | SHA-256 |
| --- | --- |
| GameAssembly.dll | `B24E369FFE86433C198672A5E7A856D7C993BD941D5DB0F8EEDBFD2A4B66DC45` |
| global-metadata.dat | `2A2AA98C48A09EC86604E9F151E5F83033A75618C896B4EFCE51C0D1818C08BE` |
| Assembly-CSharp.dll interop | `7B02586E028541DB4A793D22C8C82246831A644BC7A34253B85E42300951BA33` |
| LocalMarketLoadingService.dll 1.1.0 | `72823A8DB2F58868F9C70A652EDDA36A0E583DEEBC30D54FEAA559DF7525D248` |
| ScannableLocalMarketProducts.dll 1.1.0 | `D0AD011EDABE066A3DECE1C46F0A04B18F1009D3019BB012FFE01F98B65A2133` |
| SmartScanner.dll 0.2.0 | `77844521477511400F7629FB2C5D66FF2A47AD225BEDE6D809A24289B0EEA14C` |
| Notepad/Notepad.dll 1.0.1 | `828B5CB3AC0213A4569AEA2A3820E1F0F79F8C8573CBB1E30ED2158395993409` |
| CustomerCounter.dll 1.2.0 | `2718CDC177ECBC5D5E44E6B2BE51471D6C670A1FE35FE5FE10F3EC2F9541D6CD` |
| SmartWholesale/SmartWholesale.dll 0.3.0 | `419B22899EF079BC6A48D8A9D4A8BEAEABE1957B2BA5EA9182FA93568B198AF8` |

**C — Limite importante dos mapas:** CallerCount/ref ranges não são um grafo completo.
O cache não lista a chamada de HoldingInteract para Purchase em `0x6CAE8E`, que está
presente nos bytes nativos. Assim, CallerCount=0 não significa ausência de uso.
Corpos compartilhados/generics podem resolver para nomes pouco representativos; não usei
essas resoluções para atribuir semântica financeira. Referências diretas decisivas foram
conferidas nos bytes com Iced já instalado. Não foi instalada/atualizada ferramenta.

## 3. Fluxo da compra física

**C, salvo os nós I/N explicitamente indicados — S1/S2/S3/S5.** Este fluxograma cobre o
caminho estático identificado; os limites e possíveis callbacks ficam visíveis, sem inventar
o trecho remoto ainda não observado. Uma seta não comprova execução de uma compra real.

```mermaid
flowchart TD
    A[Interação física: HoldingInteract] --> B[Obtém purchaser e consulta CanBePurchased]
    SC[Scannable: tecla com scanner ativo e raycast válido] --> B2[Obtém IPurchaser e consulta CanBePurchased]
    B -->|false| R[Retorno sem iniciar Purchase]
    B2 -->|false| R
    B -->|true| P[Purchase IPurchaser]
    B2 -->|true: desativa scanner| P
    P --> V[GetCost e nova consulta CanBePurchased]
    V -->|false| RV[Retorno void sem caixa]
    V -->|true| S[I: despacho da interface Spend]
    S --> MODE{PlayerPurchaser.Spend}
    MODE -->|offline ou master| FIN[ApplyTransaction: custo negativo SUPPLY_COSTS]
    MODE -->|cliente conectado| RPC[RPC ao MasterClient]
    RPC -.-> ACK[N: aceite remoto correlacionado à caixa]
    FIN --> GEN[SpawnBoxLocalMarket: uma chamada neste caminho]
    RPC --> GEN
    GEN --> SET[Box retornada e configuração local ou NetworkBox.Setup_Broadcast]
    SET --> INT[Define interação atual com a caixa e chama Interact internamente]
    INT --> CB[Delegados e etapas posteriores do corpo nativo]
    CB --> RET[Retorno void e postfixes de Purchase]
    RV --> RET
    GEN -.-> FAIL[N: contrato de falha e compensação se cobrança ocorreu antes]
    CB -.-> CART[N: efeito indireto final no carrinho]
```

**C — Validação:** PurchasableProduct.CanBePurchased, RVA `0x6CACA0`, consulta licença
(`IsProductLicenseActive`, chamada `0x6CAD08`) e compara o valor obtido do purchaser com
GetCost (`0x6CAD82`–`0x6CAD8A`). Licença rejeitada retorna false. O despacho indireto de
interface é compatível com `IPurchaser.Money` (I quanto à associação do slot de interface).
Não há evidência de um contador de estoque disponível do atacado nesse corpo. S1/S2/S3.

**C — Revalidação:** em Purchase, GetCost em `0x6CB4D7`, CanBePurchased em `0x6CB4E8`,
teste e salto de rejeição em `0x6CB4ED`–`0x6CB4EF`. HoldingInteract também consulta o gate
em `0x6CAE71` antes de chamar Purchase em `0x6CAE8E`. Seu true posterior significa que
essa sequência foi tentada, não que uma cobrança remota foi aceita. S2.

**I — Cobrança pela interface:** Purchase faz despacho indireto após o gate, passando o
custo float em `0x6CB559`–`0x6CB566`; é compatível com o slot Spend de IPurchaser.
O vínculo em execução entre esse slot, a instância PlayerPurchaser e a transação específica
ainda precisa ser correlacionado. Não transformar essa inferência em recibo. S1/S2.

**C — Financeiro:** PlayerPurchaser.Spend (`0x6CA8E0`) consulta IsConnected e IsMasterClient.
Offline salta a ApplyTransaction em `0x6CA964`; master em `0x6CAA5A`; cliente envia
PhotonView.RPC em `0x6CAA30`, com RpcTarget=2, MasterClient. RequestPurhcase_RPC
(grafia real, `0x6CA8D0`) encaminha a ApplyTransaction. Este chama MoneyTransition em
`0x6CA894`, com negação do custo e TransitionType=2, SUPPLY_COSTS, e AddPoint em `0x6CA8BE`.
Não contém ProductID, UID ou identificador de transação nos parâmetros. S1/S2/S3; constantes
de TransitionType em Assembly-CSharp e RpcTarget em PhotonUnityNetworking conferidas.

**C — Caixa:** Purchase chama SpawnBoxLocalMarket em `0x6CB5FA`; seu retorno é testado
contra null em `0x6CB602`–`0x6CB605`, e falha segue caminho de exceção, não recibo negativo
explícito. O factory (`0xB746C0`) cria BoxData com ProductID, distingue modo conectado e
offline, usa GenerateBoxUniqueID no ramo offline (`0xB747FA`) e possui ramo conectado com
ViewId (`0xB7488C`); associa Data à Box em `0xB7489D` e retorna uma Box.
UID/ViewId precisam ser capturados quando válidos; duração, unicidade entre saves e ordem
da replicação não foram comprovadas por execução. S2/S3.

**C — Disponibilização/interação:** Purchase posiciona a Box, escolhe configuração local
ou NetworkBox.Setup_Broadcast (`0x6CB743`), define SetCurrentInteraction/SetCurrentInteractable
(`0x6CB7DB`/`0x6CB7E9`), limpa hints e chama PlayerInteraction.Interact (`0x6CB829`).
Há chamadas indiretas de delegados posteriores (`0x6CB858`, `0x6CB8F7`); assinantes efetivos
e suas consequências não foram identificados. Não foi comprovada remoção/destruição do
PurchasableProduct de exposição; a Box retornada é a referência candidata a observar.

**N — Cancelamento/indisponibilidade:** não foi identificado recibo de cancelamento nem
contrato de rollback caso a cobrança/solicitação preceda falha no spawn/setup/interação.
Sem tecla, raycast inválido, scanner inativo ou gate false, o caminho gerenciado do Scannable
não chama Purchase; isso é C por S5. Não equivale a mapear todos os menus/cancelamentos nativos.

## 4. Fluxo do Loading Service e ordem relevante

**C — S4:** não confundir a ordem dentro de um método com a ordem entre todos os patches
em execução. O fluxo abaixo inclui a interação interna descoberta no corpo nativo.

```mermaid
flowchart TD
    P[Purchase nativo] --> IN[Chama Interact internamente em 0x6CB829]
    IN --> IP[Postfix de Interact do Loading Service]
    IP --> FC{Flag anterior estava true e toggle ativo?}
    FC -->|não| CONT[Purchase continua e retorna]
    FC -->|sim| OLD[Tenta transporte com estado anterior]
    OLD --> CONT
    CONT --> PP[PostfixPurchase do Loading Service]
    PP --> EN{Toggle ativo e ExpressDelivery não bloqueia?}
    EN -->|não| END[Não marca nova flag]
    EN -->|sim| HAND{CurrentObject existe?}
    HAND -->|não| END
    HAND -->|sim| FLAG[Marca flag global sem ProductID ou UID]
    FLAG --> NEXT[Interact seguinte ou conclusão da interação externa]
    NEXT --> POST[Postfix Interact lê e limpa flag]
    POST --> VEH{Veículo no raio?}
    VEH -->|não| WARN[Aviso e retorno; sem transporte]
    VEH -->|sim| BOX{BoxInteraction tem SortableBox e CanBeAdded?}
    BOX -->|não| FULL[Retorno ou aviso de cheio; sem transporte]
    BOX -->|sim| MOVE[DropBox, limpa m_CurrentObject, AddBox, Sort]
```

**C — Flag:** Patches.PostfixPurchase lê toggles em IL_0000–IL_0018, consulta CurrentObject
em IL_0026–IL_0030 e marca `Helper.successfullInterationFlag` em IL_0038. Não usa __instance
para correlacionar ProductID, comprador, UID ou resultado financeiro. Não recebe __result.
Helper.IsExpressDeliveryEnabled chama explicitamente
`LocalMarketExpressDelivery.Configuration.get_ModToggle`, IL_0000, não sua própria config.
Há referência/soft dependency ao ExpressDelivery; sua DLL não apareceu no inventário atual.

**C — Consumo:** Patches.Postfix(PlayerInteraction) testa toggle/flag e a limpa em IL_0016,
antes de GetNearestVehicle em IL_001B. Sem veículo, avisa e retorna. A flag não é restaurada
por falha no transporte. Exceções são capturadas e passam a Helper.LogError, condicionado
a EnableDebugLogs. S4; configuração instalada observada continua sem alterações.

**C — Transporte:** GetNearestVehicle mede jogador→veículo, percorre VehicleManager.m_Vehicles
e usa MaxVehicleDistance. PlaceBoxInPlacementArea lê BoxInteraction.m_Box (IL_0000–IL_000C),
testa CanBeAdded em IL_0016 e, no ramo aceito, chama DropBox (IL_003E), escreve
PlayerObjectHolder.m_CurrentObject=null (IL_0049), AddBox (IL_0050), Sort (IL_0056).
Portanto o mod **altera referências/estado de transporte**, sem ser a operação financeira.
Seu helper não possui chamada direta a ReduceCart/ReduceProduct. S4.

**C — Scannable:** Update chama CanBePurchased (IL_00BD); se true, DisableDevice
(IL_00CA), Purchase (IL_00D1), Interact(false,false) (IL_00DD) e eventualmente SwitchScanner.
A ordem gerenciada é inequívoca. O corpo nativo de Purchase já chama Interact antes de
retornar: há pelo menos dois pontos de interação nessa rota, não dois recibos de compra.
Uma rota de interação física externa pode consumir a flag ao terminar seu Interact externo
(I; a pilha real e detours devem ser registrados). S2/S5.

**I — Consequências:** flag antiga pode ser consumida na interação interna; caixa previamente
segurada pode marcar nova flag; várias compras podem se condensar numa flag booleana.
Não afirmar que ocorreram: são riscos demonstráveis pela ausência de correlação.
Falhar por distância/capacidade pode acontecer depois da passagem pelo fluxo de compra,
sem desfazer a transação no helper. Validade financeira nessa situação exige teste.

## 5. Carrinho nativo: o que se sabe agora

**C — Fonte:** CartManager.CartData → CartData.ProductInCarts → todos os pares de
ItemQuantity.Products continuam sendo a fonte da HUD. SalesType.PRODUCT=0; furniture,
buckets e floor boxes são listas distintas. Smart Wholesale não escreve nessas estruturas. S1/S12.

| Método / RVA | Classe | Evidência e consequência |
| --- | --- | --- |
| CartManager.AddCart(ItemQuantity,SalesType), `0xAD6AD0` | C | Encaminha a MarketShoppingCart.TryAddProduct; S3 Xref[47292] |
| CartManager.ReduceCart(ItemQuantity,SalesType), `0xAD7590` | C | Carrega MarketShoppingCart e salta a ReduceProduct em `0xAD75A4`; não é recibo de compra |
| MarketShoppingCart.ReduceProduct, `0xAE0780` | C | Seleciona lista por SalesType; compara FirstItemID em `0xAE096C`/`0xAE0981`; lê count, subtrai 1 em `0xAE0994`, grava em `0xAE099D` |
| Limpeza após redução | C | Count positivo atualiza preços/UI; count <=0 segue RemoveProduct em `0xAE0B6A`. Não usar callback de remoção como outra compra |
| MarketShoppingCart.ReduceProductNetwork, `0xAE03C0` | C/N | Existe ramo separado com redução unitária e atualização; não foi estabelecido como entrada correta para compra presencial ou para cliente |
| MarketShoppingCart.RemoveProduct / RemoveProductNetwork, `0xAE1340` / `0xAE0D10` | C/I | Usados por remoção de linha e limpeza; há remoção/despawn de UI e rede. Não são uma API demonstrada de delta N; não os chamar junto com ReduceCart |
| MarketShoppingCart.UpdateTotalPrice, `0xAE2E90` | C | Chamado pela redução; chama UpdateUI(bool) em `0xAE351D`. Não é necessário presumir ReGenerateCartUI depois de cada desconto |
| MarketShoppingCart.ReGenerateCartUI, `0xADF1F0` | C | Reconstrói linhas; aparece em Initialize/localização/sync. Não é a fonte de dados e não deve ser usado como confirmação |
| MarketShoppingCart.Purchase(bool fromTablet), `0xADDF80` | C | Fluxo distinto: DeliveryManager.Delivery em `0xADE8DF`, CleanCart em `0xADEEB1`, além de cobrança/rede. Não mapear como compra física no atacado |

**C — Quem chama ReduceCart:** o cache registra dois call sites em ScannerDevice.RemoveCart(bool),
`0x8140CB` e `0x8140F1`. O segundo está num loop de cinco iterações (`0x8140D2`–`0x8140FB`),
o que é compatível com uma unidade por chamada e está confirmado nos bytes. Não são duas
compras nem duplicidade automática: são caminhos de remoção pelo scanner. O cache é
incompleto; estes são os chamadores identificados, não uma lista universal exaustiva. S2/S3.

**C — Primeiro ID:** o leitor da HUD agrega todos os pares, mas ReduceProduct procura
FirstItemID dos registros. **I:** um produto num par que não é o primeiro, ou registros
repetidos, exige teste específico; não presumir que ReduceCart endereça qualquer par como
o CartReader. Não editar o dicionário diretamente para contornar a limitação nesta fase.

**C — Quantidade:** no caminho físico examinado, uma invocação que chega ao factory contém
uma chamada que retorna uma Box, e o decremento nativo é unitário. **E:** o usuário aprovou
as quantidades em caixas da HUD e o tomate físico 7/8. **N:** equivalência universal de uma
entrada de ProductInCarts com toda caixa comprável, inclusive variantes bakery/IDs remapeados
do scanner. Usar unidade física apenas com identidade/classificação confirmadas; jamais
ProductCount, peso ou divisão por nominal para decidir quantas caixas foram adquiridas.

**C — Rede da redução:** ReduceProduct consulta IsConnected em `0xAE0A7E`, depois envia
OnItemCountChangedWithID_Broadcast com quantidade atual/ID em `0xAE0AD4`. Esse broadcast usa
RPC; OnItemCountChangedWithID_RPC chama SetItemCountNetwork em `0x75C6BD`. Não é um recibo
idempotente de delta. No ramo positivo examinado não há gate IsMasterClient equivalente ao
de Spend. **I:** dois observadores reduzindo localmente e propagando contagens podem competir.
**N:** autorização/ordem de todos os ramos e propriedade do carrinho em host/cliente reais.
Não chamar simultaneamente ReduceCart, ReduceProduct e ReduceProductNetwork. S2/S3.

**N — O jogo já reduz após compra física?** Não há redução direta no corpo Purchase
disassemblado. Há delegados/callbacks e cadeia de detours não enumerados em memória.
Nenhuma compra foi executada ou registrada com snapshots antes/depois correlacionados.
Logo, não se pode declarar nem que há redução automática completa, nem que ela nunca ocorre.
Se o próximo diagnóstico provar redução nativa correspondente, a integração deve só observar.

## 6. Mods e patches encontrados

**C — S4–S8, atributos e corpos estáticos:**

| Mod | Alvos / chamadas confirmados | Contato com sincronização |
| --- | --- | --- |
| Loading Service 1.1.0 | Postfix WarningCanvas.Start; PurchasableProduct.Purchase; PlayerInteraction.Interact | Flag sem identidade e transporte; não é confirmação de compra |
| Scannable 1.1.0 | Postfix ScannerInteraction.Awake e CheckForInteraction; componente Update chama CanBePurchased/Purchase/Interact | Rota alternativa de entrada; não efetua ReduceCart diretamente |
| SmartScanner 0.2.0 | Postfix ScannerInteraction.EnableDevice, registrado condicionalmente ao CustomHints; Plugin.AddCart chama CartManager.AddCart | Pode alterar lista durante observação; não foi localizada redução automática de compra |
| Notepad 1.0.1 | Sem referência Harmony/patch Harmony nos metadados/corpos inspecionados; consulta catálogo/racks e mantém notas próprias | Não é fonte de compras/carrinho; não reutilizar persistência |
| Customer Counter 1.2.0 | Postfix CustomerManager.Start, Customer.GoToStore, Customer._ExitStore_d__170.MoveNext, CustomerManager.FinishedTheDay | Contagem/UI; sem chamada direta de compra ou redução localizada |

**C — SmartScanner.AddCart:** consulta Products/quantidade existente, cria ItemQuantity,
define FirstItemCount em IL_0122, chama AddCart com PRODUCT em IL_012D e invoca OnAddedItem
em IL_0145 se há delegado. Logo callback de scanner pode ser emitido por um mod, não apenas
pelo ato nativo de escanear; não é recibo financeiro. S6.

**C — Ordenação:** não foram localizados HarmonyPriority, HarmonyBefore, HarmonyAfter ou
atribuições explícitas de prioridade/ordenação nos cinco mods examinados. Loading Service,
Scannable, SmartScanner e Customer Counter referenciam HarmonyX 2.10.2.
**N:** ordem efetiva dos patches, owners ativos, prefixes que pulam original e patches
dinâmicos na sessão. Isso exige Harmony.GetPatchInfo em execução; ordem de arquivos ou
linhas Loading não prova ordem de postfixes. Postfix executado não é recibo de sucesso.

**C — Busca ampliada:** o inventário atual gerou calls para todas as DLLs de plugins,
incluindo ocultas. Não foram encontradas chamadas gerenciadas diretas adicionais a ReduceCart,
ReduceProduct, Spend/ApplyTransaction ou assinaturas OnProductPurchased/OnPurchaseCompleted
que resolvessem a correlação. Isso não exclui reflexão, RPC, interface ou código nativo.
Box Spawner e outros manipuladores de caixa continuam razões para não reconhecer spawn
genérico, movimento ou variação de estoque como compra.

**E — S9:** log existente registra Loading dos cinco mods e Smart Wholesale 0.3.0
(linhas 35/37/45/48/76/130; log com modificação UTC 22:46:07). Não contém, na seleção
de mensagens de tentativa/transação examinada, um recibo com produto, UID e resultado.
Ausência de mensagem não prova ausência de compra, especialmente com debug desativado.

## 7. Sinais de confirmação e pontos de duplicidade

| Sinal | Classe | Avaliação |
| --- | --- | --- |
| CanBePurchased=true | C/I | Gate de licença/saldo no instante consultado; não significa transação concluída |
| Purchase retornou void / postfix executou | C | Também ocorre em rejeição normal; inadequado isoladamente |
| HoldingInteract=true | C/I | Pode indicar chamada tentada; não confirma aceitação financeira remota |
| Spend / ApplyTransaction | C/I | Cobrança genérica sem ProductID/UID; requer contexto e autoridade, não saldo isolado |
| SpawnBoxLocalMarket retornou Box válida dentro de Purchase | C/I | Melhor candidato para caixa específica; ainda não prova cobrança remota nem conclusão de todo setup |
| Box.Data.UID / NetworkBox.ViewId | C/I | Correlação/deduplicação candidata; estabilidade e unicidade de sessão a validar |
| InventoryManager.OnProductPurchased : Action | C/N | Assinatura existe, sem ProductID/UID; origem, assinantes e cobertura em execução não estabelecidos |
| InventoryManager.OnPurchaseCompleted : Action<bool> | C/N | Nome e bool não definem semântica; há fluxo de scanner/rede com OnPurchaseCompleted(bool), não vincular automaticamente à compra física |
| Loading Service flag / mão ocupada / veículo recebeu caixa | C/I | Transporte/estado genérico, não identidade da transação; pode ocorrer sem correlação ou falhar depois |
| Carrinho diminuiu / dinheiro mudou | I | Sinal auxiliar; scanner, delivery e eventos concorrentes impedem atribuição isolada |

**I — Duplicidades a prevenir:** entrada física e Scannable; Interact interno e externo;
prefix/postfix/callback observando a mesma aquisição; Spend mais ApplyTransaction/RPC;
instância compradora mais host/replicação; UID de Box mais NetworkBox da mesma caixa;
desconto já feito pelo jogo/outro mod; callback de remoção como se fosse compra; reentrada
provocada pela própria redução; compras legítimas rápidas do mesmo produto confundidas por
uma janela temporal; troca de save reutilizando IDs. S2–S6 sustentam os caminhos; ocorrência
e ordem reais continuam pendentes, não são falhas observadas.

## 8. Estratégias avaliadas

**I — Avaliação técnica, nenhuma implementada ou escolhida como liberação de sincronização:**

| Estratégia | Vantagem | Limitação / decisão |
| --- | --- | --- |
| Postfix de Purchase desconta uma unidade | Simples e central | Rejeição void, RPC assíncrono e efeitos de patches tornam falso desconto possível; rejeitada isoladamente |
| Flag do Loading Service ou mão/veículo | Fácil observar | Sem vínculo produto/UID/transação; exclui compra válida sem transporte; rejeitada |
| Variação de dinheiro, estoque ou carrinho | Dados já acessíveis | Não atribui causa; concorrência, despesas, delivery, movimento e categorias confundem; rejeitada isoladamente |
| Callback geral OnProductPurchased/OnPurchaseCompleted | Potencial evento posterior | Payload/cobertura/assinantes não comprovados; apenas candidato de diagnóstico |
| Contexto de Purchase + Box/UID + transação na autoridade + mutações nativas rastreadas | Permite correlação causal e deduplicação por caixa | Exige diagnóstico de ordem/autoridade e confirmação em execução; recomendada para investigação seguinte |

**I — Recomendação:** não escolher um hook de mutação até preencher essas lacunas.
Uma chave candidata efêmera `(sessão, comprador/actor, UID da caixa)` pode consolidar sinais
da mesma caixa, com ViewId como atributo de correlação. Não é ainda uma chave comprovada;
não usar ponteiro isolado, produto+tempo ou flag global como identidade autoritativa.
Sem identidade estável ou resposta inequívoca, não sincronizar automaticamente aquele caso.

## 9. Proposta de diagnóstico temporário para próxima autorização

**I — Proposta somente, não criada/instalada:** observador temporário separado, com GUID
próprio, para manter a DLL 0.3.0 aprovada intocada. Usaria HarmonyX/interop já presentes,
sem introduzir novas bibliotecas instaladas ou dependências de outros mods. Um rebuild da
HUD aumentaria a superfície de regressão; o observador isolado é preferível neste estágio.

1. Registrar GetPatchInfo dos alvos: owners, prioridades e before/after, por sessão.
   Instalar apenas observação de entrada/saída/resultado já produzido; nunca pular original,
   substituir argumentos/retornos ou engolir exceções do jogo. Falha do observador fica isolada.
2. Correlacionar Purchase (__instance e purchaser), CanBePurchased (bool retornado),
   SpawnBoxLocalMarket (Box retornada), PlayerPurchaser.Spend/ApplyTransaction/RequestPurhcase_RPC,
   setup da NetworkBox e Interact. Apenas ler estado existente; não chamar CanBePurchased
   outra vez, Spend, spawn ou transação como forma de teste.
3. Registrar sessão, frame/tempo monotônico, profundidade de reentrada, comprador/actor e
   papel de rede, ProductID, Box.Data.UID, ViewId e identidades transitórias locais.
   Um identificador de tentativa serve só para correlacionar logs: não conta compras nem
   alimenta quantidade, lista própria, estatísticas persistidas ou estoque.
4. Observar AddCart/ReduceCart, ReduceProduct/Network, RemoveProduct/Network,
   SetItemCountNetwork, Purchase(bool), CleanCart e sincronização de CartData. Capturar
   todos os pares/quantidades antes/depois para o produto e a pilha/cadeia causal pertinente.
   Não escrever no carrinho nem disparar UpdateUI/ReGenerateCartUI.
5. Observar callbacks citados sem substituir assinantes/delegados. A técnica e a cobertura
   precisam ser verificadas para esta versão IL2CPP; se impossível observar sem interferir,
   deixar esse sinal ausente e informar a lacuna. Não acessar a flag privada do Loading Service
   como condição de sucesso nem criar dependência obrigatória dele.
6. Manter captura limitada, logs por evento, sem scans por frame ou dados pessoais/save bruto.
   Limpar contexto ao mudar mundo/save/player; remover apenas patches próprios ao desinstalar.
   Não usar ordem de log de threads/máquinas como relógio global sem correlação.

**I — Saída necessária desse diagnóstico:** uma sequência completa para aquisição válida e
rejeitada, atribuindo caixa, comprador, aceite na autoridade e eventual redução nativa; distinguir
compra sem transporte. Se o cliente só observa envio sem confirmação correlacionável, manter
multiplayer bloqueado para sincronização, ainda que single-player possa vir a ser validado.

## 10. Proposta técnica da implementação posterior

**I — Não executada; depende de autorização e evidências da etapa anterior:**

1. Manter CartReader/HUD/WarehouseReader como estão; eventos não alteram diretamente textos
   nem incrementam estoque presumido. Caixa em mão/veículo não vira caixa armazenada na HUD.
2. Consolidar evidências por aquisição/caixa confirmada e sessão; nenhum segundo carrinho,
   cadastro persistente ou contador artificial de compras. Mais de uma caixa exige identidades
   distintas, não estimativa por gasto/conteúdo. Timeout/ambiguidade não vira compra confirmada.
3. Definir exatamente **um executor** autorizado por operação na rede, depois de validar
   propriedade/roteamento real. Não presumir que IsMasterClient sozinho resolve toda autoridade
   nem aplicar fallback local quando uma solicitação de rede falhar.
4. Reconhecer desconto nativo somente quando causalmente ligado à mesma aquisição. Diferença
   entre dois snapshots agregados não atribui causa quando há remoção manual/compra concorrente.
   Se o jogo já reduziu, apenas acompanhar; se a atribuição for ambígua, não compensar.
5. Só após provar ausência de desconto nativo, identidade, autoridade e representação adequada
   do produto: usar uma única entrada nativa de redução, **uma vez por caixa**, com PRODUCT.
   ReduceCart é candidato para registros suportados; não passar N esperando delta N, não
   chamar sua implementação interna também, e não editar Products diretamente.
6. Produto ausente ou quantidade já zero: não adicionar/recriar linha. Registro multichave,
   UID inválido/repetido, save novo, transação indefinida ou rede sem confirmação: não mutar.
   Compras além da lista não criam quantidades negativas por conta própria.
7. Validar o pós-estado nativo e contabilizar a identidade como processada no executor.
   Como o retorno é void e pode haver rede, não repetir cegamente após timeout/exceção nem
   restaurar snapshot por escrita direta. Isolar/desativar o caso e registrar ambiguidade.
8. Deixar o polling existente atualizar HUD/estoque. Sem reconstrução manual de toda a UI
   ou alterações em outros mods. Remoção manual pelo scanner continua disponível.

**N — Liberação de ReduceCart:** não está demonstrada segurança geral para sincronização
automática. Há agora evidência concreta de decremento unitário e propagação da quantidade,
mas faltam recibo causal, autoridade real, comportamento com registros especiais e prova de
ausência de desconto anterior. Nem a API correta nem um deduplicador isolado resolvem isso.

## 11. Roteiro de testes manuais para etapa autorizada

**I — Roteiro proposto; nenhum destes testes de compra foi executado nesta fase.** Compras,
movimentações, saldo insuficiente e alteração de configuração exigem participação/autorização
posterior. Não fabricar cenários editando dinheiro/save ou desativando mods agora.

| Cenário | Observar no diagnóstico e critério para decisão futura |
| --- | --- |
| Cenoura 9, uma compra válida por interação física | Um ProductID/UID adquirido, transação atribuída e sequência do carrinho; futuro esperado 8, sem presumir desconto nesta fase |
| Mesmo caso pelo Scannable | Purchase e Interact interno/externo correlacionados; um único fato de aquisição |
| Produto diferente / ponderado / caixa parcial | Identidade física define caixa; conteúdo/peso não define quantidade; validar categorias separadamente |
| Bakery/variante/ID remapeado pelo scanner | Confirmar ProductID comprável versus ID da lista; não transportar regra de tomate sem prova |
| Produto ausente da lista | Aquisição não cria linha nem valor negativo |
| Lista com 1, compras válidas adicionais | Primeira redução nativa/prevista reconhecida; restantes não recriam item |
| Saldo insuficiente / licença bloqueada | Gate false, nenhuma aquisição confirmada e nenhum desconto indevido |
| Sem tecla / raycast inválido / interação cancelada | Nenhuma confirmação fictícia; mapear cancelamento real ainda não identificado |
| Veículo distante / carroceria cheia | Distinguir aceite financeiro e Box criada de falha posterior de transporte |
| Caixa já segurada / mover caixa existente / Box Spawner | Não classificar flag, spawn fora de Purchase ou movimento como nova aquisição |
| Duas compras rápidas do mesmo produto | Dois UIDs legítimos; não colapsar por produto+janela de tempo |
| Reentrada, callback/RPC repetido, mesma caixa replicada | Uma identidade de aquisição; nenhum segundo desconto por sinal complementar |
| Remoção manual pelo scanner durante compra | Atribuição causal, não simples diferença agregada; ambiguidade bloqueia compensação |
| Compra por tablet/computador/delivery | Fluxo separado e limpeza nativa; não aplicar segundo desconto presencial |
| Host, cliente, dois jogadores simultâneos, latência/desconexão | Aceite/autoridade e propagação correlacionados; sem dois executores ou retry cego |
| Registros repetidos ou Products com várias chaves | Verificar FirstItemID e delta efetivo; não editar coleção para forçar resultado |
| Retorno ao menu / outro save / recarga do mesmo save | Contexto e deduplicação não atravessam sessão; UID reutilizado não vira compra antiga |
| Mods ativos e diferentes configurações | Primeiro manter instalação atual; testar variações somente se autorizadas, registrando ordem real dos patches |

**I — Critério de avanço:** aprovar traces válidos/negativos, correlacionar caixa/cobrança/
carrinho na autoridade, demonstrar ausência de duplicação e fechar as categorias suportadas.
Só então solicitar implementação de um escopo limitado. Não avançar automaticamente.

## 12. Preservação e encerramento

**C — Escopo de escrita:** somente este documento no conjunto versionável e evidências/
ferramentas offline em `artifacts/phase05/`, ignorado pelo Git. Nenhuma alteração em src,
csproj, dependências do projeto, versão, configuração instalada, DLL, assembly do jogo ou mod.
Não houve compras, movimentações, alterações de estoque/dinheiro/save ou início do jogo.
Não se recompilou/instalou o Smart Wholesale nem se aplicou qualquer patch de runtime.

**C — Verificação final:** os **44 arquivos** do inventário inicial (plugins/arquivos auxiliares,
configurações e os três binários de jogo/metadata selecionados) permaneceram idênticos em
SHA-256, tamanho e data de modificação. A DLL instalada mantém o hash 0.3.0 informado na seção 2.
HEAD permaneceu `f8b342593b72b66146b025c6511d02b9c9a30285`, sem diff de arquivos rastreados;
único arquivo novo versionável: `docs/phase-05-sync-investigation.md`, não commitado.
Resultado em `artifacts/phase05/final-verification.json`. Não se afirma um novo hash recursivo
de toda a instalação, apenas a comparação desses arquivos selecionados. Backups e evidências
anteriores foram preservados.

**Decisão:** manter a 0.3.0 aprovada; próximo passo recomendado é autorizar exclusivamente
o diagnóstico temporário descrito, ainda sem redução automática do carrinho.
