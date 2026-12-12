# Fase 05.10 — correções de robustez da Smart Wholesale 0.4.1

**Implementada, compilada, testada e revisada; não instalada.** Escopo autorizado: R1 e R4
da [auditoria05.9](phase-05.9-robustness-audit.md). Não foram reimplementadas compras, HUD,
estoque ou rotas futuras. Nenhuma compra, interação, início/encerramento do jogo, edição
de configuração instalada, save, log, commit ou push foi realizado.

## 1. Problemas corrigidos e arquivos alterados

**R1:** executor de teste lançava exceção para denunciar redução indevida, mas Flush a
capturava. Synchronized=0 podia passar apesar da tentativa de redução. Agora a observação
de chamadas e argumentos está fora dessa barreira de exceções.

**R4:** depois do dequeue, Suspend limpava a fila, mas não invalidava o candidato local
durante read(). Agora contexto/candidato carregam uma geração de cancelamento, validada
novamente após a leitura final, na fronteira imediatamente anterior à chamada nativa.

| Arquivo / métodos | Alteração desta fase |
| --- | --- |
|`src/SmartWholesale/WholesaleSyncCore.cs`: Root/Candidate, RequestCancellation, ApplyCancellation, Suspend, Enter/Exit, TryBeginDispatch, Flush |Geração e sinalização de cancelamento; fronteira de despacho; guarda de Flush reentrante |
|`src/SmartWholesale/WholesaleSyncRuntime.cs`: Stop, ConfigurationChanged, TickLocked |Sinalização sem aguardar Gate; descarte pela thread proprietária; predicado final ativo/config |
|`tests/SmartWholesale.Sync.Checks/Program.cs`: helper Flush e cenários |Contador independente em todos os Flush dos testes;13 regressões novas; asserts externos de argumentos/estado |
|`src/SmartWholesale/Plugin.cs` |Metadado BepInPlugin e mensagem de carga0.4.1; handler/config/HUD mantidos |
|`src/SmartWholesale/SmartWholesale.csproj` |Version0.4.1; AssemblyVersion/FileVersion0.4.1.0 |
|`scripts/Test-Plugin.ps1` |Confere invalidação do handler, ordem de Stop, gate final e versão, mantendo34 assinaturas e único executor |
|`CHANGELOG.md` |Registro da0.4.1 não instalada |

Nenhuma alteração em Native, Hooks, Configuration, CartReader, WarehouseReader, módulos
visuais, projetos/fontes/testes do Observer ou suítes antigas de HUD/estoque. O owner
Harmony `smartwholesale.sync.localmarket.v040` foi preservado como identidade do recurso;
não é metadado de versão comercial e não adiciona um segundo sincronizador.

## 2. Proteção implementada e fronteira de irreversibilidade

### Candidato cancelável

Root e Candidate guardam a geração de sua origem. RequestCancellation incrementa essa
geração sob um lock curto e sinaliza descarte; não percorre coleções nem acessa Unity.
Mesmo um candidato já retirado da fila fica inválido por carregar a geração anterior.
Não depende de ainda estar em `_pending` para ser cancelado.

ApplyCancellation é chamado pela thread proprietária, sob a serialização já existente
do runtime, para invalidar a pilha e limpar fila. Suspend usa os dois passos. Enter/Exit,
Tick e Flush aplicam o descarte antes de continuar; false→true não restaura a geração,
não remove o sinal pendente e não ressuscita a compra antiga. Apenas uma aquisição nova
e integralmente observada pode criar outro candidato.

A geração não é um identificador de mundo nem substitui UID. Cancelamento não limpa
`_seen`, não libera reservas e não tenta completar compras antigas. ResetWorld conserva
a semântica anterior de fronteira de mundo; não foi ampliado o suporte a saves/replay.

### Leitura final e despacho

Flush continua exigindo frame posterior, idade, revisão de mutação, snapshot e mapping
nativos válidos. Depois de read(), TryBeginDispatch verifica:

