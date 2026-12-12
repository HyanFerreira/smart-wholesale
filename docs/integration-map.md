# Mapa de integração

## Fase 05.6 — superfície nova da0.4.0

Somente compra física offline com ancestral HoldingInteract, gate interno e cadeia
financeira/Box/UID correlacionada é candidata. `SaveManager.Progression.Money` é campo
somente de leitura usado para conferir débito Single; MoneyTransition pode retornar sem
debitar. `BoxData.m_UID` evita getter que possa criar identidade.

`WholesaleSyncNative.Reduce` contém a única invocação de escrita:
`CartManager.ReduceCart(ItemQuantity existente, SalesType.PRODUCT)`. Uma unidade por chamada,
FirstItemID compatível e registro de chave única; pós-leitura exata obrigatória. Não chamar
ReduceProduct/RemoveProduct junto, setters de quantidade, delegates, UI ou RPC próprios.
Os demais hooks de carrinho/UI são invalidação de candidatos, incluindo Purchase delivery;
não implementam processamento adicional de pedido/entrega.

Build não prova detour/runtime. Ver [relatório05.6](phase-05.6-implementation-report.md),
[desenho](phase-05.5-sync-design.md) e evidências anteriores preservadas. As seções antigas
abaixo mantêm seu contexto histórico de investigação.

## Fase 04 — estoque físico somente de leitura

WarehouseReader → WarehouseAudit → WarehouseStock/Cache → coluna existente de ShoppingHud.
APIs efetivas: RackManager.m_Racks, Rack.RackSlots/IsPlacingMode, RackSlot.OwnRack/Data/HasLabel,
RackSlotData.ProductID/BoxCount/RackedBoxDatas, BoxData.ProductID/UID,
InventoryManager.GetSlotBoxCapacity, RackManager.GetAllRackslotsWithLabel/RackSlots,
IDManager.ProductSO/IsBakeryProduct, RackManager.m_FrozenBakeryProductIds,
PlayerManager.PlayerInstances, PlayerInstance.PlayerObjectHolder/CurrentObject e Box.Data.
Somente getters/consultas. Nenhum setter, compra, patch, dependência ou consulta a outros mods.

UID único = caixa física; capacidade somada de slots únicos etiquetados; sem ProductCount,
peso ou divisão. Confronto de conjuntos dos índices; inconsistência dá `—` por produto.
Caixas em mãos conhecidas são excluídas; sem enumeração de chão/veículo/display.
OnlyBoxesGetRackAmountEach/nativePairRaw **removido** por evidência de retorno não confiável.
Bakery/frozen não suportado até provar o caminho especial GetRackSlotIncludeFreezeBox.
O teste físico aprovado é tomate 7/8; outros cenários e render 0.3.0 seguem pendentes.
Compra presencial continua somente investigação futura, sem sincronização na 0.3.0.
Ver [relatório da Fase 04](phase-04-report.md).

## Fase 03 — novas leituras diagnósticas, ainda sem valores na HUD

APIs reconferidas no mesmo Assembly-CSharp: `RackManager.m_Racks`, `Rack.RackSlots`,
`Rack.IsPlacingMode`, `RackSlot.OwnRack/Data/HasLabel`, `RackSlotData.ProductID/BoxCount/RackedBoxDatas`,
`BoxData.ProductID/UID/ProductCount`, `InventoryManager.GetSlotBoxCapacity(RackSlot,int)` e
`OnlyBoxesGetRackAmountEach(int)`, além dos índices RackSlots/GetAllRackslotsWithLabel.
Detalhamento de tipos, retornos, parâmetros e limites em
[warehouse-inventory-investigation.md](warehouse-inventory-investigation.md).

GetSlotBoxCapacity é público no wrapper e corresponde a método **privado nativo**.
BoxCount é getter nativo; os wrappers não revelam seus corpos. Leituras reais via esses
membros foram implementadas para diagnóstico somente, não executadas nesta sessão.
Nenhuma conclusão sobre capacidade física ou ordem da tupla foi promovida a confirmação.

