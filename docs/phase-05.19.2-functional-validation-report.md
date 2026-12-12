# Smart Wholesale — Fase 05.19.2 — Validação funcional e encerramento da correção de estoque

A correção do indicador de estoque da Smart Wholesale 0.4.2 foi aprovada visualmente nos quatro cenários manuais de 12/12/2026. O encerramento da Fase 05.19 cobre esse recorte funcional. O atraso ocasional relatado fica registrado para investigação futura na Fase 05.20.

## Histórico da investigação

| Fase | Resultado documentado |
| --- | --- |
| 05.16 | Para os IDs 139 e 24, o leitor publicou indisponibilidade após divergir do índice operacional. A atribuição do gesto nativo nesses incidentes históricos continuou em aberto. [Auditoria da HUD](phase-05.16-cart-hud-indicator-audit.md) |
| 05.17 | A investigação nativa encontrou o ramo de retirada da última caixa que limpa os registros, preserva o ProductID e remove a referência operacional. A chave do produto também pode ser removida quando sua lista fica vazia. [Investigação diagnóstica](phase-05.17-diagnostic-investigation.md) |
| 05.17.1–05.17.3 | A DLL diagnóstica foi instalada temporariamente. No ProductID 73, a retirada no slot 7:2 deixou índice parcial, e a retirada no slot 7:3, quando era a única entrada, deixou a chave ausente. As duas reproduções conservaram a atribuição física do slot esvaziado. [Instalação diagnóstica](phase-05.17.1-diagnostic-installation-report.md) · [Análise das capturas](../artifacts/phase05-17-diagnostics/20261212T193826Z-capture73-label-99963ad6bb9f493c9babac7e2420b575/codex-analysis.md) |

## Correção da Fase 05.18

O leitor mantém a igualdade por identidade entre a visita física e a enumeração nativa por etiqueta. No índice operacional, exige que as entradas sejam válidas, únicas e correspondam aos slots atribuídos. A omissão só pode ser aceitada para um slot com contagem nativa de caixas zero, lista bruta legível com zero registros, lista auditada vazia e capacidade válida. A ausência da chave equivale a uma lista vazia quando o dicionário é legível. As guardas de integridade continuam produzindo indisponibilidade quando a amostra é inconsistente. A capacidade soma as posições dos slots atribuídos e validados. [Correção da validação](phase-05.18-stock-index-correction-report.md)

A evidência arquivada da fase contém 57 checks de carrinho, HUD e estoque, 65 de sincronização e 22 do Observer aprovados, além da auditoria IL. A comparação de IL registrou igualdade em 345 métodos fora da validação de estoque e confirmou a tolerância apenas no índice operacional. Esses resultados pertencem à execução da Fase 05.18. [Manifesto da correção e dos resultados](../artifacts/phase05-18/20261212T161018Z-6bd50ce4967c413892ef38e5539e340e/sha256-manifest.json)

## Instalação da Fase 05.19.1

A Release funcional 0.4.2 substituiu a DLL diagnóstica depois da verificação do backup. Os inventários anterior e posterior tiveram 584 arquivos da instalação. A única alteração foi em `BepInEx/plugins/SmartWholesale/SmartWholesale.dll`. O registro da instalação também comprova a preservação dos 11 arquivos de dados externos inventariados. A sessão funcional descrita nesta fase ocorreu sem uma nova instalação ou mudança de configuração, conforme relato do usuário. [Relatório de instalação](phase-05.19.1-functional-installation-report.md) · [Comparação verificada](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/inventory-diff-verified.json)

## Validação manual em jogo

O usuário operou o jogo e verificou visualmente a HUD de Cola Refrigerante, ProductID 73, no rack 7. O critério de aprovação foi a correspondência entre a contagem de caixas e a capacidade atribuída em cada estado, conforme os resultados das capturas de 12/12/2026 informados pelo usuário. Os arquivos de imagem da sessão funcional estão indisponíveis junto desta solicitação, que fornece a transcrição dos resultados. A revisão documental registra essa procedência. O registro traz a data da sessão e os valores finais, sem horário individual por teste ou telemetria correlacionada.

| Teste | Estado observado | HUD | Resultado |
| --- | --- | --- | --- |
| Estado inicial | Slots 7:2 e 7:3 etiquetados, uma caixa em 7:2 | `(1/4)` | Aprovado |
| Retirada da última caixa de 7:2 | Slots 7:2 e 7:3 continuam etiquetados, ambos vazios | `(0/4)` | Aprovado |
| Remoção da etiqueta de 7:2 | Apenas 7:3 permanece atribuído, vazio | `(0/2)` | Aprovado |
| Reposição de uma caixa em 7:3 | Um slot atribuído e uma caixa | `(1/2)` | Aprovado |