- integração não desabilitada, nenhum contexto aberto e nenhum despacho em andamento;
- revisão e geração do candidato atuais e nenhum cancelamento solicitado;
- predicado do runtime: `_active` e valor **atual** de `PhysicalPurchases`;
- novamente geração/revisão/contexto depois desse predicado, para conter cancelamento
  reentrante ocorrido dentro da própria consulta.

Só então marca IsDispatching e os argumentos esperados, sob o lock curto. Esse é o
**ponto de linearização do início do despacho**, imediatamente antes da entrada no
executor. Não há await, yield ou chamada nativa dentro desse lock. `_flushing` impede
que um Flush recursivo durante read() roube outro candidato antes dessa marcação.

O executor de produção continua sendo o único `CartManager.ReduceCart` já existente,
com ItemQuantity nativo e PRODUCT. Não foi duplicada a checagem de compra nem criada
operação alternativa. Após despacho, a pós-verificação continua exigindo exatamente−1
no alvo e demais dados/identidades compatíveis.

### Cancelamento depois do início

Uma invalidação posterior à marcação de despacho não desfaz nem repete a chamada iniciada.
Ela pode concluir e ser registrada como sincronizada se o pós-estado for exato; as demais
pendências são descartadas. Se lançar ou produzir resultado incerto, mantém UID consumida
e desliga a integração, como antes. Não há rollback nem retry automático.

Esse limite é explícito: não se promete preempção entre duas instruções após o início
lógico do despacho nem reversão de uma mutação nativa. Se cancelamento e início concorrem,
o lock curto ordena os dois: cancelamento anterior bloqueia; início anterior pode concluir.

## 3. SettingChanged, Stop e threads

ConfigurationChanged(false) agora chama RequestCancellation sem adquirir o `Gate` longo
do runtime. True não reverte geração nem recria coordenador. O valor da ConfigEntry também
é consultado imediatamente antes de cada despacho. O callback pode sinalizar de uma thread
externa enquanto o runtime está em read()/reduce(), sem esperar esse processamento.

Fila e pilha são descartadas no próximo ponto seguro da thread proprietária. Portanto,
o cancelamento lógico é imediato no handler, enquanto a liberação física das coleções
pode ocorrer no próximo Enter/Exit/Tick/Flush. Nenhum candidato invalidado pode despachar
só porque o handler retornou antes dessa limpeza. O padrão permanece **false** e nenhum
arquivo de configuração instalado foi migrado/alterado nesta fase.

Stop marca `_active=false` e solicita invalidação **antes** de aguardar o Gate para remover
patches e limpar recursos. O predicado final considera `_active`, evitando que um stop
pendente deixe a variável local do candidato elegível.

Ordem de locks: o runtime pode manter Gate e adquirir o lock curto; RequestCancellation
adquire só o lock curto e não solicita Gate em seguida. O predicado final em produção
apenas lê `_active`/ConfigEntry.Value, sem chamar Unity ou aguardar worker. Não há caminho
novo de ordem inversa entre esses locks. Não aguardar outro thread dentro de canDispatch:
o callback é deliberadamente de consulta curta.

**Limite mantido:** Stop ainda pode esperar o Gate para terminar o unload. Não se declara
ausência universal de deadlocks em callbacks arbitrários de outros mods. A melhoria
comprovada é a invalidação anterior à espera e o handler de configuração sem essa espera.
Não se alterou a sincronização nativa do jogo ou autoridade de rede.

## 4. R1 — como os testes provam as chamadas

Todos os Flush dos cenários passam pelo helper de teste. O helper:

1. Incrementa `dispatchCalls` e armazena ProductID/record **antes** da delegação.
2. Delega ao executor do cenário, que ainda pode lançar ou simular alteração de carrinho.
3. Em finally **fora do Core.Flush**, exige `dispatchCalls == expectedCalls` e confere
   argumentos. Exceções capturadas dentro do núcleo não apagam esse contador.
4. Para casos proibidos, exige zero, Synchronized inalterado, Disabled sem mudança indevida
   e HasWork vazio quando não se trata de retenção legítima no mesmo frame/reentrada.
