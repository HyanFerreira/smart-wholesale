# Smart Wholesale

**Smart Wholesale 0.4.2**, compilado e não instalado: até seis produtos visíveis,
CTRL + Scroll e recuperação após sacola inativa. [Relatório da implementação](docs/phase-05.12-hud-lifecycle-report.md)
e [finalização do versionamento, validações e hash Release](docs/phase-05.12-versioning-0.4.2.md).

Mod QoL independente para Supermarket Simulator. **Versão 0.4.2: HUD de carrinho/estoque e sincronização física opcional.**
Lê o carrinho nativo, agrega todos os produtos por ID e exibe nome localizado, sprite original
e quantidade. Painel próprio no topo esquerdo, oculto quando vazio, em menus/pausa, com item
na mão ou com scanner/tablet/carrinho/computador/roda de ferramentas abertos. Funciona
sem referência a SmartScanner, Notepad ou Loading Service. A HUD apenas lê o carrinho.

**F8** exibe/oculta; **CTRL + Scroll** navega linha a linha, com indicador discreto de posição.
**Shift + F8** permanece como avanço de página, limitado ao fim. F8 respeita ToggleKey configurada.
Ocultação manual vale durante a sessão; reexibir faz nova leitura. Com a sincronização
desabilitada, remova compras manualmente pelo scanner. A sincronização física opcional
da 0.4.1 permanece preservada; este ajuste altera somente a HUD.

Painel 15% mais estreito (440 → 374 unidades), mantendo margem superior/esquerda, fontes,
sprites, transparência e altura/rolagem. Nomes longos usam truncamento discreto.

Estoque/capacidade aparecem como `(caixas/capacidade)` na coluna reservada, por UID único e
capacidade nativa das posições etiquetadas. Verde #89D6A2 para estoque positivo, laranja
#FF9167 para zero e `—` neutro para dados inconsistentes ou categoria ainda não suportada.
Não usa conteúdo, unidades ou peso para contar caixas; caixa parcial conta uma caixa.
Se a soma bruta não corresponder ao total nativo de caixas, os números de quantidade também
ficam indisponíveis em vez de apresentar uma conversão presumida. Testes funcionais e visuais
da 0.1.0 foram validados pelo usuário para carrinho, quantidades, nomes, ícones e conceito visual.
O posicionamento, a ocultação contextual e F8 da 0.1.1 também foram aprovados pelo usuário.
A largura 374 foi aprovada. O usuário confirmou fisicamente tomate em **7/8**, com dois slots
4/4 e 3/4 e aprovou o funcionamento da 0.3.0 após instalação. Demais categorias e cenários
específicos continuam sujeitos a validação individual; consulte o
[relatório da Fase 04](docs/phase-04-report.md).

Para o teste manual: iniciar o jogo, deixar o produto escolhido no carrinho e aguardar alguns
segundos. O log BepInEx recebe `[Warehouse]`, com motivos de indisponibilidade e detalhes
das posições quando `Diagnostics.Warehouse=true`. A opção controla detalhes do log;
a leitura de estoque continua a cada 2 s mesmo desativada e com carrinho inalterado.
Bakery/freezer especial permanece indisponível até validar sua estrutura. Não há bypass
de consistência. Não comprar, mover caixas ou alterar etiquetas para começar.

Config própria: `BepInEx/config/smartwholesale.plugin.cfg`, seção HUD:
`ShowByDefault=true`, `ToggleKey=F8`, `Scale=1` (0.65–1.5). O atalho não altera a lista.
Bindings nativos são conferidos ao entrar na sessão; um conflito desativa o atalho e gera log.
O plugin não captura cliques nem destrava o cursor para rolar a lista.

## Compilar

Requer Windows x64, SDK .NET **8.0.428** e uma instalação com **BepInEx 6 IL2CPP**.
O alvo é **net6.0**, conforme o runtime/carregador encontrado, e não o runtime do SDK.
Referências locais: BepInEx, Il2CppInterop e assemblies nativos de jogo/UI/Input/Localization,
incluindo Photon por herança de CartManager. Todas usam `Private=false`; nenhuma é distribuída.
O restore obtém reference packs Microsoft 6.0.36; não há pacotes/dependências de outros mods.

