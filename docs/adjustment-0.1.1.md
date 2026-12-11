# Ajuste 0.1.1 — topo esquerdo e visibilidade contextual

Especificação: pedido de ajuste 0.1.1 fornecido pelo usuário. A 0.1.0 teve leitura do carrinho,
quantidades, nomes, ícones e conceito visual validados pelo usuário. Preservar essas funções.

## Diagnóstico e plano

O painel estava ancorado/pivotado em (0, 0.5), com offset (18, 0). Passará a (0, 1),
com offset (18, -18), mantendo largura, escala, altura máxima e rolagem.

O gate anterior dependia de foco, player local, pausa/menu, tempo e cursor travado.
Isso já ocultava a roda de ferramentas no teste do usuário, mas não cobria item carregado
nem interfaces que mantêm cursor travado. Adicionar estados nativos, sem detectar mods.

- [x] Inspecionar assinaturas na instalação real: holder do player, scanner/tablet, janela
  do carrinho, computador e roda de ferramentas.
- [x] Criar regressões para regra consolidada de visibilidade; verificar falha antes da correção.
- [x] Aplicar âncora/pivô no topo esquerdo e gate contextual a cada 100 ms.
- [x] Compilar Debug/Release, executar testes e contrato estático somente leitura.
- [x] Revisar, documentar evidências/pendências e preparar DLL para validação do usuário.

Sem estoque/capacidade, sincronização, mutação de carrinho ou dependência de outro mod.
Não executar interações, iniciar/fechar o jogo, fazer commits ou push.

## Regra implementada

`ShouldShow = userVisible && gameplay && hasCartItems && readSucceeded && !hasBlockingUi && !isHoldingItem`.
O gate nativo é lido a cada 100 ms. Bloqueio oculta sem aguardar polling do carrinho.
Ao voltar ao contexto livre, nova leitura é forçada antes de reexibir. F8 oculto manualmente
não é revertido por soltar caixa/fechar painel. As rotinas de CartReader, agrupamento, unidades,
sprites e nomes não foram alteradas; polling de 350 ms continua mesmo quando a UI está oculta.

## APIs inspecionadas e utilizadas

Assembly `BepInEx/interop/Assembly-CSharp.dll`, namespace global salvo indicação:

| Estado | Leitura usada | Evidência / limite |
| --- | --- | --- |
| Mão ocupada | `PlayerInstance.PlayerObjectHolder : PlayerObjectHolder` → `CurrentObject : GameObject` | Assinaturas confirmadas; usa player local, holder nulo bloqueia. Observar pegar/soltar em jogo |
| Scanner ativo | `PlayerInstance.ScannerInteraction.Enable : bool` | Assinatura confirmada, comportamento específico pendente |
| Tela do scanner | `PlayerInteraction.ScannerDevice.isOpened : bool` | Assinatura confirmada, complementar ao estado da interação |
| Tablet | `NoktaSingleton<TabletDevice>.Instance.m_IsOpen : bool` | Estado nativo exposto pelo interop; sem busca de objetos por nome |
| Carrinho | `MarketShoppingCart.m_CartWindow.activeInHierarchy` | Janela nativa realmente ativa na hierarquia, não apenas GameObject existente |
| Computador | `PlayerInstance.ComputerInteraction.CurrentComputer.OpenPC : bool` | CurrentComputer é `__Project__.Scripts.Computer.Computer`; getter sem mutação |
| Roda de ferramentas | `NoktaSingleton<__Project__.Scripts.UI.WeaponWheelController>.Instance.IsOpen : bool` | Estado explícito adicional; gate anterior de cursor preservado |
| Pausa/menu/foco | `Pause`, `InGameMenu`, `IsPauseMenuOpened`, foco, timeScale e cursor | Mesmos gates da 0.1.0, já ocultavam roda no teste do usuário |

Não usar `PlayerInteraction.Holding` como evidência de objeto carregado: o tipo também expõe
tempo/porcentagem de input segurado, sem garantir caixa na mão. Não há referência a DLL/GUID
de SmartScanner, Notepad ou Loading Service. Não foram introduzidos patches, reflexão ou
varreduras de cena/canvas. Wrappers nativos são obtidos no gate e não guardados entre saves.

## Verificações

- Regressão de mão ocupada observada falhando (`Expected False, got True`) antes da correção.
- **17 testes aprovados**, incluindo 64 combinações independentes de visibilidade e os testes
  anteriores de carrinho, localização e dimensionamento.
- **Debug e Release: zero avisos e erros.**
- Contrato Cecil aprovado: chamadas de jogo somente leitura, famílias singleton corretas,
  sem Harmony nem dependências obrigatórias de outros mods.
- Revisão independente: nenhum bug/regressão concreto encontrado na alteração.

## Instalação para validação manual

Jogo confirmado fechado antes/depois. Instalada somente
`BepInEx/plugins/SmartWholesale/SmartWholesale.dll`, versão 0.1.1, **25.600 bytes**.
SHA-256 origem/destino: `BE93673B653245B85405C05A784431621FC9CAD14E62C083913B56B60263634C`.
Backup único da 0.1.0 em
`artifacts/phase011/SmartWholesale-before-0.1.1-20261211T214526Z-784deeb68e404aafb3e4c515ce075b6f.dll`.
Os outros **578 arquivos** da instalação mantiveram hash, tamanho e modificação.
Nenhuma configuração foi alterada e o jogo não foi iniciado. Sem commits/push.

## Evidência em execução e roteiro

**Confirmado pelo usuário na 0.1.0:** carrinho, quantidades, adicionar/remover, ícones, nomes,
conceito visual e ocultação ao abrir roda de ferramentas. Centralização inadequada e conflito
ao carregar caixa/abrir painéis também foram confirmados pelo usuário.

**Confirmado por código/build/testes na 0.1.1:** posição declarada top-left, APIs reais,
regra consolidada, retorno condicionado ao F8, compilação e manutenção dos testes de dados.
**Inferido até teste em jogo:** os novos estados nativos cobrem os contextos pretendidos.

| Aceitação 0.1.1 | Estado |
| --- | --- |
| Gameplay normal com itens / vazio | Regras puras aprovadas; conferir integração real |
| Pegar caixa/item / soltar | Pendente com usuário |
| Abrir/fechar roda de ferramentas | 0.1.0 validada; conferir regressão em 0.1.1 |
| Abrir/fechar scanner, tablet ou carrinho | Pendente com usuário |
| Pausa/menus / voltar ao gameplay | Pendente com usuário |
| F8 ocultar / sair de bloqueio / F8 reexibir | Regras puras aprovadas; conferir tecla em jogo |
| Resolução/escala atuais / topo esquerdo | Layout matemático anterior preservado; aparência pendente |

Nenhuma execução ou interação de jogo foi feita nesta correção. Overlays que não usem os
estados cobertos e mantenham cursor travado podem exigir estado nativo adicional; não há
heurística universal nem dependência de nomes de terceiros. Não se aprovou o runtime da 0.1.1
com base apenas em build/testes puros. Aguardar validação do usuário antes de avançar.