5. Para sucesso, exige uma chamada por aquisição (ou duas para duas UIDs), conclusão
   correspondente e esvaziamento. Os testes preservam os asserts de quantidade/produtos;
   casos de erro esperado verificam Disabled/resultado incerto separadamente.

Foi revisada toda a suíte negativa existente: rejeição, falta de débito/UID, produto errado,
origem inválida, produto ausente, frame, replay, alteração externa, mapping, save, timeout,
originais pulados, reentrada e configuração. Não apenas o caso de item ausente.
Os testes que ainda lançam dentro do executor passam a ser seguros contra mascaramento
porque o contador e seus asserts estão do lado de fora, antes/depois da barreira correta.

Uma regressão específica verifica a própria proteção: deliberadamente solicita um esperado
zero numa compra válida e usa executor que lança. Core captura a exceção, mas o helper
detecta uma chamada, e o teste exige que essa violação seja denunciada ao seu chamador.
Não foi adicionado código de instrumentação de testes à produção.

O cenário com nome enganoso “between financial stages” foi renomeado para o que realmente
exercita: mutação extra durante despacho. Nenhum contrato financeiro foi mudado para
acomodar o teste.

## 5. Novas regressões determinísticas

São **13 checks adicionais**, além dos52 anteriores fortalecidos. Todos executam Core/
Configuration de produção; a fronteira Unity/ReduceCart real é representada por executor
contado. Não executam compras no jogo.

| Caso | Verificação efetiva |
| --- | --- |
|Probe com exceção capturada |Uma tentativa proibida é detectada fora do catch; não passa só porque Synchronized=0 |
|Cancelamento antes de Flush |DispatchCalls0, carrinho9, fila vazia, integração não desabilitada por erro |
|Cancelamento depois do dequeue |read() observa fila vazia e chama Suspend; DispatchCalls0, não executa o candidato local |
|False→true durante leitura final |DispatchCalls0; mesma UID não reabre; UID nova pode produzir uma chamada correta |
|Cancelamento após início |Uma chamada já iniciada conclui9→8; segunda pendência some e sua UID não reabre |
|Mutação durante leitura final |Revisão alterada bloqueia antes de qualquer chamada, em vez de só detectar depois |
|Config efetiva false antes do despacho |Gate final false impede chamada mesmo sem handler já ter limpado coleções |
|Cancelamento reentrante no predicado final |Mesmo retornando true, a geração alterada impede chamada |
|Stop solicitado durante leitura |Predicado ativo=false e sinal de cancelamento bloqueiam candidato local |
|Worker cancela durante leitura |Worker conclui sem aguardar leitor; chamada0 e true posterior não reabre UID |
|Worker cancela após início |Uma chamada conclui; fila é descartada, UIDs consumidas preservadas, UID nova continua válida |
|Flush recursivo em read() |Flush interno faz zero chamadas; externo executa somente as duas aquisições distintas |
|SettingChanged real em worker |ConfigEntry BepInEx alterna false→true em read(); callback sinaliza, true final não ressuscita candidato |

Os testes ConfigFile existentes também foram ajustados para usar RequestCancellation no
callback e aplicar/observar descarte pelo Flush, incluindo Reload. Cfgs de teste são novos
e exclusivos em `artifacts/phase05-10/config-tests/`, sem tocar nas configurações do jogo.
Workers têm espera limitada de2s e asserts externos de conclusão; não dependem de sleeps
ou de sorte para posicionar cancelamento na janela entre leitura e despacho.

### Evidência RED → GREEN

Antes de alterar Core, os52 checks já fortalecidos passaram. A regressão nova “cancel after
dequeue” foi executada contra a0.4.0 e falhou em **Expected0, got1** no contador externo.
Isso reproduz o defeito real do candidato local, sem depender da exceção do executor.
Após geração/gate final, ela passou. As demais janelas de reentrada/thread foram acrescentadas
e verificadas contra a implementação corrigida.
Logs: `artifacts/phase05-10/regression-red.log`, `regression-green.log` e suites finais.

