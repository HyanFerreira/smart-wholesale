# Smart Wholesale — Fase 05.19.1 — Instalação funcional 0.4.2

A Release aprovada da Fase 05.18 foi instalada e verificada em 12/12/2026. A conferência final ocorreu às 16:59:45 em Brasília (19:59:45 UTC). O Supermarket Simulator e o Steam estavam fechados na conferência final.

## Identificação e backup

| Item | Tamanho | SHA-256 |
| --- | ---: | --- |
| Candidata Release e DLL instalada | 88.064 bytes | `E07224606E44C149C7D9ACFEA717A30F9EBE648422CBBA2ABF05511BDB9A632F` |
| DLL diagnóstica anterior e backup | 97.280 bytes | `1A63A39CF62709928667B4EEA4289E4879C3A882A5DD4224356E5C8C3A8655EE` |
| Observer | 54.784 bytes | `CDEE95E3B0FA12BF6DFCB987EBF172EAA8234DB549C4A739FE24423945895DE9` |
| Configuração | 5.540 bytes | `4B460997E54104405AEC728C95A20096423F8BF307D71769024BAF992C67A7A3` |

- A origem foi `artifacts/phase05-18/20261212T161018Z-6bd50ce4967c413892ef38e5539e340e/build/bin/SmartWholesale/release/SmartWholesale.dll` a partir da raiz do repositório. O artefato tem versão de plugin 0.4.2 e de assembly 0.4.2.0. [Relatório da candidata](phase-05.18-stock-index-correction-report.md)
- O destino foi `GameDir/BepInEx/plugins/SmartWholesale/SmartWholesale.dll`, onde `GameDir` é a raiz da instalação do Supermarket Simulator. A evidência local registra os caminhos absolutos. O hash histórico deste relatório no manifesto corresponde à [cópia original arquivada](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/phase-05.19.1-functional-installation-report.local.md).
- O backup exclusivo foi criado no caminho planejado, antes da substituição. Seu tamanho e SHA-256 foram conferidos antes da instalação e na verificação final. [Backup diagnóstico](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/SmartWholesale-0.4.2-diagnostic.dll) · [Verificação do backup](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/backup-verification.json)

A consulta por nome e caminho executável encontrou zero processos de jogo e Steam antes das gravações, imediatamente antes da substituição e após a verificação. A candidata foi copiada para uma área de preparação no mesmo volume, fora da instalação. O hash dessa cópia foi verificado antes da substituição atômica do destino. Origem e destino foram conferidos novamente após a troca. [Pré-condições](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/preflight.json) · [Resultado final](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/installation-result.json)

## Inventários e preservação

| Escopo | Antes | Depois | Preservados | Alterados |
| --- | ---: | ---: | ---: | ---: |
| Arquivos da raiz da instalação, inclusive ocultos e subdiretórios | 584 | 584 | 583 | 1 |
| Arquivos externos de dados inventariados em LocalLow | 11 | 11 | 11 | 0 |

A comparação usou caminho, SHA-256, tamanho e data de última modificação UTC com precisão de ticks. O único arquivo alterado foi `BepInEx/plugins/SmartWholesale/SmartWholesale.dll`. Nenhum arquivo da instalação foi acrescentado ou removido. Uma leitura integral adicional confirmou o inventário posterior. Os logs na raiz da instalação, os demais plugins e dependências constam entre os arquivos preservados. A conferência externa de LocalLow abrangeu os arquivos de dados e excluiu os logs de Unity `Player.log` e `Player-prev.log`, que ficaram fora da comparação. [Inventário anterior](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/installation-before.json) · [Inventário posterior](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/installation-after.json) · [Comparação verificada](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/inventory-diff-verified.json) · [Dados externos antes](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/external-save-before.json) · [Dados externos depois](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/external-save-after.json)

O Observer e a configuração mantiveram os tamanhos, hashes e datas originais. A seção `[Synchronization]` manteve `PhysicalPurchases = true`. A variável `SMART_WHOLESALE_DIAG_PRODUCT` estava ausente nos escopos de usuário e máquina antes e depois. A instalação dispensou build, mudanças de código, commits e push. Os backups anteriores foram preservados. A validação em jogo ficou para a etapa manual posterior.

## Divergências investigadas

A primeira comparação em PowerShell encapsulou o inventário anterior em um array adicional e reportou divergências inválidas. Os dois inventários originais foram preservados e recarregados com as 584 entradas de cada lado. A comparação refeita confirmou exclusivamente a alteração autorizada, e a nova leitura da instalação confirmou o resultado. Nenhuma segunda substituição foi necessária. Para auditoria, `inventory-diff.json` guarda a tentativa inicial e `inventory-diff-verified.json` guarda a comparação válida. [Manifesto SHA-256](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/sha256-manifest.json)