```powershell
dotnet build SmartWholesale.sln -c Release '-p:GameDir=D:\Games\Supermarket Simulator'
dotnet build SmartWholesale.sln -c Debug '-p:GameDir=D:\Games\Supermarket Simulator'
```

Com o SDK local preparado nesta investigação:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Build.ps1 -GameDir 'D:\Games\Supermarket Simulator'
```

Alternativas ao parâmetro MSBuild: variável `SMART_WHOLESALE_GAME_DIR` ou `Game.local.props`
(ignorado pelo Git) com `<Project><PropertyGroup><GameDir>...</GameDir></PropertyGroup></Project>`.
Não colocar caminhos pessoais no projeto versionado.

Saída: `src/SmartWholesale/bin/Release/net6.0/SmartWholesale.dll`.
O build não instala nada. Com o jogo fechado, a instalação autorizada usa **somente** essa DLL
em `BepInEx/plugins/SmartWholesale/SmartWholesale.dll`. Reinicie o jogo após substituí-la.
Não copiar dependências, .deps.json ou assemblies do jogo. Desinstalar: retirar apenas nossa DLL
com o jogo fechado. Não tocar nos outros mods.

Verificações sem executar o jogo:

```powershell
& .tools/dotnet/dotnet.exe run --project tests/SmartWholesale.Checks -c Release
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Test-Plugin.ps1 -GameDir 'D:\Games\Supermarket Simulator'
```

O primeiro comando executa testes de agregação, ordenação, visibilidade, fallback localizado e
dimensionamento; o segundo verifica chamadas de jogo somente de leitura, singleton correto
e ausência de Harmony/dependência obrigatória de mods.

## Ferramentas locais

Use um SDK já instalado que satisfaça `global.json`, ou prepare o SDK local da Microsoft:

```powershell
New-Item -ItemType Directory -Force .tools | Out-Null
Invoke-WebRequest https://dot.net/v1/dotnet-install.ps1 -OutFile .tools/dotnet-install.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .tools/dotnet-install.ps1 -Version 8.0.428 -InstallDir .tools/dotnet -NoPath
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_ROOT = Join-Path $PWD '.tools/dotnet'
& .tools/dotnet/dotnet.exe tool install ilspycmd --tool-path .tools/ilspy --version 9.1.0.7988
```

O bypass vale apenas para o processo invocado; não executar `Set-ExecutionPolicy` global.
ILSpy é ferramenta de investigação opcional, não dependência do plugin/build.
Veja [ambiente](docs/environment.md) para a inspeção opcional de assets com UnityPy.

## Documentação

- [Fase 04: estoque/capacidade, verificações e instalação](docs/phase-04-report.md)
- [Fase 03: largura e diagnóstico para validação manual](docs/phase-03-report.md)
- [Investigação das caixas e capacidades nativas](docs/warehouse-inventory-investigation.md)

- [Ajuste 0.1.1: posição, gates e validação pendente](docs/adjustment-0.1.1.md)

- [Entrega 0.1.0 e testes pendentes](docs/phase-02-report.md)
- [Implementação e roteiro de testes da HUD](docs/hud-implementation.md)
- [Investigação do Loading Service](docs/wholesale-loading-investigation.md)
- [Relatório histórico 0.0.1](docs/phase-01-report.md)
- [Especificação do produto](docs/product-specification.md)
- [Ambiente e ferramentas](docs/environment.md)
- [Instalação do jogo](docs/game-investigation.md)
- [Inventário dos mods](docs/installed-mods.md)
- [Mapa de integração e assinaturas](docs/integration-map.md)
- [Arquitetura proposta](docs/architecture.md)
- [Referências e permissões](docs/references.md)
- [Roadmap](docs/roadmap.md)
- [Plano e verificações da fundação](docs/foundation-plan.md)

Compilação/testes puros e carregamento não equivalem a aprovação dos cenários em jogo.
Os testes com scanner, saves e outros mods precisam da participação do usuário.
Não foi escolhida uma licença de distribuição para este projeto nesta fase.
