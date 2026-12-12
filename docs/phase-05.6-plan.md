# Smart Wholesale 0.4.0 — plano de implementação

**Objetivo:** compensar somente uma aquisição física offline comprovada, por caixa,
usando uma única redução nativa e preservando integralmente a HUD 0.3.0.
**Spec:** pedido Fase05.6 e `phase-05.5-sync-design.md`; o pedido atual autoriza implementar
e simplifica o escopo, sem autorizar instalação, compras ou interação com o jogo.
**Stack:** C#10/net6, BepInEx IL2CPP, HarmonyX já instalado; testes net8 sem Unity.

## Restrições globais

Trabalhar neste repositório, ramo existente `foundation/phase-01`; preservar arquivos
não commitados. Sem worktree/commit/push, instalação, alteração do Observer ou ação no jogo.
Somente ReduceCart pode escrever no carrinho, no executor específico. Sem adaptador delivery.

## Tarefas e contratos

- [x] 1. Núcleo puro (`WholesaleSyncCore.cs`) e testes (`tests/SmartWholesale.Sync.Checks`).
  Entrada: eventos tipados de hooks com tokens de chamada, snapshot completo e fatos
  observados. Saída: candidatos confirmados e um executor condicionado por UID.
  RED: teste de compra física169, custo5.0941434, BoxUID653,9→8 deve falhar antes do núcleo.
  GREEN: exigir rota Interact→HoldingInteract→Purchase, gate interno, Spend→Apply→Money,
  débito compatível, spawn/Interact interno e retornos originais completos.
- [x] 2. Fronteira nativa (`WholesaleSyncNative.cs`), hooks/runtime e componente Unity.
  Consomem os contratos do núcleo. Capturar baseline antes do Interact externo, saldo de
  Progression já existente e UID bruto. Registrar overloads exatos e mutações relevantes.
  Despachar no frame seguinte; resolver ItemQuantity existente e revalidar antes de ReduceCart.
  Estender RED/GREEN para concorrência, duas compras, reentrada, exclusões e resultado incerto.
- [x] 3. Integrar Plugin/csproj0.4.0, verificador estático e documentação/changelog.
  Compilar Debug/Release zero avisos/erros; executar suites42/22 existentes e nova suite.
  Auditoria Cecil: uma única superfície de mutação, HUD conserva contrato de leitura,
  callbacks/patches não substituídos, nenhuma dependência de mod ou instalação automática.
- [x] 4. Revisão independente do código completo, correções com testes e verificação final.
  Registrar SHA-256 Release, arquivos preservados e limitações no relatório05.6.

## Review focus

1. Baseline capturado antes de gate/prefixes; snapshot posterior nunca oculta mutação anterior.
2. MoneyTransition sem débito não confirma; float compara operação Single com tolerância ULP.
3. Scannable desativa scanner antes de Purchase: HoldingInteract ancestral é obrigatório.
4. Duas UIDs antes do flush: somente deltas próprios verificados podem rebasear candidato.
5. Exceção após escrita: reserva permanece consumida, sem retry/rollback.

## Execução e evidências

Execução direta com TDD e uma revisão independente final, conforme autorização de implementação.
Baseline `artifacts/phase05-6/repo-before.json`; logs de builds/testes e ledger no mesmo diretório.
Os testes iniciais passaram:42 HUD e22 Observer. Esta fase não comprova runtime da0.4.0.
