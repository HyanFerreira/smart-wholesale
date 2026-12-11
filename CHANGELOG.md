# Changelog

## 0.3.0 — 2026-12-11

- Estoque físico/capacidade na coluna reservada, por UID e soma das capacidades nativas dos
  slots únicos etiquetados; caso real de referência tomate 7/8, sem regra especial por ID.
- Publicação conservadora por produto: inconsistência, duplicidade, falta de atribuição ou
  categoria não suportada produz `—`; excesso aparece sem clamp e com aviso.
- Amostragem em 2 s independente de alteração no carrinho e da opção de detalhes de log;
  falha/reset descarta dados antigos. Caixas parciais contam uma; conteúdo não entra no cálculo.
- Leitura da tupla nativa não confiável removida. Sem compras, patches ou mutações de estoque.
- Verde/laranja/neutro no texto existente; largura 374, fontes, sprites e gates preservados.
- 42 testes puros, compilação Debug/Release, contrato estático e revisão independente.

Funcionamento da 0.3.0 aprovado pelo usuário após instalação e inicialização manual.
Categorias e cenários específicos ainda não conferidos individualmente seguem no relatório.

## 0.2.0 — 2026-12-11

- Largura reduzida 15% (440 → 374), colunas ajustadas e nomes com ellipsis, preservando
  fontes, sprites, margens, transparência, altura, rolagem e gates aprovados da 0.1.1.
- Instrumentação temporária e somente leitura de racks, atribuições, dados/identidades de caixas
  e capacidade nativa; amostras a cada 2 s e logs por mudança, com limites de trabalho/detalhes.
- Candidatos distinguem posições vazias/sem etiqueta e inconsistências, sem divisões de unidades
  ou peso, sem duplicar referências e sem limitar artificialmente estoque à capacidade.
- Valores reais de armazém **ainda não liberados**: `—` preservado até validação manual combinada.
- 30 testes puros, builds Debug/Release e contrato estático de leitura/versionamento.

Nenhum patch de compra, alteração de carrinho, gasto, movimentação ou início automático do jogo.

## 0.1.1 — 2026-12-11

- HUD ancorada no topo esquerdo, com margens esquerda/superior de 18 unidades de UI.
- Ocultação contextual por objeto no holder do jogador local e estados nativos de
  scanner/tablet, janela do carrinho, computador e roda de ferramentas.
- Preservados os gates de foco/pausa/menu/cursor e a preferência manual de F8.
- Retorno ao contexto livre força leitura atualizada antes de reexibir.
- 17 testes aprovados, incluindo regressões de bloqueio e 64 combinações de visibilidade.
- Nenhuma mudança na leitura do carrinho, estoque/capacidade ou sincronização de compras.

Novos estados nativos/posicionamento ainda requerem validação em jogo pelo usuário.

## 0.1.0 — 2026-12-11

- HUD própria uGUI/TMP à esquerda com sprites e nomes nativos, total e caixas por produto.
- Leitura completa de ProductInCarts, agregação por ID, atualização a cada 350 ms e linhas reutilizadas.
- Ocultação automática em vazio/menus, preferência manual, F8 configurável e Shift+atalho para rolagem.
- Escala e altura responsivas, limites de resolução e fallback seguro de recursos/quantidades.
- Indicador de armazém indisponível até validação física; nenhuma sincronização automática.
- Testes puros, verificação estática de APIs somente de leitura e carregamento inicial em BepInEx.
- Investigação detalhada do Loading Service instalado, sem copiar/modificar suas implementações.

Testes visuais/funcionais de produtos reais pendentes; estado de instalação/reinício no relatório.

## 0.0.1 — 2026-12-11

- Auditoria estática do ambiente Windows, instalação IL2CPP, carregador e mods presentes.
- Documentação de produto, arquitetura, integrações, evidências, referências e riscos.
- SDK e ferramentas de inspeção locais, excluídos do Git.
- Plugin BepInEx mínimo com metadados e log; referências locais parametrizadas.
- Compilação local; nenhuma instalação ou validação em execução.

HUD e sincronização de compras ainda não implementadas.
