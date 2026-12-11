# Entrega Fase 02 — Smart Wholesale 0.1.0

**Atualização posterior:** revisão final 0.1.0 instalada com hash verificado; o usuário confirmou
em jogo leitura/atualização do carrinho, quantidades, nomes, ícones e conceito visual.
Este relatório preserva o registro original. A correção de posicionamento/visibilidade 0.1.1
está documentada em [adjustment-0.1.1.md](adjustment-0.1.1.md).

Data: 2026-12-11, referência America/Sao_Paulo. **HUD implementada e compilada para testes;
aceitação funcional/visual ainda pendente.** Não foi implementada redução automática.

## Implementação

Painel uGUI/TMP independente à esquerda central, com o conceito aprovado: fundo escuro
semitransparente arredondado, cabeçalho/carrinho nativo, divisor, sprites originais, nomes
localizados, caixas alinhadas à direita, altura variável e viewport com rolagem discreta.
Nenhum editor, botão de gerenciamento, lista persistente, banco ou dependência de mod.

CartReader lê todos os dicionários Products de ProductInCarts via
`NoktaSingletonPunCallbacks<CartManager>` e agrega por ID. Ordenação estável por ID;
acumuladores long evitam overflow Int32. Polling na thread Unity a cada 350 ms;
comparação de snapshots e atualização de linhas existentes. Nenhuma escrita no carrinho.

Total bruto é comparado a GetAllProductBoxCountInCart. Se divergirem, a HUD não apresenta
números presumidos como caixas. Sem divisão de unidades/peso. **Conferência com produtos reais
continua pendente**, inclusive ponderados e bakery.

Nome/sprite: IDManager.ProductSO, ProductIcon e LocalizationManager.LocalizedProductName.
Português/inglês seguem o locale do jogo. Recursos ausentes têm fallback temporário e retentativa;
falha individual não associa o nome/ícone do produto anterior ao novo ID.

Estoque/capacidade: **não calculados nesta versão**; coluna `—`. A semântica física de
GetSlotBoxCapacity/BoxCount não foi comprovada em execução, e o pedido permite adiar a métrica.
Isso preserva a HUD principal sem apresentar estimativas.

## Ciclo de vida e configuração

Gate de gameplay a cada 100 ms: foco, player local, pausa/menus e cursor. Vazio ou menu oculta;
toggle manual é respeitado durante a sessão e reexibir força leitura. Identidades de cena,
player e CartData invalidam UI/buffers; falhas descartam a instância para reconstrução.
Sem referências persistentes de carrinho/catálogo entre saves; sem ler/gravar arquivos de save.

Config própria BepInEx, seção HUD: ShowByDefault=true, ToggleKey=F8, Scale=1 (0.65–1.5).
F8 passou pela busca estática em bindings nativos/configs. Checagem de effectivePath em runtime
desativa atalho conflitante. Shift+atalho rola listas longas; nenhum cursor é destravado e
nenhum clique/roda é capturado pelo painel. Atalho/escala com jogador ainda não aprovados.

## Compilação e verificações

| Verificação | Evidência / resultado |
| --- | --- |
| Debug e Release finais | **0 avisos / 0 erros**, plugin net6.0 x64, testes net8.0 no SDK local já existente |
| Regras puras | **13 verificações passaram**: agregação completa, IDs, negativos/zeros, overflow, ordem, remoção, limpeza, visibilidade, layout, localização/fallback |
| Contrato estático Cecil | Passou: somente getters/consultas permitidas no jogo, família singleton correta, sem Harmony e sem BepInDependency |
| Recursos do build | Private=false em referências locais; saída do plugin somente DLL/PDB/deps.json; nenhum assembly alheio copiado |
| Hash Release final | `24F6C3D16668DFE9C93484B00874F9B2AFA5E29C3282175EB1C6A2EA2889E6FA` |
| Carregamento inicial | BepInEx registrou HudBehaviour no IL2CPP, Loading Smart Wholesale 0.1.0 e startup completo; processo respondeu |
| Config própria | Gerada pelo plugin com as três opções esperadas |
| Terceiros | **39 arquivos** preexistentes de plugins/configs comparados: zero alterações de hash na verificação |
| Inspeção visual | Impedida: helper Windows retornou “native pipe … não pode encontrar o arquivo especificado”; tentativa alternativa retornou a mesma indisponibilidade |

