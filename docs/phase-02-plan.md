# Fase 02 — plano de execução 0.1.0

Especificação: pedido Fase 02 fornecido pelo usuário, complementando product-specification.md.
O visual já está aprovado e o pedido autoriza implementar, instalar somente nossa DLL e iniciar
o jogo. Não há autorização para compras, movimentação de estoque, alteração de terceiros,
commits ou avanço para sincronização. Preservar a fundação e seus diagnósticos.
Executar no diretório solicitado: repo sem commits e com fundação não versionada; worktree
exigiria commit não autorizado. Não criar branches/checkouts que omitam os arquivos existentes.

## Decisões

- uGUI/TMP próprio, lado esquerdo central, sem clonar relógio/Customer Counter/Notepad.
- Polling 350 ms na thread Unity; fontes/sprites nativos, sem Harmony nem dependências de mods.
- Ler cada par de cada dicionário de ProductInCarts; agregar por ID, ordenar ID ascendente
  porque ordem de enumeração do dicionário não é contrato confiável de inclusão.
- Comparar soma com GetAllProductBoxCountInCart; suprimir quantidades se divergirem.
- Não exibir estoque/capacidade sem validação real; mostrar traço neutro nessa coluna.
- F8 configurável após busca em bindings nativos/configs; confirmar conflitos em jogo.
- Scroll discreto sem capturar input do jogo: ciclo de páginas pelo mesmo atalho com Shift
  quando necessário; nenhuma combinação escolhida para modificar produtos.
- Apenas projeções transitórias; nenhuma escrita em carrinho, saldo, estoque ou save.

## Tarefas / evidências

- [x] Ler contexto; preservar logs/hash de mods/configs; inspecionar loading service e novas APIs.
- [x] Escrever testes reais para agregação completa, ordenação, remoções, inválidos, overflow,
  comparação de snapshots e visibilidade; observar falha antes da implementação.
- [x] Implementar projeção de dados e controller de ciclo de vida; fallback seguro em falhas.
- [x] Implementar layout aprovado com linhas reutilizadas, recursos nativos e atalho.
- [x] Compilar Debug/Release e executar testes; revisar referências e ausência de mutações.
- [x] Instalar exclusivamente a DLL inicial; iniciar jogo e verificar carregamento por log.
- [ ] Substituir pela revisão final com jogo fechado e validar seu carregamento.
- [x] Preparar testes com participação do usuário; registrar pendentes sem aprovação fictícia.
- [x] Revisão independente e documentação final; manter escopo na 0.1.0.

Revisão encontrou três problemas de recuperação de UI/recursos; corrigidos, com regressões
de fallback nos testes. 13 checks passaram e contrato Cecil somente leitura passou.
Os arquivos históricos/diagnósticos da fundação foram preservados. Testes em jogo e troca final
da DLL dependem do fechamento da sessão atual pelo usuário; não automatizar seu encerramento.

## Foco de revisão

Quantidades agregadas entre vários registros; dados antigos após troca de sessão;
erro parcial de leitura não virar zero/carrinho limpo; ocultação manual persistir após
mudanças; instabilidade da UI não derrubar Update nem alterar o jogo.
