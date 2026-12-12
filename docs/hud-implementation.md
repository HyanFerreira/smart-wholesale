# HUD — implementação e aceitação

Smart Wholesale 0.4.2: seis linhas, CTRL + Scroll e correção do holder inativo.
Implementação da Fase 05.12 preservada na finalização exclusiva de versão/documentação.
Build isolado, ainda não instalado; ver [relatório da intervenção](phase-05.12-hud-lifecycle-report.md)
e [metadados e artefato final 0.4.2](phase-05.12-versioning-0.4.2.md).

Fase 04: coluna de estoque físico ativada após confirmação real de tomate 7/8.
Preservados painel de 374 unidades, margens, sprites, fontes e comportamento aprovado.
Ver [relatório](phase-04-report.md) e [protocolo](warehouse-inventory-investigation.md).

Base 0.1.0 validada em jogo pelo usuário: leitura do carrinho, adição/remoção de quantidades,
ícones, nomes localizados e conceito visual. Correção 0.1.1 restrita a posição/visibilidade;
novos cenários pendentes no [relatório do ajuste](adjustment-0.1.1.md).

## Dados e unidades

CartReader usa `NoktaSingletonPunCallbacks<CartManager>.Instance.CartData.ProductInCarts`.
Percorre todos os registros e todos os pares `ItemQuantity.Products`; agrega contagens positivas
por ID em acumulador long e ordena ID crescente. Não usa FirstItemID/FirstItemCount e não lê
Furniture/Buckets/FloorBoxes. Ordem de enumeração de dicionários não é contrato de inclusão.

Dois CartSnapshot são projeções temporárias para comparação/atualização; são limpos e relidos
a cada 350 ms. Nenhum método/setter de mutação de jogo é usado. Uma leitura incompleta/nula
é indisponível; falha oculta a HUD, sem modificar a fonte ou fabricar zero.

Soma comparada ao `MarketShoppingCart.GetAllProductBoxCountInCart()`. Havendo divergência,
total e quantidades viram `—`, com aviso no log. Não há divisão por nominal ou peso.
A concordância é guarda de consistência, **não validação universal de cada categoria**.
Produtos comuns, ponderados/bakery e valores da UI nativa precisam ser conferidos pelo usuário.

Estoque/capacidade: `(atual/capacidade)` por identidades físicas e capacidade nativa, sem
ProductCount ou conversões. Coluna existente alinhada à direita, fonte 19 e largura 78.
Texto e cor mudam apenas se o par/disponibilidade mudar: verde #89D6A2 quando positivo,
laranja #FF9167 quando zero, neutro alpha 0.45 para `—`. Sem novas linhas/controles.
WarehouseReader amostra a cada 2 s, mesmo com carrinho inalterado ou HUD oculta; Diagnostics
controla somente detalhes do log. Bakery/frozen e amostras inconsistentes ficam `—`.

## Recursos e idioma

ProductSO via IDManager.ProductSO(id), ProductIcon direto em Image.sprite e nome via
LocalizationManager.LocalizedProductName(id). Locale observado em SelectedLocale.Identifier.Code
para título português/inglês. Nome bruto nativo é fallback temporário; sem produto/nome, usa
"Produto #ID"/"Product #ID", nunca nomes fixos de catálogo. Sem sprite, a área do ícone fica vazia.
Falha individual de recurso não mistura dados da linha anterior e tenta novamente a cada 2 s;
fallback só é considerado pronto quando a localização estiver disponível.

Fonte emprestada `UptownBoy SDF`, fallback TMP_Settings.defaultFontAsset. Ícone de carrinho:
sprites nativos `icon_shopping_52`/`icon_shopping_26`, nomes confirmados em resources.assets.
Não há emojis, exportação de assets ou conversão de sprites para texturas CPU.
Somente a pequena textura de cantos arredondados do próprio painel é gerada e descartada.

## Visual e rolagem

Canvas ScreenSpaceOverlay próprio, ordem 10; nenhum filho ou configuração de outro mod é
alterado. Painel ancorado **no topo esquerdo**, anchorMin/anchorMax/pivot `(0,1)` e
anchoredPosition `(18,-18)`: margens esquerda/superior iguais. Largura 374 na referência
1920×1080. Não é filho do relógio/Time BG/Customer Counter.
Posicionamento efetivo com todos os mods ainda precisa de inspeção visual.

