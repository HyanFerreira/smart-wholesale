# Fase 05.5 — especificação da sincronização do carrinho

Data: 2026-12-11, America/Sao_Paulo. **Proposta técnica, ainda não aprovada para implementação.**
Base: Smart Wholesale 0.3.0; Observer independente 0.1.0. HEAD de referência:
`f8b342593b72b66146b025c6511d02b9c9a30285`.

## 1. Resumo executivo

**Sustentada por experimentos:** a rota presencial offline observada produz uma caixa e
uma cobrança, mas não reduz persistentemente o produto listado. Cenoura169 permaneceu9,
total35; tomate187, ausente, não foi adicionado. Isso justifica projetar uma compensação
limitada, sem afirmar que todo caminho do jogo precisa dela.

**Inferida — recomendação:** consolidar uma aquisição por tentativa/UID; confirmar uma
cadeia completa de gate, pagamento, caixa e retorno normal; depois revalidar o carrinho
nativo e chamar **uma única vez** `CartManager.ReduceCart(itemNativo, SalesType.PRODUCT)`.
A HUD permanece lendo exclusivamente os dados nativos. Transporte não é requisito.

**Comprovada por código/IL — descoberta desta fase:** `MoneyTransition` pode recusar um
débito e retornar normalmente. Portanto, retorno normal de Spend/ApplyTransaction, mesmo
com caixa gerada, não prova sozinho o pagamento. Existe leitura simples de saldo no campo
`SaveManager.Progression.Money`; sua futura comparação complementará a cadeia financeira.
Não foi lido saldo da sessão aberta nem executado getter no processo do jogo.

**Pendente de validação:** classificador físico versus scanner, observação do débito em
memória, cobertura das mutações do carrinho e escrita nativa ponta a ponta. O desenho é
viável para um protótipo autorizado, mas **não constitui liberação da sincronização**.
Com as lacunas atuais, a versão instalada deve continuar sem compensação.

### Alternativas avaliadas

| Alternativa | Avaliação | Classificação da decisão |
| --- | --- | --- |
| Descontar no Postfix de Purchase, somente por retorno normal | Rejeitada: retorno void também acontece sem aquisição; pagamento pode ser recusado; outros postfixes podem alterar a lista | Comprovada por código/IL para os caminhos; Inferida para a rejeição arquitetural |
| Descontar no spawn ou na notificação/flag do Loading Service | Rejeitada: spawn não é pagamento, transporte pode falhar; flag não contém produto/UID | Comprovada por código/IL; Inferida para a decisão |
| Consolidar cadeia causal e executar uma compensação adiada, condicional e verificada | Recomendada: separa aquisição, transporte e mutação; permite reconhecer alterações concorrentes | Inferida; Pendente de validação em execução |

A escolha é uma **recomendação deste documento**, não uma decisão já aprovada pelo usuário.
Não há implementação, novo projeto, dependência instalada ou alteração de versão nesta fase.

### Legenda das decisões

| Classificação | Significado neste documento |
| --- | --- |
| Comprovada por código/IL | Corpo gerenciado, metadados ou instruções x64 examinados offline; não prova execução de um ramo |
| Comprovada em execução | Eventos concretos das capturas preservadas, dentro da cobertura descrita |
| Sustentada por experimentos | Conclusão delimitada pelas duas experiências e pelos relatos visuais independentes |
| Inferida | Escolha de arquitetura proposta, com justificativa; não é contrato do jogo |
| Pendente de validação | Evidência/teste ainda necessário; não substituir por estimativa |

As classificações são locais a cada afirmação. Um método existente e um desenho que o usa
podem ter classificações diferentes. Instruções x64 são chamadas de código nativo, não de
IL C# original; os wrappers IL2CPP normalmente contêm apenas `runtime_invoke`.

## 2. Evidências utilizadas

Foram consultados os documentos obrigatórios completos: [investigação05](phase-05-sync-investigation.md),
[Observer05.1](phase-05.1-observer-report.md), [instalação05.2](phase-05.2-report.md),
[tomate05.3](phase-05.3-purchase-audit.md), [cenoura05.4](phase-05.4-cart-purchase-audit.md),
[mapa de integração](integration-map.md) e [arquitetura](architecture.md).
Os estados históricos “pendente” de05.1/05.2 são atualizados pelas evidências posteriores,
sem reescrever os relatórios anteriores.

Fontes do principal: Plugin, CartReader, CartSnapshot, HudBehaviour, ShoppingHud,
WarehouseReader e regras auxiliares de layout/visibilidade/estoque. Fontes relevantes do
Observer: Plugin/Targets, Hooks, NativeRead, ObserverRuntime e TraceCore. A produção0.3.0
não possui hooks de compra; o Observer limita captura/log e nunca conclui compras sozinho.

**Comprovada em execução — capturas preservadas, hashes reconferidos nesta fase:**

| Ref. | Evidência local | SHA-256 |
| --- | --- | --- |
| E1 | `artifacts/phase05-2/LogOutput-first-purchase-20261212T001700Z-477bf1f6d1914adaa0f2d60dbe2fca55.log`, 187.189bytes | `B96270AD7AED0A625FC831023258EE5369ED8972C3CECACE3D581B1D0E02DE0F` |
| E2 | `artifacts/phase05-4/LogOutput-second-purchase-20261212T002512Z-fe4123652d0b4818abb11a96e1959f26.log`, 206.200bytes | `A48B6440525DA65A9724F1023D69E55C8C52FB7F04A6D0C68DD7250BE9121EA5` |

E1 é prefixo integral de E2 conforme05.4. Referências de linhas abaixo usam essas cópias.
Os relatos das imagens vêm dos valores fornecidos pelo usuário; não se atribui às imagens
uma inspeção de pixels nova ou identificadores técnicos não informados.

| Experimento | Vínculos comprovados na captura | Carrinho e observação independente |
| --- | --- | --- |
| Tomate187, tentativa189 | E1:1095–1111; Interact184 → Purchase189 → gate192; Spend195 → Apply197; Spawn201 → UID652; Interact204 encontra a mesma Box/Data | Ausente antes/depois; total35. Float15.366757 e débito visual15,37 |
| Cenoura169, tentativa214 | E2:1112–1128; Interact209 → Purchase214 → gate217; Spend220 → Apply222; Spawn226 → UID653; Interact229 encontra a mesma Box/Data | Registro r4, FirstItemID169,9→9; total35. Float5.0941434 e débito visual5,09 |

Mesma sessão `ac973e541a674f458e378f19465d6bba`, epoch4, thread1; CartData
`0x172AF8247C0`. Os snapshots das compras são completos, sem perdas declaradas. Os21
alvos têm registro no startup de E2:80–162; registro não significa exercício de cada alvo.
Não foram observadas chamadas de redução/remoção nessas compras. Offline: connected=False;
ViewId ausente não é UID nem zero confirmado. `correlation=INFERIDO` e
`purchaseConclusion=NAO_IDENTIFICADO` são semântica deliberada do Observer.

