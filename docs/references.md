# Referências e permissões

Consulta em **2026-12-11**. Disponibilidade de página não comprova compatibilidade com
**v1.7.3(236)**. Nenhum mod foi baixado/instalado, atualizado, adaptado ou incorporado.
O conector GitHub retornou erro de ferramenta indisponível; a consulta pública continuou
por web e endpoints públicos GitHub/raw. Não foram enviados dados privados do jogo.

## Referências solicitadas

| Fonte | Resultado / utilidade | Licença e compatibilidade |
| --- | --- | --- |
| [bellaouzo/SupermarketSimMods](https://github.com/bellaouzo/SupermarketSimMods) | Disponível; README descreve ports IL2CPP **1.4.2** e SmartStockOrder com rota TryAddProduct_Request em coop. Inspecionado NetworkCartUtil para comparar superfície, sem copiar implementação | API GitHub não informa licença; árvore sem LICENSE identificado. Commit consultado `c707a4d17af4f8d43bc5462a405da55fb0fcade2`. Assinatura existe localmente, sem comprovação da compatibilidade completa em 1.7.3 |
| [rowdowser/Rowdowser_SupermarketSimulator_Mods](https://github.com/rowdowser/Rowdowser_SupermarketSimulator_Mods) | Disponível; README indica pasta Managed. Shared.csproj usa netstandard2.1 e BepInEx.Core **5.4.21** | Sem licença identificada na API/árvore; commit `f887ab511fa3bce91f3df63780a39745d5548dfb`. Referência histórica, não template para o carregador IL2CPP atual |
| [Nexus 1275](https://www.nexusmods.com/supermarketsimulator/mods/1275) | Acesso falhou, incluindo tentativa tab=description; identidade não confirmada | Licença, versão e compatibilidade não verificadas; não associar arbitrariamente ao SmartScanner |
| [Nexus 1139](https://www.nexusmods.com/supermarketsimulator/mods/1139?tab=description) | Disponível na variante tab=description: **Scannable Local Market Products 1.1.0**, tempbito, atualizado 2025-10-16. Corresponde ao DLL/nome/versão local | Página diz atualização para jogo 1.1.x, não prova suporte 1.7.3. Permissões restritas: modificação/uso de assets requer autorização; nenhum código copiado |
| [Nexus 1911](https://www.nexusmods.com/supermarketsimulator/mods/1911) | Acesso falhou; identidade não confirmada | Licença/compatibilidade não verificadas; Notepad foi estudado pela cópia local MIT, sem atribuir este ID |
| [Nexus 1543](https://www.nexusmods.com/supermarketsimulator/mods/1543) | Disponível: **One Click Wholesale Purchases**, versão 1, jinxed1git, 2026-04-24. Referência de finalidade | Não existe DLL correspondente no inventário; licença não estabelecida; não foi analisado código nem comprovada compatibilidade |
| [Nexus 1482](https://www.nexusmods.com/supermarketsimulator/mods/1482) | Acesso falhou; identidade não confirmada | Licença/compatibilidade não verificadas |
| [Nexus 984](https://www.nexusmods.com/supermarketsimulator/mods/984) | Acesso falhou nas variantes testadas; correspondência não confirmada pela página primária | Não concluir identidade a partir de resultados secundários; análise técnica usa MoreDetailedTabletInventory.dll local |

Também foi tentada a página [Nexus 1218](https://www.nexusmods.com/supermarketsimulator/mods/1218)
como referência adicional, sem acesso bem-sucedido; não utilizada para afirmações técnicas.
Falha de acesso pelo mecanismo de consulta não prova remoção da página nem licença fechada.

## Documentação primária das tecnologias

| Fonte | Informação usada / limite | Licença |
| --- | --- | --- |
| [BepInEx — criação de plugin](https://docs.bepinex.dev/master/articles/dev_guide/plugin_tutorial/2_plugin_start.html) | Tutorial consultado; alvo e ponto de entrada escolhidos pelos metadados locais, pois master pode diferir de be.755 | [BepInEx](https://github.com/BepInEx/BepInEx) é projeto aberto; não copiar exemplos ou assumir API atual sem confirmação local |
| [BepInEx/Il2CppInterop](https://github.com/BepInEx/Il2CppInterop) | Contexto da interoperabilidade CoreCLR/IL2CPP; wrappers não são código-fonte original | LGPL-3.0 no projeto; somente uso das DLLs já instaladas para inspeção, não redistribuídas |
| [BepInEx/HarmonyX](https://github.com/BepInEx/HarmonyX) | Identifica família HarmonyX, detours e documentação para futura análise de patches | MIT; nenhum patch implementado |
| [Microsoft — dotnet-install](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-install-script) | Instalação sem administrador, diretório local e NoPath | Documentação oficial; SDK de fonte Microsoft, não redistribuído no repositório |
| [ICSharpCode/ILSpy](https://github.com/icsharpcode/ILSpy) | Ferramenta de decompilação/CLI; escolhida 9.1.0.7988, executada localmente | MIT; ferramenta excluída do Git |
| [K0lb3/UnityPy](https://github.com/K0lb3/UnityPy) | API load/read_typetree para metadados do PlayerSettings; parser parcial documentado | MIT; pacote e dependências somente em .tools |

URLs de API BasePlugin/ConfigFile foram tentadas mas não ficaram acessíveis; não usadas
como prova. Essas APIs foram confirmadas diretamente em BepInEx.Core/Unity.IL2CPP locais.
Licenças das tecnologias acima são do projeto-fonte; não substituem a auditoria dos termos
dos binários de terceiros caso haja redistribuição futura.

## Fontes locais

Notepad/README.md, CHANGELOG.md e LICENSE: licença **MIT**, copyright 2026 ximaxis;
versão 1.0.1; README menciona Unity 6000.3.6f1, BepInEx be.790, net6.0.
Somente Notepad.Game foi decompilado para estudo de dados; nenhuma implementação incorporada.

Demais mods: leitura estática de metadados, referências e alvos de patches; não houve
cópia/republicação de métodos, imagens ou DLLs. Licenças não identificadas permanecem
desconhecidas. Assets/código do jogo são proprietários; usados localmente para referências
de compilação/descoberta, nunca adicionados ao controle de versão.