O usuário aprovou explicitamente preparar diagnóstico, instalar a 0.2.0 e iniciar manualmente
para comparar um produto com caixas/posições reais. Até lá, armazém permanece `—` sem bypass.
Sem patches de compra, novos produtos no carrinho ou acesso a arquivos de save.

## Atualização da Fase 02 — APIs usadas na 0.1.0

Implementação: [hud-implementation.md](hud-implementation.md). O inventário abaixo preserva
a investigação 0.0.1; recomendações de mutação/patch continuam futuras, não foram implementadas.

**Confirmado por metadados/build:** CartManager herda `NoktaSingletonPunCallbacks<CartManager>`;
o acesso correto é essa família, não `NoktaSingleton<CartManager>` nem MyBox.Singleton de
mods antigos. `HasInstance`, `Instance`, CartData/ProductInCarts e todos os pares Products são
lidos. Nenhum setter/método de mutação é chamado. O teste Cecil verifica essa família de acesso.

Novos membros inspecionados e utilizados:

- `PlayerManager.LocalPlayer : PlayerInstance`, `PlayerInput : UnityEngine.InputSystem.PlayerInput`.
- `PlayerInstance.PlayerInteraction : PlayerInteraction`; `PlayerInteraction.Pause/InGameMenu : bool`.
- `EscapeMenuManager.IsPauseMenuOpened : bool`.
- `UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle`, identidade de player/CartData
  para invalidar recursos entre sessões. Nenhum save é lido ou gravado pelo plugin.
- `UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale.Identifier.Code`.
- `PlayerInput.actions.bindings`, `InputBinding.effectivePath`, enumerador IL2CPP não genérico
  para checar conflito de teclado sem modificar bindings.
- `UnityEngine.UI.ScrollRect`, `RectMask2D`, `Image`, `Canvas` e `TMPro.TextMeshProUGUI`.
- Sprite names `icon_shopping_52`/`icon_shopping_26` encontrados em resources.assets por UnityPy;
  procura somente entre recursos carregados. Fonte candidata `UptownBoy SDF`, fallback TMP nativo.

**Confirmado em execução:** plugin inicial registrado/carregado no BepInEx, configuração própria
gerada, startup completo. **Ainda pendente em execução:** dados de produtos reais, unidades por
categoria, recursos visuais da HUD, gates de pausa/menu, troca de save e bindings efetivos no mundo.
Comparar soma com GetAllProductBoxCountInCart é guarda de consistência, não comprovação universal
de todas as categorias. Estoque/capacidade e compras não são acessados pela implementação.

Loading Service detalhado em [wholesale-loading-investigation.md](wholesale-loading-investigation.md).
Nenhum ponto de confirmação universal de compra foi estabelecido; não há redução automática.

## Como interpretar as evidências

Auditado em 2026-12-11 contra os hashes de [game-investigation.md](game-investigation.md).
**Confirmado (assinatura)** comprova existência, tipos e parâmetros; não execução nem
semântica interna. **Inferido** significa uso candidato a validar. **Não identificado**
significa ausência de um ponto confiável estabelecido, mesmo que existam métodos sugestivos.

Evidências locais reproduzíveis:

- **E1:** `BepInEx/interop/Assembly-CSharp.dll`, metadados Cecil em
  `artifacts/investigation/game-signatures.txt`; ILSpy confirma wrappers runtime_invoke.
- **E2:** `plugins/SmartScanner.dll`, chamadas em SmartScanner.calls.txt.
- **E3:** `plugins/Notepad/Notepad.dll`, MIT local; Notepad.calls.txt e inspeção de Notepad.Game.
- **E4:** CustomerCounter.dll, referências de métodos/strings/atributos em CustomerCounter.calls.txt.
- **E5:** ScannableLocalMarketProducts.dll e LocalMarketLoadingService.dll, referências de chamadas/patches.
- **E6:** configs locais e LogOutput.log; registros de execução histórica, não testes novos.

