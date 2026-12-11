# Plano executado — Fase 01, 2026-12-11

**Objetivo:** executar a especificação fornecida, até investigação estática e build mínimo 0.0.1.
**Arquitetura:** um plugin BepInEx IL2CPP com metadados e um log; responsabilidades futuras apenas documentadas.
**Stack:** C# 10 / net6.0 conforme o carregador local; SDK 8.0.428 local para ferramentas e compilação.
**Especificação:** [product-specification.md](product-specification.md).

## Restrições

Jogo somente leitura; sem execução, instalação, saves, patches, commits, push ou fases posteriores.
O pedido detalhado já autoriza investigação, decisões técnicas e preparação do projeto.
Não há necessidade de nova aprovação para realizar a fundação especificada.
O diretório estava vazio e sem Git; trabalhar nele preserva o destino explicitamente solicitado.

## Etapas e verificação

- [x] Auditar Windows, ferramentas, arquivos, versões e permissões por leitura real.
- [x] Inspecionar metadados e chamadas dos mods sem executá-los; não reutilizar implementações.
- [x] Mapear assinaturas, distinguir confirmação estática de comportamento inferido.
- [x] Consultar referências públicas e registrar acessos malsucedidos/licenças.
- [x] Preparar SDK e ferramentas locais; documentar instalação e limitações.
- [x] Criar projeto com referências parametrizadas e plugin de inicialização somente.
- [x] Compilar Debug/Release, verificar metadados/saída, erro sem GameDir e determinismo.
- [x] Revisar documentação, ignorados, integridade dos arquivos e entregar limitações.

## Foco de revisão

Não confundir void Purchase com sucesso; caixas físicas com equivalentes em unidades;
DLL presente com plugin carregado; assinatura interop com corpo nativo;
build aprovado com teste em jogo. Não há lógica funcional nesta fase que justifique
projeto de testes unitários; as verificações são de infraestrutura e metadados.

## Registro final

Debug e Release passaram sem avisos/erros; duas reconstruções Release deram SHA-256 igual;
build sem GameDir falhou como esperado; IL de Load contém apenas acesso a Log e LogInfo.
40 arquivos selecionados conservaram seus hashes. Links Markdown locais sem quebras;
sem arquivos autorais vazios, identificadores pessoais na documentação, staging ou remoto.
Revisão independente de projeto/scripts/mapa não encontrou achados críticos/importantes.
O relatório final foi concluído depois dessa revisão e conferido pelo coordenador contra
as saídas de verificação. Não houve testes em execução do jogo.