**Comprovada por código/IL — fontes estáticas:** `artifacts/phase05/game-signatures.txt`,
`native-wrappers.il.txt`, `native-disassembly.txt`, `native-xrefs.txt` e ILs preservados de
Loading Service, Scannable, SmartScanner, Notepad e Customer Counter. Inspeção adicional
offline, com o disassembler existente, preservada em `artifacts/phase05-5/`:

- `native-read-and-reduce.txt`: getters de saldo/carrinho, ReduceProduct e FirstItemCount.
- `native-money-and-singletons.txt`: MoneyTransition e corpos compartilhados dos singletons.
- `money-field-accessors.il.txt`: acessores gerados de Progression/Money e `_cachedMoney`.
- `native-money-setter.txt`: escrita nativa de saldo, somente decodificada, nunca chamada.

Binários de referência da investigação05: GameAssembly SHA
`B24E369FFE86433C198672A5E7A856D7C993BD941D5DB0F8EEDBFD2A4B66DC45`, interop
Assembly-CSharp `7B02586E028541DB4A793D22C8C82246831A644BC7A34253B85E42300951BA33`.
RVAs abaixo valem para essa versão; não são endereços para patches por offset.
Mapas de referências são incompletos: ausência no cache não prova ausência de chamada.

**Escopo desta leitura:** nenhum acesso ao `LogOutput.log` ativo, à memória do processo ou
a arquivos de save. O jogo aberto não foi controlado. Evidências anteriores não foram alteradas.

## 3. Fluxograma da compra

**Comprovada por código/IL e Comprovada em execução:** sequência local até o retorno de
Purchase, nas duas experiências. **Inferida:** nós de confirmação e compensação futuros.

```mermaid
flowchart TD
    A[Interact físico externo] --> B[Gate externo e entrada de Purchase]
    B --> C{Gate interno verdadeiro?}
    C -->|Não| R[Rejected: não sincronizar]
    C -->|Sim| D[Spend contém ApplyTransaction]
    D --> E[Conferir pagamento local no contexto]
    E --> F[SpawnBoxLocalMarket retorna Box]
    F --> G[ProductID compatível e UID positivo]
    G --> H[Interact interno com a caixa]
    H --> I[Purchase retorna normalmente]
    I --> J{Todas as evidências consistentes?}
    J -->|Não| X[Inconclusive: não sincronizar]
    J -->|Sim| K[AcquisitionConfirmed]
    K --> L[Aguardar fechamento externo e próximo frame Unity]
    I -.-> T[Loading Service tenta transporte independente]
    T -.-> V[Veículo recebe ou transporte falha]
    L --> M{Carrinho atual e contexto continuam seguros?}
    M -->|Não| N[Sem compensação]
    M -->|Sim| O[Reservar UID e chamar ReduceCart uma vez]
    O --> P[Reler e verificar o resultado nativo]
```

**Comprovada por código/IL:** HoldingInteract chama o gate em RVA0x6CAE71 e Purchase em
0x6CAE8E. Purchase revalida em0x6CB4E8, despacha Spend, chama o factory em0x6CB5FA,
define a interação e chama Interact em0x6CB829. Há delegados posteriores. Factory0xB746C0
gera UID offline e associa BoxData. O fluxo financeiro antecede o spawn; falha posterior
não tem rollback de compra comprovado. Nunca tentar corrigir dinheiro/caixa nesta integração.

**Inferida:** Interact interno é um filho da tentativa corrente, não inicia tentativa nova.
Uma compra requer entrada própria em Purchase. Mesmo isso só inicia uma tentativa, não
um desconto. Spawn fora desse contexto, pegar caixa existente e notificação são insuficientes.

## 4. Máquina de estados proposta

**Inferida — todos os estados e transições desta seção são projeto futuro.**

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> PurchaseAttempt: entrada elegível em Purchase
    PurchaseAttempt --> GatePassed: gate interno true
    PurchaseAttempt --> Rejected: gate false
    GatePassed --> FinancialOperationObserved: cadeia financeira completa
    FinancialOperationObserved --> BoxGenerated: uma Box consistente
    BoxGenerated --> PurchaseReturnedNormally: saída normal de Purchase
    PurchaseReturnedNormally --> AcquisitionConfirmed: contrato completo
    AcquisitionConfirmed --> PendingCartSynchronization
    PendingCartSynchronization --> DispatchReserved: revalidação permite
    PendingCartSynchronization --> Skipped: ausente ou mudança externa
    DispatchReserved --> Dispatching: chamada única
    Dispatching --> Synchronized: pós-estado exato
    Dispatching --> OutcomeUnknown: falha ou pós-estado inesperado
    PurchaseAttempt --> Inconclusive: contexto incompleto
    GatePassed --> Inconclusive: financeiro não comprovado
    FinancialOperationObserved --> Inconclusive: caixa inválida
    BoxGenerated --> Inconclusive: saída ausente ou contexto perdido
    PendingCartSynchronization --> Inconclusive: troca de contexto