Os arquivos `artifacts` são locais e ignorados, não documentação redistribuída.
Os nomes abaixo são reais. Exceto namespaces escritos explicitamente, os tipos estão no
**namespace global**, em **Assembly-CSharp.dll**. Coleções de dados do jogo pertencem a
`Il2CppSystem.Collections.Generic`, não a System.Collections.Generic gerenciada.

## Carrinho nativo

| Assinatura / membro | Estado e evidência | Uso candidato / limitação |
| --- | --- | --- |
| `CartManager.CartData : CartData` | Confirmado, E1 | Fonte de dados canônica candidata |
| `CartManager.MarketShoppingCart : MarketShoppingCart` | Confirmado, E1/E2 | Acesso ao componente UI/lógica |
| `CartData.ProductInCarts : List<ItemQuantity>` | Confirmado, E1/E2 | Lista de produtos; não unir com Furniture/Buckets/FloorBoxes |
| `ItemQuantity.Products : Dictionary<int,int>` | Confirmado, E1/E2 | IDs e quantidades; não usar nome como chave |
| `ItemQuantity.FirstItemID : int`, `FirstItemCount : int` | Confirmado, E1/E2 | Conveniência; não presumir que cada estrutura só contém uma chave |
| `ItemQuantity.ProductPrice : Dictionary<int,float>` | Confirmado, E1 | Preservar preços/estrutura; não reconstruir arbitrariamente |
| `void CartManager.AddCart(ItemQuantity salesItem, SalesType salesType)` | Confirmado, E1/E2 | SmartScanner referencia a operação nativa |
| `void CartManager.ReduceCart(ItemQuantity salesItem, SalesType salesType)` | Confirmado, E1 | Candidato à redução; unidade, clamping, limpeza e rede inferidos |
| `bool MarketShoppingCart.TryAddProduct(ItemQuantity salesItem, SalesType salesType)` | Confirmado, E1 | Existência; sem uso nesta fase |
| `void MarketShoppingCart.ReduceProduct(ItemQuantity salesItem, SalesType salesType)` | Confirmado, E1 | Não chamar junto com ReduceCart sem conhecer encadeamento |
| `void MarketShoppingCart.ReduceProductNetwork(ItemQuantity salesItem, SalesType salesType)` | Confirmado, E1 | Não escolher rota pela nomenclatura apenas |
| `void MarketShoppingCart.RemoveProduct(ItemQuantity productData, SalesType salesType)` | Confirmado, E1 | Remoção pode significar linha inteira; não equivale a reduzir N |
| `void MarketShoppingCart.RemoveProductNetwork(ItemQuantity productData, SalesType salesType)` | Confirmado, E1 | Semântica pendente |
| `void MarketShoppingCart.OnItemCountChangedByButtons(int amount, int carItemIndex)` | Confirmado, E1 | Entrada de alteração por índice da UI; frágil para identificação |
| `void MarketShoppingCart.SetItemCountNetwork(int amount, int productID)` | Confirmado, E1 | O parâmetro é ID do produto; validar autoridade antes de considerar |
| `void MarketShoppingCart.ReGenerateCartUI()` | Confirmado, E1 | Recriação UI candidata, não necessária após toda mutação se nativo já atualiza |
| `void MarketShoppingCart.UpdateUI(bool hasMoney)`, `void UpdateTotalPrice()` | Confirmado, E1 | Atualização original; ordem e efeito desconhecidos |
| `void MarketShoppingCart.CleanCart()` | Confirmado, E1 | Considerar invalidação após delivery/carregamento |
| `int MarketShoppingCart.GetAllProductBoxCountInCart()` | Confirmado, E1 | Indício forte de quantidade em caixas; comportamento ainda inferido |
| `int MarketShoppingCart.ItemCountInCart` | Confirmado, E1 | Não assumir que conta somente produtos |
| `void MarketShoppingCart.Purchase(bool fromTablet)` / `PurchaseNetwork(bool fromTablet)` | Confirmado, E1 | Fluxo de compra por delivery separado do mercado presencial |
| `void CartManager.Initialize()`, `void MarketShoppingCart.Initialize()` | Confirmado, E1 | Renovar referências após ciclo de vida; timing pendente |
| `void CartManager.SyncCartData_RPC(string json)` | Confirmado, E1 | Carrinho sincronizado; não cachear estado mutável permanentemente |

