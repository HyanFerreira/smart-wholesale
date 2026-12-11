# Mods instalados

Fonte principal: atributos `BepInPlugin` e referências de assembly, lidos por Mono.Cecil;
configurações `.cfg`; log preexistente. Enumeração final inclui diretórios ocultos.
**17 DLLs com metadados de plugin**, das quais **15 têm linha Loading no log consultado**.
Presença não é confirmação de funcionamento; "carregado" refere-se apenas ao log histórico.

Todos os nomes de arquivo abaixo são relativos a `BepInEx/plugins/`.
`Core/IL2CPP` significa dependência de compilação do BepInEx 6 correspondente.
As referências a versões diferentes não são prova isolada de conflito em execução.

Frameworks declarados nos metadados: net6.0 em ConfigManager, Box Spawner, SmartScanner,
SirW_CustomHints, Tablet Sorter, Notepad e os três plugins Tobey; .NET Framework 4.7.2 em
Customer Counter, Local Market Loading Service, More Detailed Tablet Inventory,
No More Doors Revival e Scannable; netstandard2.1 em RicherCustomer, SmarterRestockers
e SmartPocketBoxes. O framework declarado isoladamente não define o carregador: vários
plugins net472 usam BasePlugin IL2CPP e aparecem no log; a referência/base BepInEx 5 dos
dois mods antigos é evidência adicional, não uma conclusão tirada apenas do TFM.

| Nome / versão | GUID | DLL | Dependências relevantes / estado |
| --- | --- | --- | --- |
| BepInExConfigManager 1.3.0 | `com.sinai.BepInExConfigManager` | BepInExConfigManager.Il2Cpp.CoreCLR.dll | Core/IL2CPP, UniverseLib.BIE.IL2CPP.Interop, patcher próprio; carregado |
| Box Spawner 1.1.0 | `com.tomcyk91.boxspawner` | Box Spawner.dll | Core/IL2CPP, interop/game; carregado |
| Customer Counter 1.2.0 | `CustomerCounter` | CustomerCounter.dll | Core/IL2CPP, HarmonyX 2.10.2, TMP, UI, MyBox; carregado |
| Local Market Loading Service 1.1.0 | `LocalMarketLoadingService` | LocalMarketLoadingService.dll | Core/IL2CPP, HarmonyX, LocalMarketExpressDelivery 1.1.2 por referência; dependência BepInEx soft `LocalMarketExpressDelivery` (flags 2); carregado |
| More Detailed Tablet Inventory 1.5.0 | `MoreDetailedTabletInventory` | MoreDetailedTabletInventory.dll | Core/IL2CPP, HarmonyX, TMP, MyBox; carregado |
| No More Doors Revival 1.1.0 | `NoMoreDoorsRevival` | NoMoreDoorsRevival.dll | Core/IL2CPP, HarmonyX, MyBox; carregado |
| RicherCustomer 1.5.0 | `RicherCustomer` | RicherCustomer.dll | Core/IL2CPP, HarmonyX, game; carregado |
| Scannable Local Market Products 1.1.0 | `ScannableLocalMarketProducts` | ScannableLocalMarketProducts.dll | Core/IL2CPP, HarmonyX, Physics/InputLegacy/MyBox; CustomHints opcional conforme página; carregado |
| SirW_CustomHints 2.3.0 | `SirW_CustomHints` | SirW_CustomHints.dll | Core/IL2CPP, HarmonyX, TMP/UI/Localization/LeanPool/MyBox; carregado |
| Smarter Restockers 1.2 | `dev.appeazethecheese.smartrestockers` | SmarterRestockers.dll | BepInEx **5.4.22**, Harmony 2.9, EmployeeTrainingProgram 2.2, DOTween; sem linha Loading |
| SmartPocketBoxes 1.4.6 | `SmartPocketBoxes` | SmartPocketBoxes.dll | BepInEx **5.4.20**, Harmony 2.7, MyBox; sem linha Loading |
| SmartScanner 0.2.0 | `SmartScanner` | SmartScanner.dll | Core/IL2CPP, HarmonyX, Photon/MyBox, referência SirW_CustomHints 1.7.2; carregado |
| Tablet Sorter 1.0.0 | `TabletSorter` | TabletSorter.dll | Core/IL2CPP, HarmonyX, UI/TMP, System.Text.Json; carregado |
| Notepad 1.0.1 | `ximaxis.supermarketsimulator.notepad` | Notepad/Notepad.dll | Core/IL2CPP, interop **1.5.3** por referência, TMP/IMGUI/InputSystem/Localization; carregado |
| Game Info 1.0.1 | `Tobey.BepInEx.GameInfo` | .tobey.bepinex.pack/Tobey.BepInEx.GameInfo.dll | Core/IL2CPP, HarmonyX; carregado |
| Timestamp 3.0.1 | `Tobey.BepInEx.Timestamp` | .tobey.bepinex.pack/Tobey.BepInEx.Timestamp.dll | Core/IL2CPP, GuerrillaNtp 3.1, HTTP; carregado |
| File Tree 2.0.0 | `Tobey.FileTree` | .tobey.bepinex.pack/File Tree/Tobey.FileTree.dll | Core/IL2CPP, ByteSize 2.1.2, HarmonyX; carregado |