## 6. Builds, suítes e auditoria estática

Saída isolada usando SDK8 existente e `--artifacts-path artifacts/phase05-10/build`.
Nenhum pacote, ferramenta, biblioteca ou mod foi instalado/atualizado. A saída antiga
`src/SmartWholesale/bin/Release/net6.0/SmartWholesale.dll` permanece a0.4.0 original.

| Verificação final | Resultado |
| --- | --- |
|Solução Debug0.4.1 |Zero avisos e zero erros |
|Solução Release0.4.1 |Zero avisos e zero erros |
|Sync/Configuration Release |65 checks aprovados |
|HUD/estoque Release |42 checks aprovados, fontes anteriores intactas |
|Observer Checks Release |22 checks aprovados, projeto/fontes intactos; somente compilação dos testes em saída isolada |
|Total das três suítes Release |**129 checks aprovados**, exit0 |
|Sync/Configuration Debug |65 checks aprovados, validação adicional |
|Test-Plugin.ps1 |Aprovado:34 assinaturas nativas, default false, handler sem Gate, Stop invalida antes do lock, TryBeginDispatch presente, metadados e único executor |

O contador externo/argumentos e a regressão RED/GREEN são a evidência qualitativa de R1/R4;
não se usa apenas o total129 como prova. Testes unitários não validam Harmony/Unity reais.

Comandos principais (GameDir fornecido explicitamente, sem alterar props/config local):

```powershell
& .tools/dotnet/dotnet.exe build SmartWholesale.sln --artifacts-path artifacts/phase05-10/build -c Debug '-p:GameDir=<instalação existente>'
& .tools/dotnet/dotnet.exe build SmartWholesale.sln --artifacts-path artifacts/phase05-10/build -c Release '-p:GameDir=<instalação existente>'
& .tools/dotnet/dotnet.exe build tests/SmartWholesale.Observer.Checks --artifacts-path artifacts/phase05-10/build -c Release
& .tools/dotnet/dotnet.exe artifacts/phase05-10/build/bin/SmartWholesale.Sync.Checks/release/SmartWholesale.Sync.Checks.dll
& .tools/dotnet/dotnet.exe artifacts/phase05-10/build/bin/SmartWholesale.Checks/release/SmartWholesale.Checks.dll
& .tools/dotnet/dotnet.exe artifacts/phase05-10/build/bin/SmartWholesale.Observer.Checks/release/SmartWholesale.Observer.Checks.dll
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Test-Plugin.ps1 -GameDir '<instalação existente>' -PluginPath artifacts/phase05-10/build/bin/SmartWholesale/release/SmartWholesale.dll
```

O PluginPath explícito é necessário nesta fase: o caminho Release antigo continua contendo
a0.4.0 por preservação. Bypass afeta só o processo do script, sem editar política do sistema.

## 7. Binário0.4.1 e preservação da0.4.0

Nova DLL Release, **não instalada**:

`artifacts/phase05-10/build/bin/SmartWholesale/release/SmartWholesale.dll`

- Metadados0.4.1 / AssemblyVersion e FileVersion0.4.1.0.
- **85.504 bytes**.
- SHA-256: `933F1CC4F0C91F164F76521DB97D7AAC1A0B66DBD88702971D93CF5D32A15CA9`.

| Referência |0.4.0 preservada |0.4.1 isolada |
| --- | --- | --- |
|DLL Release |src/SmartWholesale/bin/Release/net6.0/SmartWholesale.dll |artifacts/phase05-10/build/bin/SmartWholesale/release/SmartWholesale.dll |
|Bytes |84.480 |85.504 |
|SHA-256 |`A495691A549F158B647619F5DFC5E31659892BC35FC01056E9A171BF155FC99A` |`933F1CC4F0C91F164F76521DB97D7AAC1A0B66DBD88702971D93CF5D32A15CA9` |
|Instalação |Continua sendo a DLL instalada aprovada |Não copiada para o jogo |
|Confirmação/UID/mapping/rotas |Base validada nas duas compras |Preservados; acrescentada validade de despacho cancelável |
|Padrão da configuração |false |false |