Testes não carregam assemblies nativos em processo .NET comum. O teste de layout prova limites
matemáticos em quatro resoluções e três escalas, não aparência em screenshots.

Foi necessário contornar NullableAttribute/NullableContextAttribute incompletos nos wrappers
Unity locais usando atributos de compilador internos ao próprio plugin. Sem mudanças nas DLLs
Unity/Il2CppInterop/BepInEx. Ferramentas não foram atualizadas nem reinstaladas.

## Instalação e estado do jogo

Instalada somente a DLL em `BepInEx/plugins/SmartWholesale/SmartWholesale.dll`.
Jogo iniciado pelo executável para verificar carregamento; nenhuma interação de produto/compra
ou abertura automatizada de save. Log anterior preservado em artifacts/phase02/pre-launch.log
e primeiro carregamento em first-launch.log, ambos locais/ignorados.

**Substituição final pendente:** a primeira DLL carregada tem SHA-256
`2B64906722BCE5E154D7E5570F7470F4AD5708B718B008ADF3BC2DAD3CB55A11`.
A revisão posterior corrigiu três recuperações de falha e produziu o hash final acima.
Foi solicitado ao usuário fechar o jogo pelo menu antes de substituí-la. Não encerrar uma
sessão potencialmente aberta nem sobrescrever binário em uso. O build final está pronto no
projeto; não confundir sua aprovação estática com carregamento dessa revisão específica.

## Revisão e compatibilidade

Revisão independente identificou três problemas de recuperação, todos corrigidos:
wrapper de HUD destruída retido; nome de fallback considerado definitivamente localizado;
recurso antigo mantido após falha ao trocar ID. A regra de fallback ganhou testes de regressão;
destruição/recriação real de UI ainda depende da validação em jogo.

Nenhum código referencia SmartScanner, Notepad, Customer Counter ou Loading Service.
Eles permaneceram instalados; o carregamento inicial ocorreu com o conjunto existente.
Isso confirma coexistência de inicialização, **não aprovação funcional ou visual de compatibilidade**.
Sem SmartScanner/Notepad/LoadingService: estruturalmente independentes, testes pendentes;
nenhum mod foi removido/desativado para testá-los.

## Loading Service e sincronização

DLL 1.1.0 estudada com ILSpy e metadados: Purchase postfix marca flag quando há objeto na mão;
Interact postfix consome flag, encontra veículo perto do jogador, verifica capacidade e acomoda
a caixa da interação. Config local habilitado/50, sem atalho dedicado encontrado, apesar da
descrição pública. Sem prioridade Harmony explícita ou garantia de ordem entre mods.
Operando IL confirma checagem do toggle do ExpressDelivery quando presente.

Esse mecanismo não fornece recibo universal: carroceria cheia/veículo distante podem impedir
transporte de compra válida; objeto na mão não prova resultado de Purchase void. Ordem financeira,
callbacks e autoridade de rede continuam não identificados em execução. **Nenhuma sincronização
automática nesta fase**; remoção permanece manual pelo scanner. Detalhes em
[wholesale-loading-investigation.md](wholesale-loading-investigation.md).

## Testes aprovados e pendentes

Aprovados: builds, 13 regras puras, contrato estático, registro/carregamento inicial e
integridade da amostra de terceiros. Ainda sem aprovação em execução: vazio/adicionar/repetir/
remover/limpar, scanner normal/SmartScanner, ícones e idioma reais, F8/rolagem, resoluções,
pausa/menus, troca de save, posicionamento com Customer Counter/Notepad, modo sem outros mods,
caixas por categoria e estoque/capacidade. O usuário foi convidado a participar sem comprar.
Roteiro completo em [hud-implementation.md](hud-implementation.md).

## Riscos e próxima etapa

Cursor travado é gate conservador e pode ocultar em algum contexto de scanner/tablet; precisa
de teste com jogador. Layout, fonte e ícone encontrados estaticamente ainda não foram vistos
na HUD viva. Bindings/mods com hardcodes podem exigir outra tecla. IL2CPP tem avisos preexistentes,
e o conjunto inclui mods de versões antigas; não foi atualizado nesta fase.

Próximo passo: fechar o jogo, instalar/reiniciar a DLL revisada e validar o roteiro com o usuário.
Manter compras/sincronização e métricas físicas para investigação autorizada posterior.
Sem commits, push, remoto, Docker, alteração de terceiros ou automação de dinheiro/estoque.