SmarterRestockers herda `BepInEx.BaseUnityPlugin`; SmartPocketBoxes também usa a API Mono
antiga. SmartScanner lista seus GUIDs durante descoberta, mas isso não equivale a carregá-los.
Não se confirmou a razão exata da ausência de Loading; não foram removidos nem substituídos.
Há `BepInDependency` em SmarterRestockers cujo argumento não foi resolvido pelo Cecil atual,
pois depende de tipos do BepInEx 5 ausente no core; não inventar seu GUID/flags.

O README do Notepad recomenda be.790 e foi testado nesse carregador; a instalação real é
be.755. Sua referência Il2CppInterop 1.5.3 também difere da instalada 1.5.1. O log mostra
carregamento, sem provar que todas as suas funções funcionam.

## Configurações, atalhos e finalidade

| Mod | Configuração / tecla observada | Finalidade / possível contato com Smart Wholesale |
| --- | --- | --- |
| BepInExConfigManager | `com.sinai.BepInExConfigManager.cfg`: **F10**, Auto-save=false | Editor global de configs; evitar mesmo atalho |
| Box Spawner | `com.tomcyk91.boxspawner.cfg`: **Mouse3** | Cria caixas; spawn não pode ser reconhecido como compra |
| Customer Counter | `CustomerCounter.cfg`: habilitado, debug=false; sem tecla | Contagem na HUD; referência de fonte/canvas, risco de sobreposição |
| Local Market Loading Service | `LocalMarketLoadingService.cfg`: habilitado, distância 50; sem tecla própria encontrada | Move caixa comprada para veículo; postfix em Purchase, risco de ordem de patches |
| More Detailed Tablet Inventory | `MoreDetailedTabletInventory.cfg`: InventoryMetric=Products, CountProductsOnGroundWithStorage=true | Altera scanner; métricas incluem chão e caixas equivalentes, diferentes do requisito físico |
| No More Doors Revival | `NoMoreDoorsRevival.cfg`: habilitado; sem tecla encontrada | Remove portas; contato direto baixo |
| RicherCustomer | Sem `.cfg` correspondente encontrado | Altera comportamento econômico de clientes; não usar saldo como evento de compra |
| Scannable Local Market Products | `ScannableLocalMarketProducts.cfg`: compra por **F** | Permite scanner no mercado e invoca Purchase; conflito contextual com SmartScanner multiplayer F |
| SirW_CustomHints | `SirW_CustomHints.cfg`: DisablePermanentHints=false | Dicas; não exigir como dependência |
| Smarter Restockers | Sem `.cfg` correspondente encontrado | Reposição automática, potencial movimentação de estoque; funcionamento atual não comprovado |
| SmartPocketBoxes | Sem `.cfg` correspondente encontrado; metadados indicam KeyboardShortcut | Manipula/cria caixas vazias; defaults binários não tratados como configurações ativas |
| SmartScanner | `SmartScanner.cfg`: **Mouse2**, multiplayer **F**, só loja **LeftControl**, só armazém **LeftAlt** | Adiciona ao carrinho nativo, consulta estoque; observar fonte nativa |
| Tablet Sorter | `TabletSorter/categorized_items.json`; sem `.cfg` correspondente | Ordenação/categorias do tablet; não depender da ordem da UI para identificar produtos |
| Notepad | `ximaxis.supermarketsimulator.notepad.cfg`: **F1**, 20 linhas, ShowMini=true, UiScale=1, Auto | Lista independente sob relógio; referência de consulta de dados, não copiar editor/persistência |
| Game Info | Nenhum `.cfg` próprio encontrado | Log de versão; sem integração funcional necessária |
| Timestamp | `Tobey.BepInEx.Timestamp.cfg`: HTTP/NTP habilitados | Horário nos logs; rede deste mod existente não integra o projeto novo |
| File Tree | `Tobey.FileTree.cfg`: Enabled=true, whitelist BepInEx | Diagnóstico de arquivos; logs podem conter dados privados |

