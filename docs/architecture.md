# Arquitetura — 0.4.0 (validação em jogo pendente)

## Fase 05.6 — compensação física limitada

WholesaleSyncHooks → WholesaleSyncRuntime → WholesaleSyncCore correlacionam uma compra
física offline, com baseline no Interact externo antes de HoldingInteract. Gate interno,
Spend/Apply/MoneyTransition, débito em Progression.Money, Box/ProductID/UID e fechamento
normal são cumulativos. O retorno void de Purchase sozinho não autoriza reduzir.

O componente WholesaleSyncBehaviour despacha no frame posterior. WholesaleSyncNative
relê todas as categorias do carrinho e contém a única chamada de mutação: ReduceCart com
o ItemQuantity nativo existente e PRODUCT. O núcleo exige pós-estado exato, reserva UID
antes da chamada, mantém resultado incerto sem retry e bloqueia alterações externas.
Snapshots são observações transitórias, nunca outra lista ou fonte da HUD. Deltas próprios
verificados permitem revalidar duas caixas pendentes sem colapsar UIDs distintas.

Fingerprint de jogo/interop, assinaturas exatas e inventário de patches limitam suporte.
Falha desliga/bloqueia sincronização sem afetar a HUD. Não há dependência do Observer nem
de Loading Service, adaptação de delivery ou autoridade multiplayer presumida.
O saldo é lido de campos em memória; nenhum arquivo de save é aberto.

CartReader/HudBehaviour/ShoppingHud/WarehouseReader e regras visuais da0.3.0 não mudaram.
Detalhes e limitações: [relatório05.6](phase-05.6-implementation-report.md).

## Fase 04 — projeção física somente de leitura

Base de carrinho e visibilidade 0.1.1 aprovada pelo usuário, preservada. HudLayout centraliza
a largura lógica 374 e as colunas derivadas; ShoppingHud mantém fontes, recursos e margens.

`WarehouseReader` amostra racks na thread Unity com intervalo mínimo de 2 s, mesmo sem
mudança no carrinho. `WarehouseAudit` verifica identidades/atribuições/contagens e capacidade.
`WarehouseStock` é um valor imutável; `WarehouseStockCache` publica apenas pares consistentes
para IDs do carrinho. Retain remove IDs ausentes antes do gate de polling; Clear descarta
dados na falha global ou troca de sessão. Falha por produto publica indisponibilidade só nele.
Identidades nativas são usadas dentro da amostra, sem reter wrappers entre saves.
Getters opcionais de conteúdo/localização/tupla não participam dessa leitura.

`Diagnostics.Warehouse` controla detalhes do log, sem desligar o cálculo. Avisos de
inconsistência continuam por mudança. A UI atualiza apenas texto/cor de estoque alterados.
O usuário confirmou tomate 7/8; a mesma regra é aplicada genericamente a caixas comuns ou
ponderadas consistentes. Bakery/freezer especial ainda retorna `—`. Consistência estrutural
não é validação física de todas as categorias. Ver [entrega](phase-04-report.md).

## Registro da implementação na Fase 02

## Implementação base (Fase 02)

A proposta da fundação abaixo foi concretizada sem implementar mutações/compras:

| Arquivo | Responsabilidade |
| --- | --- |
| Plugin.cs | Metadados 0.1.0, três configs nativas, AddComponent/Unload |
| HudBehaviour.cs | Thread Unity, gate de gameplay 100 ms, polling 350 ms, descarte de sessão e recuperação de falhas |
| CartReader.cs | Somente leitura, **NoktaSingletonPunCallbacks<CartManager>**, todos os pares Products e total nativo |
| CartSnapshot.cs | Projeção reutilizável por ID, long para somas, ordenação estável e comparação |
| ShoppingHud.cs | Canvas próprio passivo, TMP/sprites nativos, linhas reutilizáveis, ScrollRect e recursos próprios descartáveis |
| HudLayout.cs / HudVisibility.cs / ProductLabel.cs | Regras puras de layout, visibilidade e fallback localizado verificadas por testes |
| CompilerAttributes.cs | Atributos de compilador locais para contornar tipos Nullable* incompletos nos wrappers Unity instalados |

Dois buffers transitórios de snapshot não constituem lista paralela: são limpos e relidos da
fonte nativa. Nenhum estado é escrito em CartData, saves ou arquivos de lista.
Não há Harmony, hooks de compra, consultas de outros GUIDs ou configuração de terceiros.
Coluna de estoque mantém `—` até comprovar a semântica física em execução.
O canvas não recebe GraphicRaycaster/EventSystem; CTRL + Scroll move somente o offset visual,
com gates de contexto e seleção da UI nativa. Shift+atalho permanece como avanço de página.
Não consome a entrada global da roda nem captura cliques.
Veja [implementação](hud-implementation.md) e [relatório](phase-02-report.md).

## Registro histórico da decisão 0.0.1

## Decisão de fundação

Um projeto C# 10, biblioteca net6.0 x64, BepInEx 6 IL2CPP, versão 0.0.1.
SDK 8.0.428 fixado para compilar; referências locais parametrizadas e Private=false.
O plugin herda `BepInEx.Unity.IL2CPP.BasePlugin`; `Load()` registra um log.
GUID adotado para esta fundação: `smartwholesale.plugin`. Não foi observada colisão entre os
GUIDs instalados. Não há BepInDependency nem necessidade de SmartScanner/Notepad/CustomHints.

