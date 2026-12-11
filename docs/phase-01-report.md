# Entrega da Fase 01 — 0.0.1

**Data:** 2026-12-11, referência America/Sao_Paulo.
**Resultado:** fundação criada e compilada. Investigação estática documentada, com lacunas
importantes de comportamento mantidas explicitamente abertas. Nenhuma funcionalidade final.

## Ambiente e ferramentas

Windows 11 Pro 10.0.26300 x64; Git 2.54.0.windows.1; Python 3.14/pip 25.2.
SDK não estava no PATH/pastas padrão; compilador e MSBuild legados do .NET Framework presentes.
Preparados localmente: SDK 8.0.428/MSBuild 17.11.71, ILSpyCmd 9.1.0.7988 e UnityPy 1.25.4.
Mono.Cecil 0.11.4 já existia no carregador. Sem Unity Editor, Visual Studio completo ou Docker.
Detalhes e reprodução: [environment.md](environment.md).

## Jogo e carregador

Supermarket Simulator **v1.7.3(236)**, Steam Build ID **26240035**, Unity **6000.3.6f1**,
IL2CPP x64. BepInEx **6.0.0-be.755**, CoreCLR **6.0.7**, HarmonyX **2.10.2**,
Il2CppInterop **1.5.1-ci.829**. Versões fundamentadas em arquivo/log/metadados, sem presumir
que o FileVersion do executável seja versão do jogo.
Veja [game-investigation.md](game-investigation.md) para evidências/hashes.

## Inventário

17 DLLs de plugin identificadas, incluindo diretório oculto do pacote Tobey; 15 com Loading
no log histórico. Mods prioritários: SmartScanner 0.2.0, Notepad 1.0.1, Customer Counter 1.2.0,
Scannable Local Market Products 1.1.0, Local Market Loading Service 1.1.0 e More Detailed
Tablet Inventory 1.5.0. Outros: BepInExConfigManager, Box Spawner, No More Doors Revival,
RicherCustomer, SirW_CustomHints, Smarter Restockers, SmartPocketBoxes, Tablet Sorter,
Game Info, Timestamp e File Tree. Inventário completo de GUID/DLL/versão/config/dependências:
[installed-mods.md](installed-mods.md).

SmarterRestockers/SmartPocketBoxes presentes referenciam BepInEx 5 e não têm linha Loading;
não os classificar como funcionais. Configs sem DLL correspondente podem ser resíduos.
F1/F10/F/Mouse2/Mouse3/LeftControl/LeftAlt já têm usos observados. **F8 não foi definido.**

## Pontos confirmados por assinatura

Em `BepInEx/interop/Assembly-CSharp.dll`, namespace global:

- `CartManager.CartData`, `CartData.ProductInCarts`, `ItemQuantity.Products`.
- `void CartManager.AddCart(ItemQuantity, SalesType)` e `ReduceCart(ItemQuantity, SalesType)`.
- `MarketShoppingCart.ReduceProduct`, `ReduceProductNetwork`, `RemoveProduct`,
  `UpdateUI(bool hasMoney)`, `ReGenerateCartUI`, `Purchase(bool fromTablet)` e rota de rede.
- `ProductSO IDManager.ProductSO(int id)`, `ProductSO.ID`, `ProductIcon`,
  `ProductAmountOnPurchase`; `string LocalizationManager.LocalizedProductName(int productID)`.
- `RackManager.RackSlots`, `RackSlotData.BoxCount`, `ProductID`, `RackedBoxDatas`;
  `int InventoryManager.GetSlotBoxCapacity(RackSlot slot, int productID)`.
- `bool PurchasableProduct.CanBePurchased(IPurchaser purchaser)` e
  `void PurchasableProduct.Purchase(IPurchaser purchaser)`; `ProductSO` na instância.
- `PlayerPurchaser.Spend(float cost)`, `ApplyTransaction(float cost)` e
  `RequestPurhcase_RPC(float cost)`, todos void.

Assinaturas completas, retornos, callbacks, rede e limitações:
[integration-map.md](integration-map.md). Existência de assinatura não comprova comportamento.

## Pontos inferidos e ainda desconhecidos

**Inferidos:** quantidades ProductInCarts em caixas; rota segura de redução via CartManager;
soma física BoxCount por posição; capacidade nativa por GetSlotBoxCapacity;
fluxo interação → validação → Purchase → cobrança → caixa; uso de recursos nativos na HUD.

**Ainda não identificados com confiabilidade:** confirmação inequívoca de compra concluída,
quantidade efetiva e identidade de transação; autoridade host/cliente; ordem de validação,
cobrança e criação da caixa; cobertura dos callbacks; ciclo vivo do carrinho/HUD durante saves;
exceções de ponderados/categorias e capacidade real de cada posição em todos os estados.