Não foi encontrado **F8** nos valores das configs enumeradas. Isso **não comprova que a tecla
está livre**: bindings do próprio jogo, hardcodes e mods não carregados não foram validados
em execução. Nenhuma tecla foi definida no plugin mínimo.

Configs adicionais sem DLL correspondente em plugins: `AutoToolSwitcher.cfg` (LeftAlt),
`DiscountHelper.cfg`, `MoreDetailedComputerInventory.cfg`. Classificar como possíveis resíduos,
não como mods ativos. Existem ainda BepInEx.cfg e BepInEx.SplashScreen.cfg.

## Referências técnicas prioritárias

**Customer Counter:** `CustomerCounterUi.Start()` contém referências a
`GameObject.Find("---UI---/Ingame Canvas/")`, `Transform.Find("Time BG")`, Instantiate,
`TextMeshProUGUI`, fonte procurada por nome `UptownBoy SDF` e filho `Icon`.
Atributos Harmony visam `CustomerManager.Start`, `Customer.GoToStore`,
`Customer.<ExitStore>d__170.MoveNext` (nome transformado no interop) e FinishedTheDay.
Há atualização de texto por AddCustomer/RemoveCustomer/ClearCustomers.
Confirma estratégia estática de clonagem e atualização pontual; não confirma hierarquia atual
em memória, ancoragem ou legibilidade em todas as resoluções. Licença não estabelecida;
apenas chamadas/atributos foram estudados, sem copiar sua implementação ou seu ícone.

**Notepad:** licença MIT no arquivo local. `Notepad.Game.Product(int)` consulta IDManager;
ProductName usa LocalizationManager.LocalizedProductName; BuildIcon parte de ProductIcon,
recorta textura/RenderTexture para IMGUI; StorageBoxes consulta RackManager.RackSlots,
filtra ID e soma RackSlotData.BoxCount, deduplicando slots. A nova HUD uGUI pode usar o Sprite
diretamente e dispensar conversão GPU/CPU. Não adotar sua lista independente/saves/editor.

**SmartScanner:** `Plugin.AddCart(ProductSO,int,int,string)` lê CartData e ItemQuantity.Products,
monta ItemQuantity, ajusta FirstItemCount e chama CartManager.AddCart. Isso demonstra contato
com o carrinho nativo e reforça integração sem referência obrigatória ao mod.
Não se avaliou toda a lógica interna nem se importou código.

**Scannable:** `PurchaseWholesaleHotkeyController.Update()` referencia CanBePurchased,
DisableDevice, Purchase e interação subsequente. O ponto central é Purchase, não a tecla.
**Loading Service:** `Patches.PostfixPurchase(PurchasableProduct)` aplica-se ao mesmo método e
pode mover a caixa; portanto PlayerObjectHolder após outros postfixes não é prova estável.

## Complementos da instalação

- Patcher `BepInExConfigManager.Il2Cpp.Patcher.dll` 1.0.0; patcher oculto
  `.tobey.bepinex.pack/BepInEx.SplashScreen/BepInEx.SplashScreen.Patcher.BepInEx6.dll` 3.0.0.
- `core/Tobey/UniverseLib.BIE.IL2CPP.Interop.dll`; log informa UniverseLib 1.6.2.
- `BepInEx/ConfigurationManager/ConfigurationManager.dll` e BepInEx.KeyboardShortcut.dll,
  README/LICENSE: componentes adicionais, não uma segunda linha Loading comprovada.
- BepInEx 6 core fornece ConfigFile/ConfigEntry, mas KeyboardShortcut observado está em DLL
  separada da pasta ConfigurationManager; não impor essa DLL como dependência nova.

Nenhum mod, configuração ou recurso de terceiros foi modificado, atualizado ou redistribuído.