```

`FinancialOperationObserved` indica a cadeia observada; seu campo `debitVerified` é
obrigatório para `AcquisitionConfirmed`. Não promover o estado só pelo nome da chamada.
Flags de evidência são monotônicas dentro da tentativa; sequência inesperada invalida,
não retrocede para reutilizar sinais. Gate externo anterior não substitui o gate interno.

| Estado terminal | Significado operacional |
| --- | --- |
| Synchronized | Uma chamada foi feita e seu pós-estado foi verificado |
| Skipped | Aquisição identificada, mas nenhuma compensação foi necessária/segura; registrar motivo |
| Rejected | Gate rejeitado e nenhum conjunto contraditório de pagamento/caixa; zero mutações |
| Inconclusive | Falta/confusão de evidência; não afirmar que não houve compra; zero mutações |
| OutcomeUnknown | Chamada de redução já tentada, resultado incerto; UID consumido, sem retry |

O diagrama mostra os caminhos principais; qualquer estado não terminal pode virar
Inconclusive por falha, limite, troca de mundo ou autoridade incerta. Rejeição acompanhada
de débito/spawn contraditórios também é Inconclusive, nunca compensação parcial.

## 5. Critério de confirmação de aquisição

**Inferida / Pendente de validação — contrato estrito inicial, cumulativo:**

1. Sessão offline comprovada, mundo estável, thread Unity conhecida; hooks essenciais
   disponíveis, sem captura funcional perdida. Compra física ordinária, comprador local
   PlayerPurchaser identificado; nenhuma entrada de scanner/tablet/delivery/remota.
2. Purchase tem um contexto novo e não reentrante, dentro de Interact físico externo
   que já existia antes de Purchase. Mesmos PurchasableProduct/ProductSO/ProductID e
   comprador em toda a cadeia. Validar a ligação de componentes ao mesmo jogador; não
   comparar ponteiro de PlayerInstance com ponteiro de PlayerPurchaser como se fossem iguais.
3. Gate **interno** retorna true e o original foi executado. False, resultado alterado
   com original pulado ou hook indisponível não é confirmação.
4. Exatamente um Spend contém exatamente um ApplyTransaction do mesmo comprador e custo
   finito positivo, sem RPC. Ambos têm entrada/saída normal e original executado. A evidência
   de débito descrita abaixo também precisa concordar; uma segunda cadeia é ambiguidade.
5. Exatamente um SpawnBoxLocalMarket no contexto retorna Box/Data válidas, mesmo ProductID,
   UID bruto positivo. Não gerar UID, chamar getter que cria UID ou substituir UID por ViewId.
   O Interact interno, se capturado, deve concordar na identidade; ausência/perda desse
   trecho conhecido bloqueia o primeiro escopo até validar uma rota equivalente.
6. Purchase retorna normalmente com original executado; todos os escopos filhos fecharam
   em ordem, sem troca de identidade/sessão/frame no corpo síncrono. Não exigir que a Box
   ainda esteja na mão ou no veículo ao retornar: guardar os valores capturados no spawn.
7. Fechar também a interação externa normalmente antes de autorizar o despacho. Seu
   fechamento é proteção de contexto/compatibilidade, não recibo financeiro adicional.

**Sustentada por experimentos:** o conjunto, com débito visual independente, identifica
as duas aquisições locais concretas. **Pendente de validação:** reproduzir esse débito em
um classificador automático e validar casos negativos. O contrato acima é suficientemente
forte como proposta offline verificável, mas a sequência dos hooks atuais, sozinha, ainda
não fornece todas as suas condições. Não promover retrospectivamente os logs a recibos novos.

### Saldo: getter seguro e limitação financeira encontrada

**Comprovada por código/IL:**

| Leitura / corpo | Resultado da inspeção e uso proposto |
| --- | --- |
| MoneyManager.CachedMoney, RVA0x5EDC30 | `movss` de `[this+0x28]` e `ret`; sem escrita/chamada. É cache, não prova de saldo offline atual |
| MoneyManager.Money, RVA0x742010 | Conectado lê cache; offline resolve SaveManager/Progression e lê Money. Não é getter puramente de campo: envolve singleton e inicialização |
| PlayerPurchaser.Money, RVA0x6CAA80 | Resolve MoneyManager e encaminha a Money; mesma ressalva |
| SaveManager.Progression e ProgressionContainer.Money | Acessores gerados leem campos via offset IL2CPP; Money termina em `ldobj Single`, sem setter, transação, arquivo ou callback. Progression apenas obtém wrapper do objeto existente |
| MoneyTransition, RVA0x741D60 | Com débito negativo e saldo insuficiente para SUPPLY_COSTS, pode sair em0x741E6F sem chamar set_Money; zero também não altera. No ramo offline aceito: lê Money em0x741E1E, soma delta e chama setter em0x741E30 |
| MoneyManager.set_Money, RVA0x742130 | Ramo offline grava Progression.Money em0x742280; não foi executado pela auditoria |

Logo existe acesso somente de leitura ao saldo **já carregado em memória**. Isso não
autoriza ler arquivo de save. O acesso deve partir de referência existente e confirmada,
sem invocar singleton para criar/procurar/inicializar objetos ausentes. A inspeção de
singleton compartilhado0x15E45D0 mostra resolução e escrita de cache; não é permitido
chamá-lo indiscriminadamente e anunciar ausência absoluta de efeitos colaterais.
Se não for possível resolver a instância existente com segurança, saldo é indisponível.

**Inferida — reforço obrigatório do critério financeiro da primeira versão:** capturar
Progression.Money imediatamente antes/depois de ApplyTransaction, da mesma Progression;
observar uma MoneyTransition filha com delta `-cost`, tipo SUPPLY_COSTS=2, original executado
e saída normal. Exigir `saldoDepois` compatível com a operação float nativa
`saldoAntes + (-cost)` e saldo efetivamente menor. Usar tolerância em ULP da precisão Single,
limitada/documentada por testes, nunca arredondamento visual em centavos como identidade.
Não admitir outro movimento financeiro ou troca de Progression nesse intervalo. Sem
essa captura ou com conflito, `debitVerified=false` e Inconclusive.

Essa comparação é evidência **complementar**, obrigatória para fechar esta lacuna específica,
sempre combinada com tentativa, comprador, gate, Box/UID e retorno de Purchase. Não é o
detector da compra nem prova universal contra mods que falsifiquem dados. Hook adicional
em MoneyTransition e acesso ao saldo ainda não existem no Observer0.1.0; não alterá-lo
nesta fase. Na futura implementação seriam observação própria do principal.
Nenhuma chamada artificial a MoneyTransition, Spend, gate ou setter será usada para “conferir”.

**Aquisição versus transporte — Inferida:** falha/cheio/distância do veículo não invalida
pagamento/Box confirmados. A notificação e a flag do serviço não entram no predicado.
Se uma exceção de transporte impedir o fechamento normal da cadeia, a compra pode ter
ocorrido, mas a integração fica inconclusiva; não inventar sucesso nem tentar reembolso.

## 6. Estratégia de correlação por UID

**Inferida — registro transitório por tentativa:**

| Campo | Regra |
| --- | --- |
| SessionId | GUID do coordenador ao carregar plugin; não reutilizar SessionId do Observer |
| WorldEpoch | Geração do mundo/save confirmado; nunca inferir pelo relógio ou pelo ProductID |
| ContextGeneration | Invalida candidatos na troca de cena/player/CartData ou falha de contexto |
| AttemptId / CallId / ParentId | Sequência local monotônica, token próprio por entrada e árvore síncrona por thread |
| ProductID / productPointer | ID nativo e instância de PurchasableProduct/ProductSO; não nome localizado |
| buyerPointer / playerPointer | Tipos separados; ligação local de componentes validada |
| Box / BoxData / UID | Valores do retorno do factory; UID bruto positivo, ProductID compatível |
| CartManager / MarketShoppingCart / CartData | Identidades do carrinho e componente, capturadas antes e revalidadas antes da escrita |
| ItemQuantity / FirstItemID / SalesType | Identidade do registro atual, primeiro ID e categoria exata; mapping da seção9 |
| snapshot / mutationRevision | Pares completos, identidades e revisão local de mutações; não são uma lista autoritativa |

Chave de aquisição: **(SessionId, WorldEpoch, UID)**. ProductID, comprador e tentativa são
atributos de consistência, não componentes que permitam reduzir de novo a mesma UID com
outra tentativa. UID repetido com outro produto/caixa/comprador incompatível é conflito.
Pointer sozinho é reciclável; ViewId não substitui UID nem demonstra autoridade offline.
Não há persistência no save, arquivo de compras, comunicação ou correlação entre máquinas.

**Inferida — escopo físico:** observar Interact externo antes da entrada de Purchase e
validar a rota física nativa, comprador e estados de scanner/tablet. No Scannable conhecido,
Update chama Purchase diretamente e Interact depois; o Interact interno da própria compra
não satisfaz o requisito de ancestral externo. Atenção: o Scannable desativa o scanner
antes de chamar Purchase; olhar apenas `scanner.Enable=false` seria insuficiente.
**Pendente de validação:** fechar o discriminador por entrada física nativa (HoldingInteract)
e estado anterior, sem stacktrace heurística ou dependência do GUID de outro mod. Se essa
proveniência não puder ser comprovada, a tentativa inteira fica fora do escopo.

**Inferida — início exato da observação:** capturar o baseline completo e a revisão de
mutações na entrada elegível do **Interact físico externo, antes de HoldingInteract e
dos gates**, e carregá-los sem substituição até o despacho. Purchase cria AttemptId, mas
herda esse baseline; não recapturar ali como se fosse o início da compra. Uma redução
durante gate/HoldingInteract ou em outro Prefix de Purchase precisa invalidar o candidato,
mesmo que a quantidade permaneça estável de Purchase em diante. Conferir a ordem dos
prefixes na entrada externa: se um prefix mutante puder preceder a captura sem evidência
completa da mudança, o baseline não está assegurado e a tentativa fica bloqueada. Não
declarar que prioridade Harmony, sozinha, cobre patches desconhecidos.

## 7. Estratégia de deduplicação e limites

**Inferida — política de no máximo uma chamada por UID:**

- Consolidar sinais dentro da tentativa. Prefix/Postfix, Spend/Apply, Interact filho e
  Box/NetworkBox não geram aquisições independentes. Spawn sem tentativa elegível não entra.
- Reservar a UID no ledger **antes de entrar na chamada nativa de redução**, na thread Unity.
  Qualquer reentrada vê DispatchReserved/Dispatching e não despacha outra vez.
- Depois que a chamada foi tentada, UID permanece consumida inclusive em exceção, retorno
  com original pulado ou pós-estado desconhecido. Não repetir para tentar “completar”.
- Repetição de tentativa/UID terminal, inclusive Skipped, não reabre compensação. Produto
  ausente na compra não poderá ser descontado se for adicionado depois.
- Tentativas com UIDs distintos do mesmo produto são legítimas e não se deduplicam por
  produto, custo, frame ou tempo. Duplicação/confusão não se resolve somando quantidades.

Isso garante **no máximo uma invocação nossa por caixa no mundo reconhecido**, não entrega
“exatamente uma” sob toda falha externa. Exatamente um decremento é o resultado exigido e
verificado no caminho bem-sucedido; falha ambígua pode deixar zero, nunca autoriza retry cego.
Não é possível prometer exatamente uma alteração global sem transação/idempotência nativa.

**Inferida — limites iniciais propostos, a medir:** até16 candidatos pendentes, profundidade16
na thread principal, snapshots completos até128 registros/512 pares e ledger até4096 UIDs
por mundo. Não guardar wrappers nativos em candidatos: apenas valores gerenciados/identidades;
resolver ItemQuantity existente novamente no despacho. Esgotamento não publica snapshot parcial.

| Fronteira / limite | Ação proposta |
| --- | --- |
| Frame diferente durante corpo síncrono, saída faltante, ordem inválida ou idade acima de5s | Inconclusive; invalidar contexto, sem herdar sinais na próxima compra |
| Candidato esperando despacho acima de5s, pausa/carregamento ou fila cheia | Cancelar compensação pendente; registrar razão, sem efeito tardio ao voltar |
| Ledger4096 cheio | Suspender novas compensações nesse mundo; manter UIDs existentes; sem LRU/expiração temporal que permita replay |
| Mudança de CartData/componente/player no mesmo mundo | Invalidar fila/escopos e renovar ContextGeneration; **preservar ledger de UIDs** |
| Troca de cena sem fronteira de mundo/save comprovada | Invalidar fila e suspender até revalidar contexto; não limpar dedupe só por sceneHandle |
| Clear/ApplySaveData e entrada de mundo/save comprovadas | Cancelar contexto anterior, renovar WorldEpoch e ledger; não ler/gravar conteúdo do save |
| Unload | Parar coordenador, descartar recursos e remover somente patches próprios |

Usar gerações separadas evita que trocar CartData torne uma UID já consumida reutilizável.
Fronteiras ambíguas suspendem sincronização; não criar uma sessão artificial para contornar
saturação ou incerteza. Reinício de plugin não deve processar caixas já existentes: somente
novas tentativas elegíveis integralmente observadas. Hot reload no meio de compra fica bloqueado.

## 8. Escolha da operação nativa de redução

**Comprovada por código/IL:**

| Operação | Semântica e encadeamento encontrados |
| --- | --- |
| CartManager.ReduceCart(ItemQuantity, SalesType), RVA0xAD7590 | Lê MarketShoppingCart do componente e encaminha por salto em0xAD75A4 para ReduceProduct; não recebe UID nem recibo |
| MarketShoppingCart.ReduceProduct, RVA0xAE0780 | Seleciona lista por SalesType; resolve CartData; percorre registros; compara FirstItemID em0xAE096C/0xAE0981; decrementa FirstItemCount em1 em0xAE0994/0xAE099D |
| Ramo de count positivo | UpdateTotalPrice em0xAE09B9; atualiza linha SalesUIElement em0xAE0A62; UpdateTotalPrice chama UpdateUI em0xAE351D |
| Ramo count<=0 | Chama RemoveProduct em0xAE0B6A, com remoção da linha e atualização nativas |
| ReduceProductNetwork, RVA0xAE03C0 | Caminho separado de decremento/atualização; nome não o torna entrada correta para o plugin |
| RemoveProduct / RemoveProductNetwork, RVA0xAE1340 /0xAE0D10 | Remoção de registro/UI, com caminhos de rede; não equivale a reduzir uma caixa positiva |
| SetItemCountNetwork | Define quantidade recebida, não um delta unitário; inadequado para fazer compensação local contornando o original |
| OnItemCountChangedWithID_Broadcast | ReduceProduct conectado pode chamá-lo em0xAE0AD4; envia count/ID por RPC; receptor chama SetItemCountNetwork em0x75C6BD |

ReduceProduct sai após tratar o registro encontrado; não oferece seleção por UID nem
endereçamento de todos os pares internos. A chamada do scanner a ReduceCart em loop de
cinco iterações confirma que passar argumento com quantidade5 não é delta5.

**Comprovada por código/IL — carrinho atual:** CartManager.CartData em0xAD7810 pode preencher
`m_CartData` a partir de Progression se o campo estiver null. MarketShoppingCart.CartData em
0xAE3810 resolve o CartManager e usa essa mesma lógica. Por isso a precondição do futuro
executor é `m_CartData` **já existente**, igual à identidade validada; não chamar o getter
como forma de criar dados ausentes. Conferir também que o componente encaminhado pertence
ao mesmo manager atual; instância antiga do componente não é aceitável.

**Inferida — escolha pública:** chamar apenas
`managerAtual.ReduceCart(itemQuantityExistenteAtual, SalesType.PRODUCT)`.
Não chamar também ReduceProduct, ReduceProductNetwork, RemoveProduct, SetItemCountNetwork,
UpdateUI, ReGenerateCartUI ou callbacks. A redução original cuida de count, remoção e UI;
o polling0.3.0 atualiza a HUD depois. Não editar CartData/Products/preços nem construir um
ItemQuantity artificial para atingir um par não suportado.

**Pendente de validação:** execução9→8 e1→ausente, atualização de preço/UI, detours internos
IL2CPP e getters resolvendo a mesma instância no mundo real. O fato estático não substitui
esse teste de escrita futuro e explicitamente autorizado.

**Inferida — reentrada:** executar redução fora de Purchase/Interact e fora de enumeradores
abertos; manter token `OwnDispatch(UID, attempt)` durante toda a chamada. Hooks internos de
redução/remoção são efeitos dessa chamada, nunca novos pedidos. Callback que faça outra
compra ou uma mutação extra invalida os candidatos afetados e pode desligar a integração.
Não pular o original de outros métodos para impedir reentrada do jogo; conter só o despacho próprio.

## 9. Identificação de FirstItemID e SalesType

**Comprovada por código/IL:** SalesType.PRODUCT=0; SHELF=1, BUCKET=2 e FLOORBOX=3 têm listas
distintas. `ProductInCarts` contém ItemQuantity e `Products` é dicionário IL2CPP de ID/count.
`FirstItemID` lê o primeiro par (RVA0xB4BA50); não procura qualquer ProductID solicitado.
FirstItemCount lê a quantidade dessa chave (RVA0xB4B9D0). A HUD agrega todos os pares, mas
a API de redução usa o primeiro: as duas capacidades não devem ser confundidas.

**Inferida — seleção estrita para o primeiro escopo:**

1. Resolver manager, componente e `m_CartData` atuais sem inicialização de dados ausentes.
2. Ler integralmente ProductInCarts e cada Products, com contagem/identidade estáveis.
   Procurar o ProductID da Box confirmada, nunca nome, posição visual ou preço.
3. Exigir exatamente **um** registro correspondente, com exatamente **uma** chave Products,
   chave igual ao ProductID comprado, quantidade inteira positiva e FirstItemID igual à chave.
4. Garantir que nenhum outro registro dessa lista compartilha o FirstItemID/ID alvo.
   Registros duplicados, multichave, negativos, nulos ou remapeados são unsupported/inconclusivos.
5. Usar a própria instância nativa desse registro, reobtida na leitura final; categoria
   PRODUCT é derivada de sua lista, não do nome do produto nem da categoria do armazém.

**Sustentada por experimentos:** cenoura169 satisfaz a forma de dados capturada (r4,
FirstItemID169, chave169,9); as identidades de ItemQuantity devem ser capturadas no futuro,
pois o log atual guarda índice e identidade de CartData, não prova todos esses ponteiros.
Tomate187 ausente é no-op. Não adicionar item para poder reduzir.

**Pendente de validação:** equivalência de IDs/unidade para categorias especiais. Primeiro
suporte apenas produtos ordinários com identidade direta comprovada; bakery/frozen,
substituições e variantes remapeadas ficam excluídos. Uma Box física confirmada autoriza
um delta unitário na lista compatível; jamais converter ProductCount, peso, dinheiro ou
capacidade em caixas. A regra do armazém0.3.0 permanece independente.

## 10. Prevenção de redução duplicada e ponto de compensação

**Inferida — separação em duas decisões:**

- **Confirmação:** Postfix de Purchase acumula retorno normal e finaliza evidências,
  sem escrever no carrinho. Aquisição confirmada pode terminar em Skipped depois.
- **Compensação:** fila na thread Unity, no primeiro frame posterior ao frame do fechamento
  normal do Interact externo, com todos os escopos próprios fechados. Isso deixa os
  postfixes síncronos dessa interação terminarem, incluindo Loading Service. Não exige
  sucesso de transporte nem prioridade especial sobre ele. Nunca usar Task/thread de fundo.

Adiar é uma proteção de ordenação síncrona, não prova de ausência de efeitos futuros de
outros mods. Mudança de fase de rede, mundo, captura ou carrinho antes do despacho cancela.

### Protocolo antes da única chamada

**Inferida — todas as precondições são obrigatórias:**

1. Candidato confirmado, não expirado, UID não consumida, proveniência/autoridade válidas.
2. Relê manager, componente e CartData atuais; devem ser os mesmos. Relê todos os pares,
   FirstItemID e identidades de registros; snapshot completo e contagem nativa coerente.
3. Produto ausente inicialmente ou agora: Skipped, zero chamadas, nunca criar/recriar linha.
4. Compara snapshot anterior à compra com atual e consulta histórico de mutações observado
   desde o início. Se q atual diminuiu por qualquer causa externa, **não compensar de novo**.
   Só atribuir redução à aquisição se a árvore causal a comprovar. Causa incerta bloqueia.
5. Se q permanece igual, isso **ainda não autoriza**: exigir que não houve mutação externa,
   mudança de identidade, escrita conflitante, perda de captura ou revisão desconhecida.
   Exemplo9→8→9 entre leituras pode esconder remoção+adição, mesmo com delta final zero.
6. Revalidar mapping da seção9 e sessão imediatamente antes da chamada. Reservar UID e
   entrar em Dispatching sem yield/event loop entre leitura final e invocação.
7. Chamar ReduceCart uma vez; reler imediatamente quando retornar e conferir delta do alvo
   exatamente−1, nenhuma alteração de quantidade dos demais produtos/listas e mesma CartData.
   Com q=1, esperar ausência do registro; com q>1, esperar a linha existente com q−1.
   Preços/UI podem mudar como consequência nativa; não os restaurar.
8. Só então marcar Synchronized; caso contrário OutcomeUnknown, UID consumida e bloqueio
   da integração até investigação. Não corrigir manualmente o resultado nem tentar API alternativa.

### Cobertura de mutações e seus limites

**Inferida / Pendente de validação:** o coordenador precisa de revisão monotônica de
mutações, marcada na entrada das operações relevantes mesmo quando a quantidade final é
igual. Observar CartManager.AddCart/ReduceCart/Initialize/SyncCartData_RPC;
MarketShoppingCart.TryAddProduct, ReduceProduct/Network, RemoveProduct/Network,
RemoveDisabledProductFromCart, SetItemCountNetwork, Purchase/PurchaseNetwork, CleanCart
e entradas de edição da UI/CartItem. Conferir particularmente OnItemCountChangedByButtons,
suas variantes Network, OnItemCountChangedByInput, OnItemCountChangedSingle e setters de
quantidade usados pela UI: podem contornar os nove alvos centrais atuais. Assinaturas exatas
e cobertura precisam ser inventariadas antes de escolher o conjunto mínimo de hooks.

Esses marcadores são invalidação de leitura, não contadores de compras ou recibos.
Chamadas internas da nossa única redução ficam ligadas ao token de despacho; mutações
extras não podem ser indiscriminadamente classificadas como próprias só por ocorrerem
enquanto o token existe. Comparar alvos, argumentos, profundidade e pós-estado esperado.

**Limite explícito:** nenhum conjunto finito de hooks de alto nível impede toda escrita
direta/transitória por mod desconhecido ou um desconto assíncrono posterior ao nosso.
Não há compare-and-swap/idempotência global na API. Snapshot+revisão é proteção para rotas
cobertas, não garantia contra qualquer mod. Se existir outro sincronizador desse fluxo,
cobertura desconhecida ou redução tardia detectada, **desabilitar nossa compensação** até
auditoria de compatibilidade. Não desabilitar nem configurar o outro mod automaticamente.

### Duas compras separadas e fila

**Inferida — serializar despachos, preservar aquisições distintas:**9→8→7 para duas UIDs
válidas do mesmo produto. Não interpretar queda produzida pela nossa primeira compensação
como redução nativa da segunda compra. Para compras já enfileiradas com o mesmo snapshot9,
manter um pequeno histórico das **mutações próprias verificadas** enquanto houver candidatos:
UID, sequência, snapshot antes/depois e revisão. Revalidar cada candidato contra seu
snapshot inicial mais somente esses deltas comprovados posteriores à sua captura.

Exemplo: A e B capturam9 antes do primeiro despacho; A confirma9→8. Para B, o esperado
rebaseado é8, proveniente exclusivamente do pós-estado verificado de A; se o nativo atual
é8 e nenhuma mudança externa ocorreu, B faz8→7. Não aplicar A duas vezes se B começou
depois de A; cada snapshot guarda a revisão/seq de origem. Com1, A remove e B vira no-op.
Remoção de linha altera índices; comparar registros por identidade/ID, não por r4 fixo.

O histórico não é segundo carrinho: não atende HUD, não calcula compras por aproximação,
não persiste, só explica deltas nossos já observados e é descartado quando não houver
candidatos dependentes. Uma compra aninhada/reentrante, histórico faltante, alteração
externa ou postcondição não verificada invalida os candidatos afetados, sem “saldo restante”
estimado. Fila limitada a16; toda saturação encerra candidatos afetados sem mutar.
**Pendente de validação:** testes de duas aquisições antes do mesmo flush são obrigatórios.

## 11. Tratamento de falhas

**Inferida — política conservadora:**

| Situação | Comportamento |
| --- | --- |
| Gate false e nenhum sinal contraditório | Rejected; zero redução |
| Prefix de terceiro pula original | Sem confirmação da etapa; zero redução |
| Falta de hook, saída, saldo confiável ou leitura completa | Inconclusive; não transformar silêncio em sucesso |
| Spawn nulo, UID<=0, ProductID divergente ou múltiplas caixas | Inconclusive; não usar conteúdo/custo para estimar |
| Caixa sem pagamento comprovado ou pagamento sem caixa | Inconclusive; não criar caixa, reembolsar ou reduzir |
| Exceção antes do despacho | Não reduzir; contexto incompleto é invalidado |
| Produto removido, alterado ou CartData substituída | Cancelar candidato, não buscar outra lista parecida |
| Falha de transporte, mas cadeia de aquisição íntegra | Continuar elegibilidade; veículo não participa do predicado |
| Reentrada de Purchase | Invalidar tentativas sobrepostas para compensação; preservar execução original |
| Exceção durante ReduceCart ou pós-estado inesperado | OutcomeUnknown; consumir UID, desligar integração e registrar evidência; nunca retry/rollback |
| Leitura financeira/carrinho em thread diferente | Não acessar Unity; invalidar tentativa |
| Pausa/menu/save/cena no despacho | Cancelar candidato; sem execução tardia automática |

Hooks próprios não alteram argumentos, bools ou fluxo original. Contenção de exceções
limita-se ao código do plugin; não engolir exceções do jogo. Sem Finalizer como mecanismo
de “sucesso apesar da exceção”: ausência de Postfix normal impede confirmação. Contexto
aberto não pode ser herdado por uma compra nova no mesmo frame; nova entrada com cadeia
incompleta invalida antes de correlacionar. Não copiar o contexto diagnóstico permissivo
do Observer como regra funcional.

**Inferida — diagnóstico futuro próprio:** registrar session/epoch/attempt/UID/ProductID,
motivo de confirmação/bloqueio, custo e evidência de débito, revisões e snapshots necessários,
chamada despachada e pós-estado. Sem JSON/save bruto, dados pessoais ou lista persistida.
Limitar repetição de logs; perda de log não pode significar perda silenciosa de estado
funcional. Se faltar observação necessária ao predicado, bloquear a tentativa explicitamente.

## 12. Compatibilidade com os mods

**Comprovada por código/IL** para os pontos de contato abaixo; **Inferida / Pendente de
validação** para as medidas de compatibilidade propostas.

| Componente | Evidência e regra proposta |
| --- | --- |
| HarmonyX2.10.2 / IL2CPP | Owner próprio distinto do Observer. Resolver overloads exatos; não patch por RVA. Verificar registro, execução original, marshaling e encadeamento nativo; assinatura existente não prova detour funcionando |
| Ordem de patches | Loading Service e Observer têm prioridade400 nas capturas; before/after vazios. Não inferir ordem total pela lista. Adiar para depois do retorno externo; registrar inventário e bloquear alterações incompatíveis. Não remover/reordenar patches alheios |
| Loading Service1.1.0 | Postfix Purchase marca flag sem UID; Interact tenta veículo. Manter habilitado e independente; não ler flag como recibo, invocar helper ou exigir transporte. Sem BepInDependency |
| SmartScanner0.2.0 | Pode chamar AddCart; alterações invalidam candidato. Continuar lendo lista nativa; não mudar scanner, atalhos ou callbacks |
| Scannable1.1.0 | Rota Update→gate→DisableDevice→Purchase→Interact; excluir pela proveniência, não só pelo estado do scanner no Purchase |
| Notepad1.0.1 | Notas próprias não são carrinho. Sem integração/dependência/config alterada |
| Customer Counter1.2.0 | Contagem/UI separadas; preservar sua interface e espaço ocupado |
| Observer0.1.0 | Diagnóstico independente, sem referência de projeto/assembly/dependência funcional. Não analisar seus logs em runtime, não reutilizar seu ledger de512 nem exigir sua presença |
| Outros patches ou atualização de mods | Patches desconhecidos nos alvos críticos exigem auditoria; especialmente reduções próprias, alteração de resultado ou execução assíncrona. Não oferecer garantia universal de ausência de desconto duplo |

Não adicionar/retirar assinantes dos delegates InventoryManager, invocar callbacks ou
modificar flags dos serviços. Limitações do Observer permanecem honestamente documentadas.

## 13. Limitações de rede e escopo inicial

**Comprovada por código/IL:** Spend conectado cliente envia RequestPurhcase_RPC ao master;
retorno local não é aceite remoto. ReduceProduct pode propagar quantidade por RPC e não
carrega UID/idempotency key. MasterClient isoladamente não demonstra propriedade do carrinho.
As duas compras preservadas são offline, sem prova de autoridade ou replicação remotas.

**Inferida — gate obrigatório:** sincronizar somente com `IsConnected=false` confirmado
na entrada, confirmação e imediatamente antes da escrita. Estado conectado, desconhecido,
mudança de conexão ou chegada de RPC/sync relacionada invalida o candidato. Não assumir
que host é offline, não implementar fallback local e não enviar RPC/Broadcast próprio.

**Inferida — primeiro suporte proposto:** compra física normal Local Market, comprador
local, uma Box por tentativa, identidade direta de produto ordinário, UID positivo,
carrinho atual estável e mapping inequívoco. Excluídos: multiplayer host/cliente, scanner
(incluindo Scannable), tablet/computador/delivery, ofertas WholeSaleManager, spawn/movimento
sem compra, múltiplas caixas numa tentativa, categorias especiais/remapeadas e contexto incerto.
Loading Service pode transportar ou falhar, sem mudar esse escopo.

## 14. Matriz de testes futuros

**Inferida — resultados exigidos; Pendente de validação salvo evidências históricas citadas.**
Nenhum teste de jogo, mutação ou novo código de teste foi executado nesta fase.

| Cenário | Resultado esperado / evidência necessária |
| --- | --- |
| Produto listado9, uma compra física válida | Uma UID, um débito, uma ReduceCart;9→8, demais linhas iguais, total−1 |
| Produto ausente (tomate histórico) | Zero chamada, nenhuma linha nova; experimento05.3 já sustenta no-op, compensador ainda não existe |
| Duas compras separadas mesmo produto | UIDs distintas;9→8→7, dois débitos e dois despachos, sem dedupe por tempo |
| Duas aquisições enfileiradas antes do flush | Rebase só por pós-estados próprios verificados;9→8→7; falta de histórico bloqueia |
| Rejeição por licença/saldo, cancelamento antes de Purchase | Nenhuma aquisição confirmada, zero redução; mapear gate/ausência de pagamento/caixa |
| Gate true, MoneyTransition recusa ou original financeiro pulado | Débito não verificado; zero redução mesmo se houver caixa |
| Outro movimento financeiro no intervalo | Inconclusive; coincidência de valor não confirma causa |
| Veículo cheio/distante ou falha de transporte | Pagamento+Box+retornos íntegros continuam permitindo delta1; notificação não é condição |
| Mesma UID repetida, prefix/post, Spend/Apply e dois Interact | No máximo um despacho; filhos não viram compras |
| UID repetida com produto/caixa conflitante | Bloqueio; não criar segunda chave por AttemptId |
| UID ausente/zero ou caixa de outro produto | Zero redução |
| Última unidade |1→registro ausente, total−1, UI limpa; uma chamada externa, remoção interna não duplica |
| Outra compra após item ter sumido | Sem linha nova, zero redução adicional |
| Produto removido durante compra | Skipped, sem reconstruir linha |
| Redução nativa/outro mod antes do despacho | Nenhuma segunda redução, mesmo que causa não seja atribuível |
| Redução em gate/HoldingInteract ou Prefix anterior de Purchase | Baseline do Interact externo não é sobrescrito; mudança invalida; ordem anterior incerta bloqueia |
| Alteração9→8→9 ou edição de outro produto | Revisão externa invalida; igualdade final não libera |
| Escrita direta detectável pelo snapshot, sem hook | Bloqueio por divergência; reconhecer que escrita transitória revertida pode escapar |
| Mod com redução tardia | Detectar incompatibilidade, bloquear suporte até auditoria; não prometer impedir universalmente |
| Multichave, IDs duplicados ou FirstItemID diferente | Zero redução, sem ItemQuantity artificial |
| CartData/componente substituído | Cancela fila, mantém UIDs consumidas no mesmo mundo |
| Reentrada de Purchase ou callback durante despacho | Sem segunda redução; invalidação/bloqueio se efeito extra |
| Exceção antes/depois do spawn, sem Postfix | Inconclusive, nenhum desconto novo |
| ReduceCart altera e depois lança / pós-estado divergente | OutcomeUnknown, UID consumida; sem retry/rollback |
| Troca/reload de save, menu, cena e ponteiro reciclado | Sem contexto antigo; epoch de mundo confirmado, sem persistência |
| Ledger/fila/snapshot saturado ou contexto expirado | Bloqueio explícito, sem resultado parcial e sem evict que permita replay |
| Scanner, Scannable, delivery/tablet, ofertas | Compra original intacta; zero compensação por esta integração |
| Bakery/frozen/ponderado remapeado/especial | Zero redução até provar representação/unidade correspondente |
| Host, cliente, reconexão, autoridade desconhecida | Zero compensação local, sem novo RPC |
| Com e sem Observer em etapa autorizada | Mesmo resultado funcional; nenhuma dependência obrigatória |
| Loading Service e demais mods ativos | Mesmas configurações e comportamentos, sem débito extra ou intervenção nos patches |

### Regressões obrigatórias da HUD0.3.0

**Inferida:** executar as42 verificações puras existentes e validar em jogo, em etapa
autorizada: F8, Shift+atalho/scroll, tecla configurável/conflito, escala; largura374, colunas,
fontes/cores/ícones/localização/fallback; lista vazia e longa; visibilidade em scanner,
tablet, computador/carrinho, menus, pausa, roda de ferramentas e caixa na mão; foco;
entrada/saída de save/cena e recuperação de UI destruída. Manter polling do carrinho350ms,
gate100ms e armazém2s. Conferir estoque físico/slots/caixas parciais, exclusão de caixas
seguradas, índices inconsistentes e `—` para indisponibilidade/categorias não suportadas.
Comprar e transportar uma caixa não deve incrementar estoque de rack por previsão.
HUD deve acompanhar a alteração nativa inclusive item que some, sem repaint imperativo.

### Ordem de validação e autorização

**Pendente de validação antes de codificar o sincronizador de produção:** aprovar este
desenho; fechar contratos estáticos/assinaturas de saldo, proveniência física e observação
de mutações; rever traces positivos preservados e obter, sob autorização específica de
diagnóstico, casos negativos e separação físico/scanner/transporte falho ainda ausentes.
Caso o Observer atual não capture o sinal necessário, especificar diagnóstico adicional
somente de leitura em etapa própria, sem tratar sua ausência como confirmação.

**Inferida — após autorização de implementação, antes de instalar/liberar mutação:** criar
primeiro testes da máquina de estados/dedupe/rebase/falhas, reproduzindo fatos das duas
compras e casos adversos; validar compilação/inspeção IL2CPP e regressões existentes.
Então autorizar teste controlado da chamada nativa (9→8 e1→ausente) e executar a matriz
manual do escopo suportado. Esses testes de escrita não podem ser exigidos como já
executados numa fase somente de especificação. Nenhuma compra/teste novo está autorizado
automaticamente por esta tabela.

## 15. Arquivos que precisariam mudar na implementação

**Inferida — organização proposta, nenhum destes trabalhos executado agora:**

| Arquivo futuro / existente | Responsabilidade e limite |
| --- | --- |
| `src/SmartWholesale/Plugin.cs` | Inicializar/desligar coordenador, owner Harmony exclusivo e componente de despacho; falha desliga somente sincronização, mantendo HUD |
| `src/SmartWholesale/SmartWholesale.csproj` | Referenciar HarmonyX/0Harmony já instalada com Private=false; não adicionar pacote, copiar dependências ou mudar SDK. Versão futura só na etapa autorizada |
| `src/SmartWholesale/WholesaleSyncHooks.cs` (novo) | Adaptadores exatos de observação, lifecycle/proveniência/financeiro/caixa/mutações; sem alterar controle original |
| `src/SmartWholesale/WholesaleSyncCoordinator.cs` (novo) | Estados puros, correlação, UID ledger, revisão de mutações e fila/histórico transitório |
| `src/SmartWholesale/NativeCartReduction.cs` (novo) | Leituras estritas de dados atuais, mapping e único ponto de invocação ReduceCart com pós-verificação |
| `src/SmartWholesale/WholesaleSyncBehaviour.cs` (novo) | Despacho Unity apenas com fila pendente, ciclo de vida e invalidação; sem scans globais por frame |
| Testes próprios de sincronização e script de verificação estática | Exercitar regras reais de estado/dedupe/rebase e garantir superfície de mutação limitada; aproveitar infraestrutura existente |
| Documentação da fase futura | Contratos, resultados, exclusões e modo de desativar somente o recurso próprio |

Inicialmente recurso próprio desativado até validação controlada; opção apenas do Smart
Wholesale, sem mexer em config alheia. Definição da versão/configuração final fica para a
autorização de implementação, sem alterar os quatro parâmetros existentes da HUD/diagnóstico.
Configurar/desativar o recurso não deve limpar ledger e permitir replay no mesmo mundo.

**Inferida — preservar integralmente:** CartReader, HudBehaviour, ShoppingHud, layout,
visibilidade, CartSnapshot, WarehouseReader/Audit/Stock e seus controles. Nenhuma refatoração
necessária desses módulos é proposta. Não reutilizar buffers de renderização como precondição
de escrita; eles agregam IDs e podem ter até350ms de atraso. Não alterar Observer/projeto/
scripts/testes próprios dele, seus21 alvos, ou criar referência entre plugins. Não alterar
solução/ferramentas sem necessidade comprovada posterior; sem dependência obrigatória de mods.

## 16. Riscos, bloqueios e decisão final

**Inferida / Pendente de validação — condições que impedem habilitar compensação:**

- Falta de qualquer parte do contrato de aquisição, especialmente débito verificado e
  proveniência física que exclua Scannable; dois sucessos não validam falsos positivos.
- Hook essencial indisponível, original pulado, perda de contexto/captura, dados incompletos
  ou ausência de teste do decremento/remoção e UI na versão instalada.
- Mapeamento ambíguo, múltiplas caixas, UID inválida/conflitante, categoria sem representação
  comprovada, mudança de CartData ou qualquer alteração externa não atribuível com segurança.
- Rede conectada/desconhecida, mudança de autoridade, versão de jogo/interop diferente,
  patches críticos novos ou mod que já sincronize a rota, especialmente de forma tardia.
- Saturação, reentrada, exceção, pós-estado inesperado ou incapacidade de distinguir efeitos
  próprios do histórico de duas aquisições. Desabilitar sincronização, preservar HUD e jogo.

**Pendente de validação:** game v1.7.3(236)/build26240035 e hashes da investigação delimitam
o estudo; não suportar silenciosamente atualização do jogo. Resolver assinaturas/compatibilidade
na inicialização e validar a versão suportada; fingerprint divergente exige nova auditoria,
sem introduzir dependência de offsets nativos. A aprovação visual0.3.0 não aprova futuras mutações.

### Respostas objetivas

1. **Critério suficientemente confiável?** Há uma proposta forte para a rota offline
   observada, baseada em evidências conjuntas e confirmação de débito. Os casos concretos
   são sustentados pelos experimentos; os hooks financeiros atuais isolados são insuficientes,
   pois MoneyTransition pode não debitar. Faltam validação automática desse reforço e negativos.
2. **Ponto recomendado?** Confirmar no retorno normal de Purchase; compensar na thread Unity
   em frame posterior ao fechamento normal do Interact físico externo, após revalidar tudo.
3. **Chamada nativa?** Uma `CartManager.ReduceCart(itemExistenteAtual, SalesType.PRODUCT)`;
   não chamar também sua implementação interna ou outra API de quantidade/remoção.
4. **FirstItemID/SalesType?** Buscar ProductID confirmado em ProductInCarts; exatamente um
   registro nativo de chave única, FirstItemID igual ao ID; PRODUCT=0. Ambiguidade bloqueia.
5. **Exatamente uma redução por caixa?** Reserva anterior ao despacho, ledger de sessão/
   mundo/UID e pós-verificação. Garantia possível: no máximo uma tentativa nossa; exatamente
   um decremento somente quando pós-estado prova sucesso. Falha incerta nunca autoriza retry.
6. **Evitar segunda redução?** Snapshot completo antes/atual, revisão de mutações, observação
   causal e revalidação adiada; mudança externa implica zero compensação. Deltas próprios
   verificados permitem duas compras legítimas. Não há garantia universal contra escrita
   oculta/mod assíncrono; incompatibilidade identificada bloqueia suporte.
7. **Sem sincronização em quais casos?** Todos os fora do escopo e inconclusivos das
   seções11/13/16, incluindo scanner/tablet/delivery/multiplayer, IDs especiais/ambíguos,
   pagamento não confirmado, UID inválida e carrinho/contexto alterado.
8. **Testes obrigatórios antes de implementar?** Fechar a validação estática e evidências
   diagnósticas de negativos/proveniência/financeiro/mutações da seção14 e aprovar o desenho.
   Depois, sob autorização de implementação, testes puros antes do código de produção e
   teste nativo controlado/matriz/regressões antes de liberar. Nenhum teste de mutação agora.

### Preservação desta fase

Escritas autorizadas: este documento e novas evidências offline em `artifacts/phase05-5/`,
ignoradas pelo Git. Baseline dos63 arquivos versionáveis preexistentes:
`repo-before-d14772a3cec142b2a8555fc9f5c4487b.json` nesse diretório. A verificação final
registra comparação de conteúdo/tamanho/modificação, hashes das duas capturas e HEAD.
Não se afirma congelamento do log ativo: ele não foi aberto e o jogo pode continuar escrevendo.
Sem alteração de código, DLL, configuração, carrinho, dinheiro, estoque ou save; sem ação
no jogo, commit/push ou dependência adicionada. **Encerrar na especificação; Fase05.6 e
implementação dependem de autorização explícita.**