Também foi criada cópia exclusiva da DLL0.4.0 antes da compilação, nome
`SmartWholesale-0.4.0-36181e9ad8194cc3aa5dd11b5cb5037f.dll` em `artifacts/phase05-10/`. Caminho exato e hashes estão
em `preservation.json`; nenhum backup anterior foi sobrescrito.
Baseline dos arquivos preexistentes: `before.json`; relatório de comparação final:
`final-verification.json` no mesmo diretório. Alterações autorizadas limitam-se aos sete
arquivos da seção1 e a este relatório novo. Os demais trabalhos, inclusive relatórios
anteriores, Native/Hooks/Configuration e todos os módulos HUD/estoque/Observer, são preservados.
Verificação final:76 arquivos preexistentes, sete alterações autorizadas e **69 preservados**
por hash/tamanho/modificação, zero alterações inesperadas; somente este relatório foi
adicionado ao conjunto versionável. Release antiga, backup e DLL instalada0.4.0 mantêm
o hash de referência; Observer instalado mantém
`CDEE95E3B0FA12BF6DFCB987EBF172EAA8234DB549C4A739FE24423945895DE9`.
HEAD continua `f8b342593b72b66146b025c6511d02b9c9a30285`.

## 8. Revisão independente

Revisor separado, somente de leitura, avaliou Core, Runtime, testes, fronteira nativa,
configuração e R1/R4. **Nenhum achado Critical/Important identificado.** Confirmou:
contagem/asserts externos, geração do candidato, rechecagem após callback, lock curto sem
chamada nativa, handler sem espera pelo Gate, UID preservada e não rollback após início.

O revisor não executou builds/testes nem jogo e não alterou arquivos. Os resultados de
execução deste relatório foram obtidos pelo responsável pela implementação. Um cenário
adicional final de ConfigEntry em worker e asserts complementares foi executado após a
leitura inicial, sem mudar a estratégia de produção revisada.

Limites explicitados pelo revisor: ponto de linearização precede entrada no delegado;
cancelamento posterior não garante preempção. Stop ainda pode esperar pelo Gate. Promoções,
callbacks nativos, mutações ocultas e lifecycle geral seguem fora destas duas correções.

## 9. Limitações e prontidão

**Pronta para uma instalação controlada mediante revisão/autorização do usuário.** Não
significa que a0.4.1 já tenha funcionado no jogo ou que todos os bloqueios de estabilidade
da05.9 tenham sido eliminados. A versão instalada0.4.0 não foi substituída.

Continuam pendentes: classificação de promoções que reutilizem a compra física, mudanças
ocultas/tardias de outros mods, validade universal de patches conhecidos por nome,
auditabilidade financeira bruta e lifecycle do dispatcher/saturação. Sem filtro baseado
apenas em preços, novas rotas, RPCs, compensação de delivery ou dependência de Observer.

Experimentos reais futuros, apenas com autorização:

1. Após instalação controlada, conferir carga0.4.1 e HUD/estoque com opção false.
2. Habilitar em contexto ocioso; repetir uma compra listada, verificando uma chamada,
   argumentos, UID, saldo e delta unitário, preservando demais produtos.
3. Produto ausente e última unidade: comprovar zero chamadas ou remoção correta,
   respectivamente, com UI nativa e HUD preservadas.
4. Duas compras rápidas e desativação/reativação entre operações: sem perda de UID/delta
   duplicado. A janela síncrona exata de read() não deve ser tentada por clique cronometrado;
   já tem teste determinístico e pode exigir diagnóstico específico para prova no Unity.
5. Retorno ao menu/save/cena e exclusões scanner/tablet/delivery/multiplayer; nenhuma
   execução fora do escopo. Não provocar falha/corrupção de save para testar resultado incerto.

Nenhuma dessas ações foi executada ou autorizada automaticamente por este relatório.
**Encerrar na entrega da0.4.1 não instalada e aguardar autorização.**
