# Investigação — Local Market Loading Service 1.1.0

Fase 02, 2026-12-11. Estudo estático da DLL instalada, sem modificá-la, copiar implementação
para Smart Wholesale ou executar compras. Evidências locais ignoradas pelo Git:
`artifacts/phase02/loading-{plugin,patches,helper,config}.cs` e chamadas/metadados da Fase 01.
Os arquivos decompilados não são distribuídos nem tratados como fonte licenciada do projeto.

## Identificação e permissões

DLL `BepInEx/plugins/LocalMarketLoadingService.dll`, GUID `LocalMarketLoadingService`,
classe `LocalMarketLoadingService.Plugin : BepInEx.Unity.IL2CPP.BasePlugin`, versão 1.1.0.
SHA-256 `72823A8DB2F58868F9C70A652EDDA36A0E583DEEBC30D54FEAA559DF7525D248`.
Página [Nexus 1189](https://www.nexusmods.com/supermarketsimulator/mods/1189?tab=description)
consultada: nome/versão correspondem; descreve carregamento de caixas e tecla opcional.
As permissões exigem autorização para modificação/uso de assets e proíbem reupload.
Nenhum código, asset ou DLL foi incorporado. Não há dependência do mod na nova HUD.

## Inicialização e configuração — confirmado estaticamente

`Plugin.Load()` chama Init; este registra instância/logger/config, chama Configuration.Init,
registra Notifications no IL2CPP, detecta `LocalMarketExpressDelivery` e aplica Harmony em Patches
com identificador `LocalMarketLoadingService`. Metadados BepInDependency: soft dependency flags 2.

Config instalada e defaults efetivos encontrados:

| Seção/chave | Valor local / padrão | Semântica |
| --- | --- | --- |
| Settings / 1 - ModToggle | true / true | Ativa serviço; descrição avisa possível reinício |
| Settings / 2 - EnableDebugLogs | false / false | Logs condicionais, inclusive erros de helpers |
| Settings / 3 - MaxVehicleDistance | 50 / 50 | Float, faixa aceita 15–1000 |

Não foi encontrado binding, ConfigEntry de tecla, Update de teclado ou patch para toggle
na DLL instalada. A página anuncia um atalho opcional, mas **essa capacidade não foi localizada
nesta versão instalada**. Não deduzir uma tecla pela documentação pública. ConfigManager pode
editar ModToggle, o que não equivale a um atalho dedicado do serviço.
Nenhuma configuração foi alterada para investigar.

## Patches e fluxo — confirmado estaticamente, não observado em compra

| Patch | Tipo | Efeito identificado |
| --- | --- | --- |
| `Patches.PostfixWarningCanvasStart(WarningCanvas)` → `WarningCanvas.Start` | Postfix | Adiciona/obtém componente Notifications |
| `Patches.PostfixPurchase(PurchasableProduct)` → `PurchasableProduct.Purchase` | Postfix | Testa toggle/dependência e marca flag de interação |
| `Patches.Postfix(PlayerInteraction)` → `PlayerInteraction.Interact` | Postfix | Consome flag, busca veículo e tenta acomodar caixa |

Não há HarmonyPriority, HarmonyBefore ou HarmonyAfter nos métodos inspecionados; usam
ordenação padrão. Isso não prova a ordem entre patches de outros mods.

PostfixPurchase retorna sem marcar uma nova compra se ModToggle=false, ou se ExpressDelivery
foi detectado e seu toggle está ativo. O método Helper.IsExpressDeliveryEnabled referencia
**LocalMarketExpressDelivery.Configuration.ModToggle**: confirmado pelo operando IL, pois o
C# decompilado encurta dois tipos homônimos para Configuration e pode parecer ambíguo.
Fora desses impedimentos, apenas testa se PlayerObjectHolder.CurrentObject existe e marca
`Helper.successfullInterationFlag`. Não recebe recibo, quantidade, UID ou resultado booleano;
não usa PurchasableProduct.__instance para confirmar produto/caixa nesse método.

O postfix de Interact verifica toggle e flag. Limpa a flag **antes** de procurar veículo.
Se não encontra, mostra aviso e não move caixa. Se encontra, chama PlaceBoxInPlacementArea.
Quando desativado, esse postfix não executa a movimentação; uma flag previamente marcada
pode permanecer até nova interação habilitada (possibilidade inferida, não teste realizado).

## Veículo e caixa

`Helper.GetNearestVehicle()` consulta VehicleManager.m_Vehicles e PlayerController.
Ignora veículos nulos e escolhe o mais próximo dentro de MaxVehicleDistance, incluindo limite.
A distância efetivamente calculada é **posição do jogador → transform do veículo**, não uma
medida explícita da loja até a carroceria. Usa VehicleRestockAreaController.m_PlacementArea
do veículo selecionado. Lista vazia, nenhum veículo no raio ou componentes ausentes são
condições de falha; exceções são capturadas pelos patches e podem não aparecer com debug=false.

`Helper.PlaceBoxInPlacementArea(IPlacementArea)` consulta **BoxInteraction.m_Box**, procura
SortableBox e verifica `placementArea.CanBeAdded`. Se cheio, emite aviso e não move.
Se aceito: DropBox, limpeza de PlayerObjectHolder.m_CurrentObject, AddBox, Sort e notificação.
Trata a caixa atualmente na interação; não confirma que ela corresponde ao produto da
invocação anterior de Purchase por identificador estável.

Esse é o fluxo local identificado por IL/chamadas, sem reconstruir sua implementação no projeto.
O Smart Wholesale não chama esses helpers nem observa sua flag.

## Relação com confirmação de compra

**Confirmado:** dois postfixes separados; existência dos métodos nativos Purchase,
CanBePurchased, PlayerPurchaser.Spend/ApplyTransaction/RequestPurhcase_RPC e callbacks do inventário.
ScannableLocalMarketProducts chama CanBePurchased antes de Purchase e faz interação subsequente.

**Inferido:** o serviço foi escrito para aproveitar a caixa segurada após comprar e a interação
seguinte. A ordem nativa validação/cobrança/criação de caixa não está no wrapper interop.
Um postfix garante posição após a invocação alvo na cadeia Harmony; não garante sucesso ou
execução do original quando outros prefixes podem pular o método.

**Não identificado:** recibo universal, quantidade exata confirmada, autoridade host/cliente,
ordem real observada de callbacks/RPC/patches ou correlação única entre transação e caixa.
Comprar com veículo distante ou carroceria cheia pode ser válido mesmo sem carregamento.
Uma caixa já segurada pode existir por outro motivo. Portanto, movimentação não é condição
necessária nem suficiente para reconhecer toda compra.

**Decisão 0.1.0:** nenhuma redução automática, nenhuma instrumentação de Purchase/Spend,
nenhuma dependência do serviço. O usuário remove manualmente pelo scanner.
Essa limitação não bloqueia a HUD.

## Roteiro controlado — todos pendentes

Executar com o usuário, sem automação de compras/estoque; observar produto, quantidade e
sequência de ações/logs. O projeto atual não adiciona patches de diagnóstico de transação.

| Cenário | Observar / comparar |
| --- | --- |
| Produto no carrinho, compra válida pelo usuário | Quantidade e caixa adquirida; HUD conserva carrinho até remoção manual |
| Produto ausente, compra válida | HUD não adiciona produto por causa da compra |
| Serviço ativo, caminhonete próxima | Caixa efetivamente acomodada e alterações de interação |
| Caminhonete distante | Compra pode ocorrer sem transporte; não classificar como falha financeira |
| Carroceria cheia | Caixa permanece sem acomodação; não usar transporte como recibo |
| Scannable ativo | Caminho CanBePurchased/Purchase/Interact, sem desconto duplicado |
| Saldo insuficiente/cancelamento | Ausência de alteração pela HUD; distinguir rejeição de transação |
| Serviço desativado | Requer autorização para mudar config, registrar/restaurar valor original; não executado |

Não foram feitos gastos, mudanças de estoque, deslocamento de caixas ou alterações de config
para este estudo. Os resultados acima são análise estática, não testes aprovados em execução.
