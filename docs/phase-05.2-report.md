# Fase 05.2 — instalação controlada do Observer

Data local: **2026-12-11, America/Sao_Paulo**. Instalação concluída e validada.
**Inicialização manual, carregamento em execução e compra experimental ainda pendentes.**
O Codex encerrou após a instalação; não iniciou o jogo nem executou compras/interações.
Assim, a Fase 05.2 completa ainda não está encerrada pelo critério de validação em execução.

## Estado inicial e preservação

- HEAD inicial/final: `f8b342593b72b66146b025c6511d02b9c9a30285`.
- Estado Git inicial esperado: relatórios das Fases 05 e 05.1, scripts Build-Observer e
  Test-Observer, fontes/projeto do observador e testes próprios, todos não commitados.
- **60 arquivos preexistentes do repositório preservados** em conteúdo, tamanho e data de
  modificação, incluindo todos os novos/não commitados. Nenhum arquivo rastreado modificado.
- Nenhum processo Supermarket ativo antes da preparação, imediatamente antes da cópia
  ou depois da validação. Não foi encerrado processo do usuário.
- Relatório da Fase 05.1 lido integralmente. Nenhuma recompilação ou alteração do observador,
  HUD, SDK, bibliotecas, configurações, carregador ou outros mods nesta etapa.
- Não existia pasta `BepInEx/plugins/SmartWholesale.Observer/` nem DLL com esse nome entre
  os plugins; nenhum conteúdo existente precisou ser sobrescrito.

O verificador Cecil foi executado **antes** da cópia: 21 assinaturas conferidas, GUID exclusivo,
referências locais e contrato de hooks somente de leitura aprovados. Isso é verificação estática,
não registro real de patches nem teste de detour. Nenhum commit/push, reset, clean ou stash.

## Instalação e hashes

Origem relativa ao projeto:
`src/SmartWholesale.Observer/bin/Release/net6.0/SmartWholesale.Observer.dll`.

Único arquivo adicionado à instalação:
`BepInEx/plugins/SmartWholesale.Observer/SmartWholesale.Observer.dll`.

Diretório base da instalação:
`C:\Program Files (x86)\Steam\steamapps\common\Supermarket Simulator`.

| Arquivo / etapa | SHA-256 | Resultado |
| --- | --- | --- |
| Observer Release antes da cópia | `CDEE95E3B0FA12BF6DFCB987EBF172EAA8234DB549C4A739FE24423945895DE9` | Igual ao esperado |
| Observer Release depois da cópia | `CDEE95E3B0FA12BF6DFCB987EBF172EAA8234DB549C4A739FE24423945895DE9` | Origem preservada |
| Observer instalado | `CDEE95E3B0FA12BF6DFCB987EBF172EAA8234DB549C4A739FE24423945895DE9` | Destino idêntico |
| HUD 0.3.0 instalada antes | `419B22899EF079BC6A48D8A9D4A8BEAEABE1957B2BA5EA9182FA93568B198AF8` | Igual ao esperado |
| HUD 0.3.0 instalada depois | `419B22899EF079BC6A48D8A9D4A8BEAEABE1957B2BA5EA9182FA93568B198AF8` | Não substituída |

Observer: **54.784 bytes** na origem e no destino. Modificação do destino preservada da Release:
2026-12-11 **20:32:12.9562908 -03:00**, equivalente a 23:32:12.9562908 UTC.

Inventário recursivo da instalação: **579 → 580 arquivos**. Os **579 arquivos anteriores**
continuam idênticos em SHA-256, tamanho e data de modificação; nenhum removido. Única adição
é a DLL acima, em sua nova pasta própria. Nenhuma dependência, configuração ou outro arquivo
foi copiado. A configuração do Loading Service permanece intacta.

## Preservação dos logs e evidências

Diretório: `artifacts/phase05-2/`, ignorado pelo Git. Sufixo exclusivo desta instalação:
`20261212T000334Z-f8f81b1a9b4d42b0ae701c17d85991a8`.
O nome usa UTC; corresponde a 2026-12-11 21:03:34 no fuso America/Sao_Paulo.

Backup anterior à primeira inicialização do Observer:

`artifacts/phase05-2/LogOutput-before-observer-20261212T000334Z-f8f81b1a9b4d42b0ae701c17d85991a8.log`

SHA-256 do backup, conferido contra LogOutput.log:
`4869825096E8D8A7FEA1B9C50C42629429B8F3E691D8753341C7F721875C78C1`.

Inventários `installation-before-...json` e `installation-after-...json`, baseline
`repo-before-...json` e resultado `installation-...json` usam o mesmo sufixo. Nenhum log ou
backup anterior foi sobrescrito. O log novo da inicialização ainda não foi coletado, pois
o usuário ainda deverá iniciar manualmente.

## Status dos 21 alvos

**NAO_IDENTIFICADO em execução:** todos aguardam a inicialização manual. A assinatura estática
conferida não será apresentada como REGISTERED. Também não há SKIPPED real identificado
nesta etapa. O futuro registro REGISTERED prova registro, não comportamento nativo correto.