`SalesType`: PRODUCT=0, SHELF=1, BUCKET=2, FLOORBOX=3 (constantes E1).
`CartData` tem listas separadas `FurnituresInCarts`, `BucketsInCarts`, `FloorBoxesInCarts`.

**Caixas:** nomes GetAllProductBoxCountInCart, dados ProductAmountOnPurchase e uso do
SmartScanner sustentam a interpretação; o corpo nativo que converte quantidade não está nos
wrappers. Classificar a semântica de todas as categorias, incluindo ponderados/bakery, como
**inferida**, não confirmada em execução. ItemQuantity é estrutura genérica reutilizada em
estoque/venda; `FirstItemCount` isolado não define unidade universal.

Não foi identificado evento geral confiável de "carrinho mudou". `ScannerDevice.OnAddedItem`
é `Il2CppSystem.Action<ItemQuantity,SalesType>` e OnRemoveItem é `Action<ItemQuantity>`:
são callbacks expostos como propriedades interop, não eventos C# garantidos para todas as rotas.
Se usados futuramente, preservar assinantes e remover apenas o delegado próprio.
Considerar postfixes de mutações locais/de rede e flag dirty consolidada, após validação,
sem aplicar patches nesta fase. Não depender apenas do scanner ou SmartScanner.

### Rede

Assinaturas confirmadas E1, todas retornam void:

```text
NetworkMarketShoppingCart.TryAddProduct_Request(ItemQuantity salesItem, SalesType salesType)
NetworkMarketShoppingCart.RemoveProductFromCart_Request(ItemQuantity productData, SalesType salesType)
NetworkMarketShoppingCart.RemoveProductFromCart_Broadcast(ItemQuantity productData, SalesType salesType)
NetworkMarketShoppingCart.OnItemCountChangedWithID_Broadcast(int amount, int cartItemId)
NetworkMarketShoppingCart.Purchase_Request(bool fromTablet)
NetworkMarketShoppingCart.Purchase_Response(bool fromTablet)
NetworkMarketShoppingCart.Purchase_Broadcast(bool fromTablet)
NetworkMarketShoppingCart.Purchase_RPC(bool fromTablet)
NetworkMarketShoppingCart.SyncMarketShoppingCartState_RPC(string cartDataJson)
```

Não executar Broadcast/RPC diretamente nem alterar dicionário local ignorando servidor.
Autoridade host/cliente, identidade do comprador e momento de confirmação **não identificados**.

## Produtos

| Assinatura / membro | Estado | Implicação |
| --- | --- | --- |
| `ProductSO IDManager.ProductSO(int id)` | Confirmado E1/E3 | Catálogo por ID |
| `IDManager.Products : IReadOnlyList<ProductSO>` | Confirmado E1 | Enumeração disponível; HUD precisa somente dos IDs no carrinho |
| `ProductSO.ID : int` | Confirmado E1 | Chave única candidata; nomes iguais não agregam IDs distintos |
| `ProductSO.ProductIcon : UnityEngine.Sprite` | Confirmado E1/E3 | Usar sprite original em Image; não exportar assets |
| `string LocalizationManager.LocalizedProductName(int productID)` | Confirmado E1/E3 | Nome localizado candidato principal |
| `ProductSO.LocalizedName : UnityEngine.Localization.LocalizedString` | Confirmado E1 | Alternativa, respeitar carregamento de tabelas |
| `ProductSO.ProductName : string`, `ProductBrand : string` | Confirmado E1 | Nome bruto/marca; não substituir localização pelo bruto sistematicamente |
| `ProductSO.Category : ProductSO.ProductCategory` | Confirmado E1 | Filtrar classes de produto com cautela |
| `ProductSO.ProductAmountOnPurchase : int` | Confirmado E1 | Nominal por compra; validar exceções |
| `ProductSO.GridLayoutInBox / GridLayoutInStorage : GridLayout3D.GridLayout` | Confirmado E1 | Geometria de produto; não usar como capacidade física de racks sem validação |
| `WeightedProductSO : ProductSO`, `Weight : float`, `Code : ushort`, `BasePurchaseWeightRange : Vector2` | Confirmado E1 | Produtos pesados existem; unidades nominais não são caixas físicas |
| `void LocalizationManager.OnLocaleChanged(UnityEngine.Localization.Locale newLocale)` | Confirmado E1 | Invalidar nomes após idioma; assinatura não comprova evento externo |