A HUD apresentou os quatro valores esperados. A retirada da última caixa preservou a capacidade de ambos os slots, comportamento esperado da correção para a omissão de um slot comprovadamente vazio. A leitura direta do índice na sessão funcional está indisponível. A omissão de entradas e a variante de chave ausente foram demonstradas na sessão diagnóstica anterior e conferidas na lógica da Release. Ao desatribuir 7:2, a capacidade caiu de quatro para duas posições. A reposição em 7:3 restaurou a contagem para uma caixa, com capacidade dois. [Evidência diagnóstica de índice parcial e chave ausente](../artifacts/phase05-17-diagnostics/20261212T193826Z-capture73-label-99963ad6bb9f493c9babac7e2420b575/codex-analysis.md)

## Integridade da versão funcional

Conferência local somente de leitura da DLL instalada, Observer, configuração e backup. A DLL instalada coincide com a candidata Release da Fase 05.18. A leitura de metadados confirma `SmartWholesale`, assembly `0.4.2.0`, correspondente ao plugin 0.4.2.

| Arquivo | Bytes | SHA-256 |
| --- | ---: | --- |
| DLL funcional instalada e artefato Release | 88.064 | `E07224606E44C149C7D9ACFEA717A30F9EBE648422CBBA2ABF05511BDB9A632F` |
| Observer | 54.784 | `CDEE95E3B0FA12BF6DFCB987EBF172EAA8234DB549C4A739FE24423945895DE9` |
| `smartwholesale.plugin.cfg` | 5.540 | `4B460997E54104405AEC728C95A20096423F8BF307D71769024BAF992C67A7A3` |
| Backup da DLL diagnóstica | 97.280 | `1A63A39CF62709928667B4EEA4289E4879C3A882A5DD4224356E5C8C3A8655EE` |

A configuração preserva `[Synchronization] PhysicalPurchases = true` e coincide com o registro final da instalação. A DLL funcional anterior, preservada na Fase 05.17.1, também conferiu com o tamanho de 87.552 bytes e o SHA-256 registrado naquela fase. [Resultado da instalação funcional](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/installation-result.json) · [Backup funcional anterior](phase-05.17.1-diagnostic-installation-report.md#identidades-verificadas)

Foram verificadas 56 entradas em seis manifestos das fases diagnósticas, da correção e da instalação, sem divergências de tamanho ou SHA-256. A auditoria da Fase 05.16 coincide byte a byte com a cópia preservada no workspace diagnóstico. [Manifesto da candidata diagnóstica](../artifacts/phase05-17-diagnostics/6229da01e101471fa30ffe58fd7b20b9/artifacts-sha256.json) · [Controle 05.17.2](../artifacts/phase05-17-diagnostics/20261212T155802Z-capture73-1631b5afc3ab404396c659e0ad7f4504/sha256-manifest.json) · [Reprodução 05.17.3](../artifacts/phase05-17-diagnostics/20261212T160406Z-repro73-bc35ca8cea3d462b8954fa78a9d280cb/sha256-manifest.json) · [Captura diagnóstica complementar](../artifacts/phase05-17-diagnostics/20261212T193826Z-capture73-label-99963ad6bb9f493c9babac7e2420b575/sha256-manifest.json) · [Manifesto da Release 05.18](../artifacts/phase05-18/20261212T161018Z-6bd50ce4967c413892ef38e5539e340e/sha256-manifest.json) · [Manifesto da instalação 05.19.1](../artifacts/phase05-19/20261212T195425Z-c28885be2c1147d99d1de778e05abbe3/sha256-manifest.json)

## Limitações e pendência da Fase 05.20

O usuário relatou que algumas atualizações da HUD parecem atrasar, embora o valor final esteja correto nos cenários aprovados. A duração carece de medição confiável e a causa continua em aberto. A evidência disponível não permite atribuir o atraso ao ciclo de leitura, ao estado nativo ou à apresentação visual.

**Fase 05.20 — Investigação de latência de atualização da HUD.** Pendência independente e ainda sem implementação. Quando autorizada, a investigação deverá medir o intervalo entre uma ação identificada, a mudança do estado nativo, a publicação do leitor e a exibição na HUD, preservando a implementação funcional atual. Esta fase documental deixou frequência de amostragem, hooks, caches e mecanismos de atualização intactos.

## Encerramento

Fase 05.19 encerrada. A correção do indicador de estoque da Smart Wholesale 0.4.2 passou pela validação visual em jogo nos quatro estados documentados do ProductID 73. A aprovação tem esse alcance. A retirada da última caixa do único slot atribuído, com desaparecimento da chave, tem cobertura diagnóstica e de código e ficou fora dos quatro cenários visuais desta sessão. A Fase 05.20 permanece como investigação futura.

O estado do Git foi conferido antes e depois da documentação. As alterações preexistentes foram preservadas e a entrada de versão no changelog foi atualizada para registrar o encerramento. Nenhum commit ou push foi realizado.
