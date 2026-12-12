# Changelog

## 0.4.2 — 2026-12-12

- Correção do indicador de estoque instalada e aprovada visualmente em quatro cenários
  com Cola Refrigerante (ProductID 73). O leitor preserva a capacidade de slots etiquetados
  e comprovadamente vazios quando o índice operacional os omite.
- Atraso ocasional da HUD registrado para investigação futura na Fase 05.20.
  [Validação e encerramento da correção](docs/phase-05.19.2-functional-validation-report.md).

### Entrega original da Fase 05.12

- Máximo de seis linhas; CTRL + Scroll bidirecional por linha, com limites e clamp após atualização.
- Rodapé com intervalo à esquerda, olho + ToggleKey e setas + CTRL + Scroll à direita.
- Referência de item inativo no holder deixa de bloquear a HUD após saída da ferramenta de sacola.
  Preferência manual e gates de outras interfaces preservados.
- 50 checks de HUD/estoque, 65 de sincronização, 22 de Observer e auditoria IL aprovados.
- Finalização do versionamento: BepInPlugin e log de inicialização 0.4.2;
  AssemblyVersion/FileVersion 0.4.2.0 e InformationalVersion gerado pelo SDK a partir de 0.4.2.
  Nenhuma alteração funcional após aprovação da Fase 05.12.
- [Relatório da implementação](docs/phase-05.12-hud-lifecycle-report.md) e
  [complemento de versionamento](docs/phase-05.12-versioning-0.4.2.md). Naquela entrega,
  a DLL 0.4.1 instalada foi preservada.

## 0.4.1 — preparada, não instalada

- Testes de sincronização contam invocações do executor antes da delegação e conferem
  contagem/argumentos fora do tratamento de exceções: cenários proibidos exigem zero chamadas.
- Cancelamento por geração invalida candidatos já retirados da fila; opção e validade são
  revalidadas após a leitura final, imediatamente antes da fronteira de despacho.
- SettingChanged sinaliza invalidação sem aguardar o lock longo do runtime; Stop sinaliza
  antes de aguardar o lock. Operação já iniciada não sofre rollback/retry; UIDs são preservadas.
- Regressões determinísticas de reentrada, workers, false→true e cancelamento após início.
  Fluxos de compra, HUD, estoque, Observer e padrão PhysicalPurchases=false preservados.


## 0.4.0 — 2026-12-11 — compilada, não instalada

- Compensação conservadora de compras físicas offline no Local Market: interação externa,
  HoldingInteract, gate interno, uma cadeia financeira com débito compatível em memória,
  uma Box/ProductID/UID e retornos originais completos.
- Uma chamada nativa ReduceCart com ItemQuantity existente, depois da interação externa;
  revalidação de carrinho, deduplicação por mundo/UID e pós-verificação sem retry incerto.
- Alteração externa bloqueia compensação; duas aquisições distintas podem usar somente os
  deltas próprios já verificados. Sem segunda lista, escrita de estoque, saldo ou save.
- Delivery permanece inteiramente nativo. Scanner, tablet, promoções, multiplayer e
  representações ambíguas não recebem compensação. Loading Service é independente.
- HUD 0.3.0 preservada; Observer continua opcional e sem alteração. Configuração própria
  `Synchronization.PhysicalPurchases` inicia em **false** em configuração nova e permite
  ligar somente a sincronização. Desabilitar cancela candidatos imediatamente via
  SettingChanged sem reabrir UIDs consumidas; valores existentes são respeitados pelo Bind.
- Validação automatizada e inspeção estática; instalação e teste real da0.4.0 ainda pendentes.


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