**Viabilidade:** leitura de nome/sprite bem sustentada por API e Notepad instalado.
Disponibilidade durante menus/carregamento e sprites nulos ainda requer validação.
Não foi identificado um campo universal de variante; preservar nome localizado e ID,
investigar se há necessidade real de complemento de marca.

## Armazém: ocupação física e capacidade

| Assinatura / membro | Estado / evidência | Limite |
| --- | --- | --- |
| `RackManager.RackSlots : Dictionary<int,List<RackSlot>>` | Confirmado E1/E3 | Validar slots duplicados/obsoletos ao carregar ou mover racks |
| `List<RackSlot> RackManager.GetAllRackslotsWithLabel(int productID)` | Confirmado E1 | Candidato a posições atribuídas, inclusive vazias; semântica inferida |
| `List<RackSlot> RackManager.GetAllRackslots(int productID)` | Confirmado E1 | Diferença para WithLabel pendente |
| `RackSlot.Data : RackSlotData` | Confirmado E1/E3 | Modelo armazenado, útil com caixas desmaterializadas |
| `RackSlotData.ProductID : int`, `BoxID : int` | Confirmado E1 | Identificação de atribuição/geometria |
| `RackSlotData.BoxCount : int` | Confirmado E1/E3 | Notepad soma esse membro; comportamento físico inferido |
| `RackSlotData.RackedBoxDatas : List<BoxData>` | Confirmado E1 | Caixas lógicas mesmo sem GameObject visível |
| `RackSlotData.TotalProductCount : int` | Confirmado E1 | Unidades, não substituir BoxCount |
| `RackSlot.Boxes : List<Box>` | Confirmado E1 | Pode não conter caixas desmaterializadas |
| `BoxData.ProductID : int`, `ProductCount : int`, `UID : int` | Confirmado E1 | Parcialidade e identidade física candidata |
| `int InventoryManager.GetSlotBoxCapacity(RackSlot slot, int productID)` | Confirmado E1 | Melhor candidato nativo por posição; validar parâmetro/resultado |
| `BoxSO InventoryManager.BoxSOOfProduct(int productID)` | Confirmado E1 | Tamanho da caixa correspondente |
| `ValueTuple<int,int> InventoryManager.OnlyBoxesGetRackAmountEach(int productID)` | Confirmado E1 | Significado/ordem do par não provados |
| `ValueTuple<int,int> InventoryManager.OnlyBoxesGetRackProductAmountEach(int productID)` | Confirmado E1 | Não confundir contagem de produtos com caixas |
| `BoxSO IDManager.BoxSO(int id)` / `BoxSO.GridLayout` | Confirmado E1 | MoreDetailedTabletInventory referencia `BoxGridLayout3D.GridLayout.boxCount` |
| `InventoryManager.OnInventoryChanged : Il2CppSystem.Action` | Confirmado E1 | Callback de invalidação candidato; cobertura não comprovada |
| `RackManager.OnRackCountChanged : Il2CppSystem.Action` | Confirmado E1 | Mudança de racks pode não incluir etiquetas/remoção de uma caixa |