Fundo #303238 com alpha 0.90, texto branco, divisor #55575C, cantos arredondados. Ícone e
nome à esquerda; caixas e métrica à direita. Linhas de 44 unidades, nomes com ellipsis;
no máximo seis produtos e orçamento responsivo de 55% da tela; escala adaptada à resolução e configuração.
Linhas existentes são reutilizadas, textos atualizados quando mudam e posições/tamanhos
só recebem valores diferentes. Não há reconstrução de objetos por tick.

Lista longa reutiliza viewport RectMask2D/ScrollRect e indicador lateral. **CTRL + Scroll**
move uma linha por amostra não nula da roda (baixo avança, cima retorna), independentemente
da magnitude do delta, sem retorno circular. **Shift + ToggleKey** continua disponível como
atalho legado de avanço por página, agora limitado ao fim. Offset é limitado novamente após
alterações de contagem ou viewport; não altera a ordem nem os dados dos produtos.
Rodapé sempre reservado: intervalo `1–6 / 12` à esquerda; olho, ToggleKey e `↑↓ CTRL + Scroll`
à direita. Olho é um sprite pequeno gerado uma vez por HUD e descartado com ela, sem depender
de glifo de emoji. Sprites dos produtos e cabeçalho permanecem nativos.
Rolagem exige HUD elegível, CTRL e contexto nativo livre, rechecado no instante da entrada;
qualquer objeto selecionado no EventSystem existente bloqueia a rolagem, inclusive campos.
Não há GraphicRaycaster, EventSystem novo, botões, editor ou foco de teclado próprio.
Não consome/reset a entrada global nem modifica handlers nativos.

## Visibilidade e ciclo de vida

- Vazio: oculta. Com produtos: exibe se a preferência manual permitir.
- ToggleKey sem Shift: alterna preferência em memória, sem mexer no carrinho.
- Reexibir força leitura antes de mostrar. Alterações não desfazem ocultação manual.
- ShowByDefault é aplicado ao iniciar o plugin; a escolha manual dura até seu descarregamento.
- Gate a cada 100 ms: app com foco, player local ativo, sem Pause/InGameMenu/EscapeMenu,
  Time.timeScale positivo e cursor travado. Preserva a ocultação da roda de ferramentas
  observada pelo usuário na 0.1.0.
- Além desse gate, a regra consolidada exige mão livre e ausência de UI conflitante.
  Item carregado exige `LocalPlayer.PlayerObjectHolder.CurrentObject != null` e
  `CurrentObject.activeInHierarchy`; holder ausente
  oculta por segurança. Não usa PlayerInteraction.Holding (estado de input prolongado).
- UI conflitante: ScannerInteraction.Enable, ScannerDevice.isOpened, TabletDevice.m_IsOpen,
  janela nativa do carrinho ativa na hierarquia, ComputerInteraction.CurrentComputer.OpenPC
  ou WeaponWheelController.IsOpen. APIs inspecionadas nos metadados reais; sem nomes de mods
  ou buscas de canvas/hierarquia. O holder é do player local, não de outro jogador.
- Ao sair de um contexto bloqueado, força nova leitura antes de reaparecer; F8 manual
  continua soberano. O carrinho continua sendo lido no intervalo normal mesmo com a HUD oculta.
- O jogo pode guardar a sacola em CurrentObject ao desativar seu GameObject na saída da
  ferramenta. Essa referência inativa não bloqueia mais a HUD. Nenhum estado de entrega é
  alterado ou evento nativo substituído. Fechar apenas a boca da sacola enquanto ela continua
  ativa na mão mantém a ocultação de item carregado; a saída da ferramenta é uma transição distinta.
- Mudança de scene handle, player ou ponteiro de CartData destrói os objetos próprios e zera
  buffers; não preserva wrappers de catálogo/carrinho entre sessões. Sem player, descarta HUD.
- Erro de leitura/render: oculta, descarta wrapper e tenta reconstruir após 2 s; logs limitados
  a um aviso a cada 30 s. Unload/OnDestroy destrói recursos próprios, nunca fontes/sprites nativos.

Cursor travado continua como fallback conservador. A semântica dos novos estados durante
scanner/tablet, veículos e multiplayer precisa de teste real. Overlays que mantêm cursor
travado e não expõem um dos estados cobertos podem exigir um gate nativo adicional específico;
não se declara detecção universal de todas as interfaces do jogo/mods.

## Configurações e tecla

`BepInEx/config/smartwholesale.plugin.cfg`, seção HUD:

| Chave | Padrão | Efeito |
| --- | --- | --- |
| ShowByDefault | true | Preferência inicial, não reexibe contra escolha manual |
| ToggleKey | F8 | Alterna HUD; com Shift avança página (legado) |
| Scale | 1.0 | Faixa 0.65–1.5 |

