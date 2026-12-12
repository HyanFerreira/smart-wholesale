# Fase 05.12 — HUD compacta e ciclo de vida sobre 0.4.1

**Registro da implementação anterior à finalização de versão.** A implementação aprovada
foi preservada e recebeu identificação 0.4.2; os metadados, hash e artefato finais estão no
[complemento de versionamento](phase-05.12-versioning-0.4.2.md). Os dados abaixo registram
o candidato anterior, cujo diretório de build foi copiado integralmente antes da recompilação.

Intervenção de 2026-12-12. **Implementada, testada e compilada em diretório isolado;
não instalada nem validada no jogo.** Base de trabalho limpa. Metadados do candidato
continuam 0.4.1 / 0.4.1.0; distinguir da versão instalada pelo caminho e SHA-256 abaixo.

## 1. Investigação anterior à edição

### Altura e navegação

`HudLayout.Calculate` usava apenas o orçamento de aproximadamente 55% da tela para escolher
o número de linhas: em 1920×1080, escala 1, eram permitidas 11. Não havia teto de seis.
`ShoppingHud` já possuía viewport, máscara, ScrollRect, linhas reutilizáveis e offset visual.
A entrada existente era Shift + ToggleKey, avanço de quase uma página com retorno circular.
Esses componentes foram aproveitados; nenhuma lista ou UI paralela foi criada.

### Sacola e ocultação permanente

O plugin não detecta diretamente abertura/fechamento da sacola, não escuta seus eventos e
não escreve um estado persistente de visibilidade em resposta a delivery. A cada 100 ms,
`GameplayAllowed` consulta contexto, holder local e UIs conhecidas. A condição antiga
`holder == null || holder.CurrentObject != null` considerava qualquer referência guardada
como item carregado, mesmo que seu GameObject estivesse inativo.

Evidência local somente de leitura, em `GameDir`:

| Assembly / assinatura | Evidência estática |
| --- | --- |
| Assembly-CSharp: `void OnlineOrderInteraction.TakePaperBag(OrderPaperBag)` | Token interop `0x060029D4`, RVA nativo `0x6B0190`; chama `PlayerObjectHolder.HoldObject` em `0x6B03CD`, guardando a sacola no holder |
| Assembly-CSharp: `void OnlineOrderInteraction.DisableOrderInteraction()` | Token `0x060029DC`, RVA `0x6A9730`; desativa o GameObject da sacola retida em `0x6A9B7F` (`SetActive(false)`); não libera/limpa o CurrentObject nesse caminho normal |
| Assembly-CSharp: `void OnlineOrderInteraction.OnBack()` | Token `0x060029EA`, RVA `0x6AB230`; chama DisableOrderInteraction em `0x6AB2CF` |
| Assembly-CSharp: `void OnlineOrderInteraction.OnClose()` | Token `0x060029EB`, RVA `0x6AB340`; chama `OrderPaperBag.Close()` em `0x6AB3D1`; fechar a boca e sair da ferramenta são caminhos distintos |
| Assembly-CSharp: `void OrderPaperBag.Open()` / `Close()` | Tokens `0x0600446F` / `0x06004470`, RVAs `0x7C1590` / `0x7C0920`; alteram visual/animação e propagação nativa; não manipulam a HUD do plugin |
| Assembly-CSharp: `GameObject PlayerObjectHolder.CurrentObject { get; set; }` | Getter token `0x06002B77`; referência nativa não implica atividade na hierarquia |

`OrderPaperBag` expõe `Opened`; `OnlineOrderInteraction` possui callbacks
`onOrderInteractionOpened` e `onOrderInteractionClosed`. Não foi adicionada inscrição:
a consulta consolidada existente observa a atividade atual, evitando manter outro estado
que exigiria rebinding em recriações de player/sacola.

Hashes das referências inspecionadas:

- `GameDir/BepInEx/interop/Assembly-CSharp.dll`:
  `7B02586E028541DB4A793D22C8C82246831A644BC7A34253B85E42300951BA33`.
- `GameDir/GameAssembly.dll`:
  `B24E369FFE86433C198672A5E7A856D7C993BD941D5DB0F8EEDBFD2A4B66DC45`.

Wrappers, xrefs e disassembly estão apenas nos artefatos locais ignorados
`artifacts/hud-lifecycle/`; nenhum código proprietário foi adicionado ao versionamento.
O mapa de endereços não resolve todos os getters; wrappers confirmam assinaturas, não
substituem prova do corpo nativo. Endereços acima vêm dos métodos resolvidos e disassembly.