**Proposta inferida:** deduplicar posições atribuídas ao mesmo ID, somar BoxCount para atual
e GetSlotBoxCapacity por posição para capacidade. Validar ambos antes de codificar.
Uma caixa parcialmente cheia conta uma posição. Produtos por peso também usam caixas físicas;
não transformar peso em número de caixas. Chão/veículo/mão/exposição ficam fora do estoque de
racks proposto; a opção existente CountProductsOnGroundWithStorage não define o requisito.

Sem posição atribuída: proposta `(0/0)` se não houver caixas válidas no armazém; não tratar
como catálogo inexistente. Se houver caixas em slots sem etiqueta, dados inconsistentes ou
produto trocado, comportamento deve ser definido com evidência, sem forçar `atual <= capacidade`.
Ocupação/capacidade de rack carregado, vazio com etiqueta, caixas parciais e desmaterializadas
são casos **ainda não confirmados em execução**.

## Compras presenciais — investigação prioritária

| Assinatura | Estado / evidência | Papel possível |
| --- | --- | --- |
| `bool PurchasableProduct.InstantInteract()` | Confirmado E1 | Entrada de interação; não comprova compra |
| `bool PurchasableProduct.CustomInteract()` | Confirmado E1 | Interação alternativa; retorno não definido como sucesso financeiro |
| `bool PurchasableProduct.RemoteInteract(string userId)` | Confirmado E1 | Entrada remota, demanda autoridade/contexto |
| `bool PurchasableProduct.CanBePurchased(IPurchaser purchaser)` | Confirmado E1/E5 | Validação candidata; razão de recusa e revalidação internas desconhecidas |
| `void PurchasableProduct.Purchase(IPurchaser purchaser)` | Confirmado E1/E5 | Candidato central; **retorno void não comprova sucesso** |
| `PurchasableProduct.ProductSO : ProductSO` | Confirmado E1/E5 | ID do produto adquirido candidato |
| `float PurchasableProduct.GetCost()` | Confirmado E1 | Custo, não evento |
| `IPurchaser.Money : float` / `void IPurchaser.Spend(float cost)` | Confirmado E1 | Capacidade de pagar / gasto; sem ID de transação |
| `void PlayerPurchaser.Spend(float cost)` | Confirmado E1 | Cobrança candidata |
| `void PlayerPurchaser.ApplyTransaction(float cost)` | Confirmado E1 | Transação candidata, retorno void e sem produto |
| `void PlayerPurchaser.RequestPurhcase_RPC(float cost)` | Confirmado E1 | Grafia **Purhcase** é a real; ordem e confirmação de rede desconhecidas |
| `InventoryManager.OnProductPurchased : Action` | Confirmado E1 | Não fornece ID/quantidade; não é recibo inequívoco |
| `InventoryManager.OnPurchaseCompleted : Action<bool>` | Confirmado E1 | Significado do bool desconhecido; pode envolver delivery |
| `void DeliveryManager.Delivery(CartData cartData)` | Confirmado E1 | Fluxo separado; não observar toda criação de caixa como compra |

Fluxo **inferido** a partir dessas superfícies: interação → CanBePurchased → Purchase →
Spend/ApplyTransaction → caixa/entrega. **A ordem exata, condicionais, desconto e criação da
caixa não foram confirmados**: ILSpy revela chamadas `IL2CPP.il2cpp_runtime_invoke`, não o
corpo C# original. Scannable chama CanBePurchased e Purchase; LoadingService tem postfix
em Purchase. Esses usos apoiam a escolha do candidato, não fornecem confirmação de transação.

**Não identificado:** ponto que produza confirmação inequívoca de sucesso com produto,
comprador, quantidade efetiva, identidade de transação e autoridade de rede.
Não recomendar como seguro um postfix que reduz incondicionalmente o carrinho.
CanBePurchased em prefix + ausência de exceção também não bastam: saldo pode mudar,
outro mod pode pular original, a execução pode ser remota/assíncrona ou haver nova validação.