Na fundação essa era a única implementação. Os nomes de módulos abaixo eram propostas do projeto,
**não nomes descobertos no jogo nem classes já criadas**.

## Organização futura proporcional

| Responsabilidade | Organização proposta | Evidência / limite |
| --- | --- | --- |
| Inicialização, config, log | Plugin.cs existente, ampliar quando necessário | BasePlugin.Log/Config; manter falhas isoladas |
| Carrinho | CartAccess.cs futuro | CartManager/CartData; leitura e mutações nativas validadas, sem lista persistente própria |
| Produtos e armazém | GameData.cs futuro | IDManager/LocalizationManager/RackManager/InventoryManager; caches derivados por sessão/idioma |
| Compra presencial | WholesalePurchaseHooks.cs futuro | PurchasableProduct é candidato; não implementar antes da confirmação real da transação |
| HUD | ShoppingHud.cs futuro | uGUI/TMP, linhas reutilizadas, sprites nativos |
| Ciclo de vida | Começar no Plugin/HUD | Criar responsável separado somente se complexidade justificar |

Sem DI container, banco, API externa, interfaces por classe ou Clean Architecture.
Adicionar Harmony/Il2CppInterop/Unity/game como referências apenas na fase que precisar delas;
não distribuir cópias das DLLs. O plugin mínimo nem sequer referencia Assembly-CSharp.

Fluxo futuro: mutação nativa validada → invalidação de projeção transitória → leitura do
carrinho → atualização de linhas. A projeção descartável para renderizar não é fonte de verdade.
Não armazenar quantidade autoritativa em UI, arquivo ou cache entre sessões.

## Comparação de HUD

| Critério | Clonar componentes nativos | Painel próprio uGUI/TMP com recursos nativos |
| --- | --- | --- |
| Fidelidade | Boa inicialmente, copiando background/fontes | Boa usando fonte, Sprite e paleta aprovada |
| Simplicidade | Clonar Time BG parece simples para um contador | Mais controle sobre colunas/scroll em lista variável |
| Manutenção | Caminho de cena, filhos, scripts e alterações do jogo podem quebrar | Layout do plugin estável; poucos recursos nativos a resolver |
| Compatibilidade | Risco de herdar comportamento/scripts e competir com clones | Objetos próprios, sem reparentear/alterar UI alheia |
| Evidência | CustomerCounter usa Time BG e UptownBoy SDF | Componentes UI/TMP e ProductIcon existem; layout ainda não validado |

**Recomendação:** painel próprio, filho de um canvas apropriado após validação, ou canvas próprio
se o nativo não oferecer ciclo de vida seguro. Reutilizar fonte/sprites sem copiar hierarquia
completa do relógio. Layout aprovado permanece obrigatório. A decisão sobre canvas e ordem
de renderização fica condicionada à inspeção da hierarquia viva, não a caminhos presumidos.

Proposta futura: âncoras à esquerda, escalonamento compatível com CanvasScaler,
largura compacta, teto de altura baseado na área útil, viewport/ScrollRect discreto;
Image.sprite para produtos, TMP para nomes/quantidades. Não inserir GraphicRaycaster/elementos
que interceptem cliques em toda a tela; validar interação de rolagem e contextos de input.
Não alterar filhos de outros mods. Identificar espaço sob os elementos superiores com
Notepad/Customer Counter ativos, preservando o extremo esquerdo.

## Ciclo de vida, confiabilidade e desempenho

Resolver referências na entrada de sessão e descartar ao sair/trocar save. Invalidar nomes
ao mudar idioma; o mesmo ID pode permanecer e o texto mudar. Destruir apenas objetos próprios,
remover apenas callbacks/patches próprios e impedir duplicação ao recarregar cena.
Nenhuma dessas operações está no plugin mínimo.

Preferir callbacks confiáveis; os callbacks do scanner não cobrem automaticamente todo o
carrinho. Se necessários, hooks pequenos só marcam dirty; consolidar uma atualização por
mudança lógica. Fallback de polling limitado somente após demonstrar falta de eventos e
medir custo; evitar varredura global por frame, reflexão recorrente e conversão de texturas.

Falha de leitura: ocultar/indicar indisponibilidade, log com limitação de repetição; não apresentar
zero como dado confirmado. Falha na compra: desativar desconto automático, preservar jogo.
Ausência de recibo inequívoco bloqueia sincronização; não adotar heurística silenciosa.

Config futura via BasePlugin.Config.Bind; português/inglês para título e configuração.
Não definir F8 até testar conflitos. Não tornar ConfigurationManager/KeyboardShortcut externos
obrigatórios. Não capturar teclas em menus ou campos de texto sem regra validada.

## Estratégia de validação posterior

Primeiro autorizar instalação/execução do plugin mínimo, verificando somente o log.
Depois observação de carrinho e ciclo de vida sem mutações; só então HUD 0.1.0.
Antes de uma futura sincronização de compras, provar sucesso/fracasso e autoridade de rede com os cenários do
mapa de integração. Testes unitários terão valor para regra pura de redução/agrupamento,
quando essa lógica existir; não criar testes de classes fictícias nesta fase.