## Viabilidade e decisões

| Área | Avaliação |
| --- | --- |
| Ler carrinho | Bem sustentado pela API e chamadas do SmartScanner; falta observar dados vivos |
| Manipular carrinho | Operações nativas existem; semântica, UI e autoridade ainda precisam ser comprovadas |
| Sprites/nomes | Viável pelas APIs e uso no Notepad; ciclo de vida/idioma ainda não testados |
| Estoque atual | BoxCount é bom candidato físico, inclusive caixa parcial; validar desmaterialização |
| Capacidade | GetSlotBoxCapacity é candidato superior à divisão de unidades; comportamento ainda inferido |
| Compra presencial | Purchase é ponto concreto, mas **sincronização segura ainda não comprovada** |
| HUD | Painel próprio uGUI/TMP com fontes/sprites nativos, preservando o visual aprovado |

WholeSaleManager de ofertas foi separado de PurchasableProduct/LocalMarket das lojas.
Postfix incondicional em Purchase **não é solução validada**: retorno void e wrappers não
revelam resultado interno. Loading Service já interfere nesse método e pode mover a caixa.

Arquitetura: único plugin, responsabilidades futuras agrupadas em acesso ao carrinho,
consulta de dados, hooks de compra e HUD; sem camadas/DI/persistência. Nenhuma classe futura
foi criada. Veja [architecture.md](architecture.md).

## Estrutura efetivamente criada

```text
.editorconfig / .gitignore / AGENTS.md / README.md / CHANGELOG.md
global.json / Directory.Build.props / SmartWholesale.sln
src/SmartWholesale/Plugin.cs
src/SmartWholesale/SmartWholesale.csproj
scripts/Build.ps1
scripts/Inspect-Assemblies.ps1
scripts/Inspect-UnitySettings.py
docs/{product-specification,environment,game-investigation,installed-mods,
      integration-map,architecture,references,roadmap,foundation-plan,phase-01-report}.md
.tools/ e artifacts/ (somente locais, ignorados)
```

Sem diretório/projeto de testes vazio; sem placeholder de módulos funcionais.
Git local inicializado em `foundation/phase-01`; sem commits, staging ou remotos.

## Validação de compilação

- Debug: sucesso, **0 avisos / 0 erros**.
- Release: sucesso, **0 avisos / 0 erros**.
- Duas reconstruções Release com `--no-restore -t:Rebuild`: mesmo SHA-256 da DLL,
  `AB46C8DBE95F43785CFF28D03905AC8198EC0F5AF3E2B841196BCC53F0027882`.
  Isso comprova repetibilidade no ambiente atual, não todos os SDKs/máquinas/assemblies.
- Build sem GameDir: falha esperada, exit 1, mensagem explícita para informar instalação.
- Metadados de saída: SmartWholesale 0.0.1.0, atributo plugin versão 0.0.1,
  GUID `smartwholesale.plugin`, BasePlugin IL2CPP e somente Load/log + construtor.
- Referências da DLL: System.Runtime 6.0.0, BepInEx.Core 6.0.0 e BepInEx.Unity.IL2CPP 6.0.0.
  Sem Harmony, interop/game ou outros mods na DLL mínima.
- Saída Release: SmartWholesale.dll (3.584 bytes), .pdb e .deps.json; nenhuma DLL alheia copiada.
- 40 arquivos selecionados do jogo/mods/configs conservaram SHA-256 entre captura e
  verificação final. Essa amostra não é monitoramento integral do diretório desde o início.
- Ferramentas, evidências brutas e binários confirmados como ignorados pelo Git.

Comandos de build no README. **Não houve carregamento ou teste funcional no jogo.**

## Riscos, impedimentos e continuação

O maior impedimento é o corpo IL2CPP nativo não exposto pelos wrappers: não permite afirmar
sucesso de compra a partir de um postfix void. Multiplicidade de caixas/rede/delivery e
interação com patches precisam de observação autorizada. Avisos preexistentes de interop,
mods Mono antigos e divergências de versões do Notepad podem afetar testes futuros.

Quatro páginas Nexus fornecidas (1275, 1911, 1482, 984) não ficaram acessíveis; identidade,
licença e compatibilidade permanecem não verificadas. Os dois repositórios GitHub são
referências de versões antigas, sem licença geral identificada, não base para copiar código.
Consulta e licenças em [references.md](references.md).

Próxima etapa recomendada: mediante autorização, validar carregamento mínimo e investigar
o estado vivo do carrinho/ciclo de vida para 0.1.0. Planejar observação da transação antes
de 0.3.0. **Execução encerrada nesta fundação; nenhuma fase seguinte iniciada.**