| # | Alvo | Essencial antes da primeira compra | Status em execução |
| --- | --- | --- | --- |
| 1 | PurchasableProduct.CanBePurchased | Sim | PENDENTE — inicialização manual |
| 2 | PurchasableProduct.Purchase | Sim | PENDENTE — inicialização manual |
| 3 | BoxGenerator.SpawnBoxLocalMarket | Sim | PENDENTE — inicialização manual |
| 4 | PlayerPurchaser.Spend | Sim | PENDENTE — inicialização manual |
| 5 | PlayerPurchaser.ApplyTransaction | Sim | PENDENTE — inicialização manual |
| 6 | PlayerPurchaser.RequestPurhcase_RPC | Sim | PENDENTE — inicialização manual |
| 7 | NetworkBox.Setup_Broadcast | Sim | PENDENTE — inicialização manual |
| 8 | PlayerInteraction.Interact | Sim | PENDENTE — inicialização manual |
| 9 | CartManager.AddCart | Sim | PENDENTE — inicialização manual |
| 10 | CartManager.ReduceCart | Sim | PENDENTE — inicialização manual |
| 11 | MarketShoppingCart.ReduceProduct | Sim | PENDENTE — inicialização manual |
| 12 | MarketShoppingCart.ReduceProductNetwork | Sim | PENDENTE — inicialização manual |
| 13 | MarketShoppingCart.RemoveProduct | Não | PENDENTE — inicialização manual |
| 14 | MarketShoppingCart.RemoveProductNetwork | Não | PENDENTE — inicialização manual |
| 15 | MarketShoppingCart.SetItemCountNetwork | Não | PENDENTE — inicialização manual |
| 16 | MarketShoppingCart.Purchase(bool fromTablet) | Não | PENDENTE — inicialização manual |
| 17 | MarketShoppingCart.CleanCart | Não | PENDENTE — inicialização manual |
| 18 | CartManager.SyncCartData_RPC | Não | PENDENTE — inicialização manual |
| 19 | CartManager.Initialize | Não | PENDENTE — inicialização manual |
| 20 | SaveManager.Clear | Não | PENDENTE — inicialização manual |
| 21 | SaveManager.ApplySaveData | Não | PENDENTE — inicialização manual |

## Próximo passo imediato: somente carregamento

O usuário iniciará o jogo manualmente e carregará sua sessão normal, **sem realizar compras**.
Conferir visualmente a HUD 0.3.0. Informar quando o carregamento estiver concluído para a
análise do LogOutput.log; não executar a compra experimental antes dessa análise.

Após o aviso do usuário, preservar uma nova cópia exclusiva do log em artifacts/phase05-2
antes de analisar:

1. Loading de Smart Wholesale 0.3.0 e Smart Wholesale Observer 0.1.0.
2. START/REGISTERED/SKIPPED e motivo para cada um dos 21 alvos; owners e patches reais.
3. Erros de carregamento, detour, marshaling ou exceções do observador/jogo.
4. RATE_LIMIT, capture=false, snapshots incompletos, truncamento e perdas de contexto.
5. Carregamento dos outros mods, especialmente Loading Service, Scannable, SmartScanner,
   Notepad e Customer Counter; comparar com o log preservado e com a observação da HUD.

**Compatibilidade nesta instalação: ainda não observada com o Observer carregado.** Se houver
erro, problema na HUD ou alvo essencial SKIPPED, não realizar compras, não alterar configs
nem improvisar hooks. Preservar o log e investigar primeiro.

## Roteiro reservado para a primeira compra experimental

Este roteiro só se aplica **depois** da aprovação da verificação de carregamento.

1. Escolher um produto já no carrinho, necessário ao usuário, com quantidade suficiente e
   comprável normalmente no atacado. Preferir uma caixa por interação física normal.
2. Manter o Loading Service habilitado, sem mudar sua configuração. O veículo pode estar
   próximo, com espaço, para permitir observar também o transporte.
3. Antes de comprar, informar produto/quantidade do carrinho, estado visual da HUD e situação
   do veículo. Esses dados ainda não foram fornecidos nem estimados.
4. O usuário realiza **uma única compra manual**. O Codex não compra nem interage com o jogo.
5. Aguardar cerca de 2 s sem segunda compra, remoção manual, adição pelo scanner ou outras
   interações que confundam a sequência. Registrar quantidade e resultado visual após a ação.
6. Preservar novo LogOutput.log com nome exclusivo e confrontar os fatos do usuário com os
   registros, antes de concluir se houve redução nativa do carrinho.

## Análise futura e limitações

Na coleta real, correlacionar Purchase/gate, Spend/ApplyTransaction/RPC, Box gerada, ProductID,
UID e ViewId separados, Interact interno/externo, Loading Service, snapshots, AddCart/
ReduceCart/ReduceProduct/ReduceProductNetwork, mudanças de CartData, rede/autoridade e
reentrada. Não contar wrapper e método interno como duas aquisições, nem usar somente
tempo/custo como correlação causal entre máquinas.

Classificar conclusões como CONFIRMADO, INFERIDO, NAO_IDENTIFICADO ou INCONSISTENTE.
Por enquanto, são CONFIRMADOS os fatos de instalação/integridade e NAO_IDENTIFICADOS o
carregamento novo, registros dos alvos, compatibilidade e comportamento de uma compra.

Continuam as limitações documentadas na Fase 05.1: amostragem/perdas podem omitir parte da
sequência, exceção pode impedir Postfix, callbacks/assinantes não têm cobertura segura e
RPC enviado não comprova aceite remoto. purchaseConclusion não é promovido automaticamente
pelo Observer. Registros incompletos não provam ausência de compra ou de redução.

Não foi implementada sincronização. O Codex não chamou ReduceCart artificialmente, não
escreveu Products/CartData e não criou RPCs. Não realizou compras, movimentou caixas ou
alterou estoque, etiquetas, dinheiro ou saves. A única versão funcional principal permanece
a HUD 0.3.0.

**Encerramento desta execução:** instalação pronta e documentada; aguardando o usuário
iniciar manualmente o jogo, primeiro apenas para verificar carregamento. Sem commits/push
e sem avanço automático para sincronização ou compra experimental.