`__Project__.Scripts.WholeSale.WholeSaleManager` possui `void Buy()`, `Sell()`, `AcceptOffer()`,
`DeclineOffer()`, `CancelOffer()` e `bool CanAcceptOffer(bool isBuyOffer)`. Campos m_RandomProductCount,
WholeSaleScreen e métodos GenerateOffer sustentam sistema de **ofertas**, distinto das lojas
LocalMarket. Não confundir o nome Wholesale com a compra presencial pretendida.

### Patch futuro: condições para decidir

Somente após autorização de investigação em execução, observar a cadeia nativa/patches
existentes e correlacionar uma confirmação real. Se não existir callback suficiente,
instrumentar a transação central e resultado concreto dentro de contexto por invocação,
validando autoridade e alterações esperadas. Saldo, clique e spawn seriam apenas evidências
auxiliares, nunca sinais isolados. Não introduzir ledger persistente de compras.

Uma vez comprovado o sucesso: reduzir `min(caixasConfirmadas, caixasAtuaisNoCarrinho)` via
rota nativa validada; item ausente é no-op; conservar operação/UI/rede original e preços.
Não processar ao mesmo tempo Purchase, Spend e spawn. Reentrância/deduplicação podem usar
contexto transitório, mas identidade/escopo ainda precisam ser descobertos.

| Cenário obrigatório posterior | Resultado esperado |
| --- | --- |
| Cancelamento ou saldo insuficiente | Nenhuma alteração no carrinho |
| Produto ausente / quantidade comprada maior que lista | Não adicionar / limitar a zero |
| Várias caixas numa operação ou compra rápida repetida | Desconto exato; não deduplicar compras legítimas por tempo/ID apenas |
| Prefix de outro mod pulando original | Sem desconto sem confirmação real |
| Callback duplicado, RPC e execução no host/cliente | Uma única redução pela autoridade correta |
| Delivery pelo computador/tablet | Sem desconto adicional pelo detector presencial |
| Box Spawner, carregar/mover/pegar caixa, Loading Service | Nenhuma compra fictícia |
| Salvar/carregar outro slot, voltar ao menu | Limpar contexto transitório/referências, sem alterar saves |
| Com e sem SmartScanner / Scannable | Fonte de dados sempre nativa; nenhum hard dependency |

**Viabilidade:** compra central tem candidato concreto; sincronização segura ainda **não
comprovada**. Esse é o principal bloqueio técnico de 0.3.0, não do build 0.0.1.

## Interface, ciclo de vida e configuração

uGUI (`UnityEngine.UI`, Canvas/RectTransform/Image) e TMP confirmados pelas dependências e
campos nativos, junto de Unity Localization. UIElements presente não significa HUD feita nele.
E4 referencia `---UI---/Ingame Canvas/Time BG`, clone de background e `UptownBoy SDF`.
Esses caminhos/fontes são evidência estática do mod instalado; a hierarquia viva não foi aberta.
CanvasScaler, ordem de renderização, safe areas, pausa/menus e conflito visual com Notepad
precisam de inspeção em execução, em resoluções variadas.

`SaveManager.Load(SaveInfo)`, `ApplySaveData()`, `Clear()`, CartManager.Initialize e
RackManager.LoadSaveProgress existem (E1). São pontos para estudar descarte/rebind de caches,
não autorização para ler/gravar saves. HUD futura deve existir por sessão e desaparecer
em menus/carregamento; não usar singleton antigo após troca de save.

`BepInEx.Unity.IL2CPP.BasePlugin.Load()` e propriedades Log/Config confirmadas no core.
ConfigFile possui `ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, string description)`.
Usar configuração simples; futuramente um `ConfigEntry<UnityEngine.KeyCode>` evita depender
da DLL separada KeyboardShortcut do ConfigurationManager. Combinações de teclas, se necessárias,
pedem decisão posterior. F8 permanece sugestão; nenhuma configuração funcional foi criada.