F8 não apareceu em bindings `<Keyboard>` de global-metadata.dat/resources.assets nem configs
dos mods examinados. KeyCode.F8=289 confirmado em metadados. Em runtime, ValidateKey consulta
effectivePath nos bindings nativos e desabilita atalho conflitante com aviso. Alterar ToggleKey
dispara nova checagem; None desativa tecla. Não se afirma ausência de todo possível hardcode de mod.

Nenhuma biblioteca externa de atalhos; configurações próprias Bind<KeyCode>.
O modo "sem SmartScanner" é estruturalmente independente, mas precisa de teste funcional;
mods de terceiros não foram desativados/removidos para simular esse cenário.

## Testes executados

50 verificações puras (console net8 usando os próprios arquivos de regras, sem mocks de Unity):
agregação multirregistro, IDs separados, quantidades não positivas, overflow Int32, ordenação
estável, remoção/alteração, limpeza, gates, ocultação manual, limites de resolução/escala,
altura variável, fallback com localização pendente e produto ausente; regressões de item
carregado/soltar, painel bloqueante, ocultação manual após transições e 64 combinações
independentes dos seis pré-requisitos de visibilidade. Resoluções matemáticas:
1280×720, 1920×1080, 2560×1080, 3840×2160; escala 0.65/1/1.5. Isso não é screenshot test.
Inclui também candidatos de diagnóstico de armazém: vazio atribuído, caixas físicas, slots
duplicados, UIDs/ponteiros repetidos ou conflitantes, caixas sem etiqueta, mudança de atribuição,
capacidade agregada, excesso não limitado e leituras nulas/inconsistentes. Esses testes usam
dados sintéticos; não comprovam a métrica nativa em execução. Incluem fixture dos sete UIDs
reais do tomate (36–42), 4/4+3/4, com conteúdo 291 ignorado pelo contador, repetida com outro ID.
Incluem publicação por motivo, cache com carrinho inalterado, remoção/reintrodução antes
da próxima amostra e limpeza de falha/save. Integração de save e holders remotos requer jogo.

Test-Plugin.ps1 verifica IL: getters/consultas permitidas, família de singleton efetiva,
nenhuma chamada Harmony ou BepInDependency. O teste detectou uso incorreto de
NoktaSingleton<CartManager>, que foi corrigido para NoktaSingletonPunCallbacks antes de instalar.
Não garante ausência universal de todos os efeitos internos de um getter nativo.

## Aceitação com participação do usuário

Esta tabela foi preparada na 0.1.0. O usuário confirmou desde então leitura, atualização ao
adicionar/remover, nomes, ícones e conceito visual. Cenários restantes e os novos gates da
0.1.1 seguem **pendentes**, conforme o relatório do ajuste.
Não executar compras ou mover estoque por automação para preencher a tabela.

| Cenário | Verificação pelo usuário |
| --- | --- |
| Carrinho vazio/limpo | HUD ausente |
| Adicionar produto, adicionar novamente | Uma linha; caixas incrementam, total confere com UI nativa |
| Produto diferente / mesmo nome com outro ID | Linhas independentes |
| Remover caixa / produto inteiro | Quantidade atualiza / linha desaparece |
| Scanner nativo / SmartScanner | Ambos atualizam até 350 ms sem alteração do scanner |
| Sem SmartScanner / sem Notepad / sem Loading Service | Requer ambiente de teste autorizado; não desativados nesta fase |
| Idioma português/inglês | Nome original localizado e título correto; sem fallback permanente |
| F8, lista alterada enquanto oculta, F8 | Reexibe dados atuais; lista nativa intacta |
| Lista longa, CTRL + Scroll | Até seis linhas, duas direções e limites, sem alterar o carrinho |
| Sacola, repetição, F8 e outros menus | Retorna após sair da ferramenta somente se preferência/contexto permitirem |
| Escala/resolução | Legível, colunas alinhadas, sem recorte indevido |
| Pausa/menus/computador/carregamento | HUD ausente; retorna apenas no contexto permitido |
| Outro save/retorno ao menu | Sem linhas antigas/duplicação |
| Customer Counter/Notepad ativos | Sem sobreposição relevante à esquerda |
| Loading Service ativo | HUD não interfere; compra não reduz automaticamente |

Carregamento do plugin foi confirmado por log; ferramenta visual Windows indisponível.
Não se aprovou aparência, leitura real do carrinho ou unidade por categoria apenas com build.
