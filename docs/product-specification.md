# Especificação do produto

Fonte: solicitação detalhada da Fase 01 fornecida pelo usuário. Referência visual já aprovada.

Atualização autorizada Fase 02: desenvolver HUD 0.1.0 somente de leitura, sprites/localização,
atalho e instalação exclusiva da DLL própria para validação. Sincronização de compras é
opcional ao produto e **não deve ser implementada na Fase 02**. Estoque/capacidade podem
permanecer indisponíveis se não validados. Regras históricas de Fase 01 abaixo não proíbem
as ações explicitamente autorizadas na Fase 02. Sem compras/estoque por automação.

## Objetivo e limites

Smart Wholesale é um mod independente de Quality of Life para compras presenciais nos
atacadistas de Supermarket Simulator. O carrinho nativo é a única fonte de verdade.
O scanner nativo ou SmartScanner continuam responsáveis pela edição manual.
Não criar lista paralela, persistência de compras, editor, cadastro, banco ou API externa.
O mod deve funcionar sem SmartScanner e preservar a experiência original.

Nesta fase: investigar, preparar ambiente, documentar arquitetura e compilar plugin mínimo
`0.0.1`. Proibidos HUD funcional, leitura/manipulação efetiva do carrinho, patches Harmony,
sincronização, execução do jogo e instalação da DLL. O código tem somente metadados e log.

## Comportamento futuro

- Ler produtos por ID interno; nunca agrupar por nome, marca ou texto traduzido.
- Mostrar sprites originais e nomes localizados, com suporte a português/inglês.
- Mostrar caixas no carrinho e caixas atuais/capacidade física do armazém.
- Atualizar quando o carrinho mudar; exibir/ocultar por atalho configurável.
- Descontar somente compras presenciais efetivamente concluídas, limitando a zero.
- Não adicionar itens ausentes, duplicar descontos, confundir movimentação com compra,
  processar cancelamentos/insuficiência de saldo ou descontar delivery novamente.
- Tratar compras de várias caixas e efeitos locais/de rede com autoridade validada.

## HUD aprovada

```text
┌────────────────────────────────────────┐
│  🛒 Lista de compras                25  │
│ ────────────────────────────────────── │
│ [sprite] Cenoura          9x      (0/8) │
│ [sprite] Cebola           4x      (2/6) │
│ [sprite] Alho             3x      (1/4) │
│ [sprite] Batata           5x      (3/8) │
│ [sprite] Tomate           2x      (2/4) │
│ [sprite] Banana           2x      (0/2) │
└────────────────────────────────────────┘
```

Os nomes são ilustrativos; produtos usam seus recursos nativos. Cabeçalho = total de caixas.
Colunas = sprite, nome localizado, quantidade no carrinho, estoque/capacidade em caixas.
Uma caixa parcialmente cheia continua sendo uma caixa física. Capacidade não pode ser
obtida simplesmente dividindo unidades por unidades nominais de uma caixa.

Extremo esquerdo; fundo `#303238` semitransparente; cantos discretos; texto branco;
divisor `#55575C`; vazio `#FF9167`; existente `#89D6A2`. Tipografia semelhante à nativa,
quantidades à direita, altura máxima adaptada à resolução/proporção e rolagem discreta.
Sem botões, formulários ou outros editores. Reutilizar visual nativo quando conveniente;
não forçar clonagem de hierarquias complexas. Reservar espaço para relógio/Customer Counter/Notepad.

## Critérios de evidência e aceite

**Confirmado:** evidência direta em arquivo/metadado/código compatível; indicar se apenas estática.
**Inferido:** indícios coerentes, comportamento ainda não observado.
**Não identificado:** não existe ponto confiável estabelecido.
Um método interop existente não comprova sucesso de transação ou ordenação de callbacks.
O build comprova infraestrutura; carregamento/funcionamento exigem validação posterior autorizada.

Game/mods/configurações/saves somente leitura; sem Docker, Unity Editor, VS completo,
telemetria, alterações globais, commits, push, remoto ou execução das fases futuras.