**Causa demonstrável nessa trajetória nativa:** referência retida + objeto desativado
mantém o bloqueio antigo por item carregado. F8 altera somente `_userVisible`; não consegue
superar `_isHoldingItem`, como exigido pelos demais bloqueios. Nenhum latch de delivery
foi encontrado na HUD. A raiz própria pertence ao componente do plugin, não à sacola;
as rotinas examinadas desativam objetos nativos, sem evidência de destruição da raiz própria.

O desaparecimento em execução foi relatado pelo usuário. A equivalência entre o gesto
relatado e esse caminho de saída da ferramenta é uma inferência estática consistente,
**ainda sem reprodução instrumentada nesta intervenção**. Fechar só a boca da sacola,
mantendo-a ativa na mão, continua ocultando a HUD pela regra de item carregado.

## 2. Alterações e arquivos

| Arquivo | Alteração |
| --- | --- |
| `src/SmartWholesale/HudLayout.cs` | Máximo de seis linhas com orçamento responsivo preservado; rodapé de 24 unidades sempre reservado |
| `src/SmartWholesale/HudScroll.cs` (novo) | Clamp e movimento de uma linha por sinal do delta; sem acesso ao carrinho ou integrações |
| `src/SmartWholesale/HudVisibility.cs` | Item carregado exige referência e objeto ativo; holder ausente continua bloqueante; regra de elegibilidade de scroll |
| `src/SmartWholesale/HudBehaviour.cs` | Consulta activeInHierarchy do objeto local; CTRL esquerdo/direito + roda; rechecagem de contexto e seleção nativa no evento de entrada |
| `src/SmartWholesale/ShoppingHud.cs` | Reutiliza scroll existente; intervalo à esquerda e controles à direita; sprite de olho próprio e descarte; clamp após contagem/viewport mudar |
| `src/SmartWholesale/Plugin.cs` | Apenas descrição do ToggleKey, sem nova configuração nem alteração de versão/padrões |
| `tests/SmartWholesale.Checks/Program.cs` e `.csproj` | Oito novos checks e vínculo do helper visual |
| `scripts/Test-Plugin.ps1` | Auditoria IL complementar para gates, preferência e isolamento das regras visuais |
| `README.md`, `CHANGELOG.md`, `docs/architecture.md`, `docs/hud-implementation.md` | Controles e comportamento documentados |
| Este relatório (novo) | Evidências, validação, artefato e pendências |

Em 1920×1080/escala 1, 12 produtos passam de 572 para **352 unidades de altura**, com
seis linhas. Com até seis produtos, todos são exibidos; telas/escala extremas ainda podem
reduzir linhas para respeitar o orçamento anterior. Cabeçalho, total, colunas e sprites
dos produtos permanecem como antes. Ordenação é a projeção existente do CartSnapshot,
sem reordenar ou filtrar os dados durante a rolagem.

Roda para baixo avança uma linha; para cima retorna. Seis passos levam `1–6 / 12` a
`7–12 / 12`. A magnitude do delta não provoca saltos; múltiplos eventos agregados no mesmo
frame contam como um passo visual. Shift + ToggleKey permanece como avanço de página,
agora de seis linhas e sem retorno circular. ToggleKey sem Shift mantém a preferência
manual e seu gate de contexto existentes. Não foi criada outra tecla configurável.

CTRL + Scroll só navega com HUD elegível, contexto livre e nenhum objeto selecionado no
EventSystem nativo. É uma guarda conservadora: uma seleção antiga também pode impedir a
rolagem até ser limpa pelo jogo. Não cria foco, raycaster, EventSystem, handler nativo ou
consumo/reset da roda global. O atalho legado não é anunciado no novo rodapé.

## 3. Validação automatizada

| Verificação | Resultado |
| --- | --- |
| SmartWholesale.Checks | **50/50** aprovados (42 anteriores + 8 novos) |
| SmartWholesale.Sync.Checks | **65/65** aprovados |
| SmartWholesale.Observer.Checks | **22/22** aprovados, fontes inalteradas |
| Test-Plugin.ps1 sobre a DLL Release | Aprovado: gates HUD, preferência separada, isolamento visual, 34 assinaturas exatas dos hooks e demais guardas existentes |
| Solução Debug e Release | Sucesso, **0 erros / 0 avisos** em cada configuração |
| Projeto de checks Observer Release | Sucesso, **0 erros / 0 avisos** |

Novos checks cobrem 0/1/5/6/7/12/100 produtos, altura, duas direções, magnitudes distintas,
limites sem wrap, redução/aumento da contagem e viewport, lista vazia, guarda de input,
holder ausente, referência destruída/limpa, sacola ativa/inativa retida, 20 ciclos com
preferência inicial ligada/desligada e alternância manual, outro bloqueio ainda aberto,
ausência de gameplay, leitura falha e objeto recriado ativo.

Verificação negativa de dados compara todos os IDs, quantidades, ordem e total capturados
antes da navegação, em 100 movimentos. Independentemente disso, a auditoria IL rejeita
referências a carrinho/estoque/sincronização nas regras visuais; a auditoria geral rejeita
escritas nativas indevidas e mantém o executor único de redução já existente.
São testes das regras de produção e auditoria de código compilado; não são testes de
render Unity, callbacks IL2CPP, eventos reais de F8 ou mudanças reais de cena.

Comandos reproduzíveis (substituir `<GameDir>` pela instalação, sem editar configuração):

```powershell
& .tools/dotnet/dotnet.exe build SmartWholesale.sln --artifacts-path artifacts/hud-lifecycle/build -c Debug '-p:GameDir=<GameDir>'
& .tools/dotnet/dotnet.exe build SmartWholesale.sln --artifacts-path artifacts/hud-lifecycle/build -c Release '-p:GameDir=<GameDir>'
& .tools/dotnet/dotnet.exe build tests/SmartWholesale.Observer.Checks --artifacts-path artifacts/hud-lifecycle/build -c Release
& .tools/dotnet/dotnet.exe artifacts/hud-lifecycle/build/bin/SmartWholesale.Checks/release/SmartWholesale.Checks.dll
& .tools/dotnet/dotnet.exe artifacts/hud-lifecycle/build/bin/SmartWholesale.Sync.Checks/release/SmartWholesale.Sync.Checks.dll
& .tools/dotnet/dotnet.exe artifacts/hud-lifecycle/build/bin/SmartWholesale.Observer.Checks/release/SmartWholesale.Observer.Checks.dll
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Test-Plugin.ps1 -GameDir '<GameDir>' -PluginPath artifacts/hud-lifecycle/build/bin/SmartWholesale/release/SmartWholesale.dll
```

## 4. Auditoria de regressão e artefato

Comparação SHA-256 com baseline anterior à edição: **78 arquivos preexistentes**, dos quais
12 alterações autorizadas listadas acima e 66 preservados. Novos: helper visual e relatório.
`CartReader`, `WarehouseReader`, `CartSnapshot`, todos os arquivos de sincronização e
todo o Observer permanecem idênticos. Scanner/delivery/promoções não receberam hooks,
escritas nem alterações. Reset de cena/player/cart, recriação da HUD, descarte e preferência
manual existentes foram preservados. Nenhuma compra ou estoque foi manipulado.
Baseline e comparação local: `artifacts/hud-lifecycle/before.json` e `source-audit.json`.

DLL candidata Release relativa à raiz do repositório:

`artifacts/hud-lifecycle/build/bin/SmartWholesale/release/SmartWholesale.dll`

- Tamanho: **87.552 bytes**.
- SHA-256: **`633A5F81FABDCE003AFE25AB41256D56ACCE82BB51E33973D966AC3BF1D0355B`**.
- DLL instalada mantém o hash da 0.4.1 aprovada:
  `933F1CC4F0C91F164F76521DB97D7AAC1A0B66DBD88702971D93CF5D32A15CA9`.

Nenhuma cópia/instalação, alteração de configuração/save/log, inicialização/encerramento
do jogo, commit ou push foi executado. A compilação não possui etapa de instalação.

## 5. Pendências para validação autorizada

1. Instalar explicitamente o candidato após autorização, sem encerrar sessão do usuário.
2. Conferir seis linhas, rodapé, olho, glifos de setas e legibilidade em português/inglês,
   escalas e resoluções usadas; teclado configurado diferente de F8 deve aparecer no rodapé.
3. Validar CTRL + roda nas duas direções, limites, carrinho com menos/exatamente/mais de seis
   IDs e mudanças de contagem enquanto deslocado; comparar dados com a UI nativa.
4. Abrir/sair da ferramenta repetidamente; testar fechar apenas a boca da sacola separadamente,
   F8 com sacola ativa, preferência inicialmente oculta, menus sobrepostos e troca entre UIs.
5. Confirmar restauração somente após todos os bloqueios cessarem, depois de leitura atualizada;
   verificar mudança de cena/player e eventual destruição/recriação da HUD em Unity.
6. Validar que roda não produz conflito nos contextos nativos usados e que seleção persistente
   no EventSystem não impede navegação normal. Não se afirma cobertura universal de overlays de mods.

**Aguardar autorização explícita para instalação e validação em jogo.** Build/testes e causa
estática não substituem a confirmação do comportamento observado pelo usuário.
