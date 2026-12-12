# Fase 05.6 — Smart Wholesale 0.4.0

Data: 2026-12-11, America/Sao_Paulo. **Implementada e compilada no repositório; não instalada.**
O jogo aberto não foi controlado. Nenhuma compra, alteração de carrinho/estoque/dinheiro,
save, configuração de terceiro, DLL instalada, commit ou push foi realizado.

## Ajuste de segurança pré-instalação — padrão desabilitado

**Conferência após retomada:** o ajuste, os cinco testes e a documentação já estavam
prontos antes da interrupção. Nenhum código foi reimplementado nesta retomada. Debug e
Release foram compilados novamente com zero avisos/erros; as três suítes passaram outra
vez (52 sincronização/configuração,42 HUD/estoque e22 Observer;116 no total). A auditoria
Cecil confirmou novamente padrão false, inscrição no evento, gates e único executor.
O hash Release permaneceu `A495691A549F158B647619F5DFC5E31659892BC35FC01056E9A171BF155FC99A`
(84.480bytes). Evidências novas em `artifacts/phase05-6-default-off/resume-*/`; nenhum
artefato anterior foi sobrescrito. Somente este registro foi acrescentado à documentação;
instalação e validação no jogo continuam aguardando autorização explícita.

`Synchronization.PhysicalPurchases` agora tem padrão **false**. A HUD, CartReader e
WarehouseReader continuam independentes e ativos; nenhuma regra de confirmação, UID,
deduplicação, mapping ou redução foi alterada. WholesaleSyncCore/Native/Hooks e todos os
módulos visuais/de estoque conservaram conteúdo, tamanho e modificação neste ajuste.

O gate já existente foi centralizado em `WholesaleSyncConfiguration.Allow`, utilizado na
entrada, retorno e dispatcher do runtime. O handler `ConfigEntry<bool>.SettingChanged`
aplica o mesmo cancelamento sob o lock do coordenador: false invalida contexto/fila
imediatamente, sem limpar o ledger. Mesmo false→true antes do próximo frame não restaura
candidatos cancelados nem reservas/UIDs consumidas. True permite novas aquisições pelo
fluxo anterior; não recria o coordenador ou os dados do carrinho. Handler removido no Unload.

Revisão de BepInEx: `Bind` usa false para entrada ausente; um valor explícito previamente
salvo, inclusive true, é respeitado. O ajuste não força false em arquivos existentes.
Alterações em ConfigEntry.Value e ConfigFile.Reload disparam o handler quando o valor muda.
Não se adicionou observador de arquivo: editar um cfg externamente não implica reload
automático por este plugin. Nenhuma configuração instalada foi lida/regravada para migrar
o valor; a validação real de ConfigFile ocorreu exclusivamente em novos arquivos isolados
em `artifacts/phase05-6-default-off/config-tests/`.

Foram adicionados cinco testes ao núcleo/gate reais: padrão desabilitado, cancelamento de
pendência seguido de reativação rápida, preservação de UIDs já consumidas com novas compras
habilitadas, cancelamento de contexto em andamento, e Bind/SettingChanged/Save/Reload do
BepInEx. Os47 cenários anteriores continuam passando. Cecil confere o false no argumento
compilado de Bind, a inscrição no evento e a presença do gate nos quatro pontos do runtime.
As dependências locais adicionais são somente da verificação de ConfigFile no projeto de
testes; o plugin já dependia do BepInEx e não ganhou dependência de outro mod.

Evidências deste ajuste ficam em `artifacts/phase05-6-default-off/`; artefatos anteriores
da05.6 foram preservados. O SHA inicial `86C97D50D0A61C83FB94854DC63FB1AA74B1722359475155DCE97D259C940386`
foi substituído pelo novo SHA da seção de verificação abaixo. A0.4.0 continua não instalada.

## Resultado e escopo

A0.4.0 contém compensação somente para uma compra física offline no Local Market com
evidência completa. Delivery continua inteiramente nativo; os hooks de seu carrinho apenas
invalidam candidatos pendentes, sem adaptar pedidos, cobrança, entrega ou limpeza. Scanner,
Scannable, tablet, promoções, multiplayer e origem desconhecida não recebem compensação.
Loading Service continua independente, sem dependência obrigatória nem requisito de veículo.

O carrinho nativo permanece a única fonte da HUD. O único ponto que pode alterar o jogo é
`WholesaleSyncNative.Reduce`: uma chamada `CartManager.ReduceCart(itemExistente, PRODUCT)`.
Nenhum dicionário, preço, estoque, dinheiro ou save é escrito pelo plugin. Não há atualização
artificial da interface após a redução; o polling aprovado da0.3.0 acompanha a fonte nativa.

**Limite de validação:** testes puros e auditoria estática não demonstram execução dos novos
detours IL2CPP, de HoldingInteract/MoneyTransition ou da redução/UI no jogo. Os experimentos
reais anteriores comprovam a necessidade da compensação para aquela rota, não o funcionamento
da DLL nova. A instalação e validação manual da0.4.0 continuam dependendo de autorização.

## Referências e decisões

Foram utilizadas as investigações05/05.1, instalação05.2, auditorias05.3/05.4, desenho05.5,
mapa de integração, arquitetura e fontes existentes. As capturas preservadas, sem abrir o
log ativo, fornecem tomate187/attempt189/UID652 e cenoura169/attempt214/UID653. Custos reais
registrados15.366757 e5.0941434, débitos visuais15,37 e5,09; cenoura permaneceu9, total35.
Detalhes e hashes das evidências continuam nos relatórios originais, que não foram alterados.

O pedido05.6 autoriza implementar a proposta simplificada e substitui a exigência anterior
de encerrar todas as experiências diagnósticas antes de codificar. As lacunas de runtime
continuam declaradas. A implementação não fabrica sinais para habilitar o recurso.

Plano/ledger: `docs/phase-05.6-plan.md` e `artifacts/phase05-6/progress.md`. Foi mantido o
ramo existente `foundation/phase-01`, sem commits/worktree, dentro do repositório solicitado.
SDK8.0.428 existente, alvo net6/x64, C#10 e testes net8. HarmonyX já fornecido pelo BepInEx
é referenciado com Private=false; nenhum pacote, SDK ou mod foi instalado.

## Arquitetura implementada

| Arquivo | Responsabilidade |
| --- | --- |
| `src/SmartWholesale/WholesaleSyncCore.cs` | Regras reais de correlação e confirmação, tokens/árvore síncrona, snapshots, dedupe por mundo/UID, fila e pós-verificação |
| `src/SmartWholesale/WholesaleSyncNative.cs` | Leituras nativas delimitadas, contexto offline/local, saldo em memória, caixa, mapping e único executor ReduceCart |
| `src/SmartWholesale/WholesaleSyncRuntime.cs` | Registro dos34 pares de hooks, fingerprint, inventário, thread Unity, lifecycle e componente de despacho |
| `src/SmartWholesale/WholesaleSyncHooks.cs` | Adaptadores void, argumentos por valor, apenas __state próprio out; nenhum salto do original, transpiler ou finalizer |
| `src/SmartWholesale/WholesaleSyncConfiguration.cs` | Padrão false e gate/cancelamento compartilhado pela configuração e adaptadores, sem limpar UIDs |
| `src/SmartWholesale/Plugin.cs` | Metadados0.4.0, início/isolamento/desligamento da sincronização e configuração própria |
| `src/SmartWholesale/SmartWholesale.csproj` | Versões0.4.0 e referência local0Harmony |
| `tests/SmartWholesale.Sync.Checks/` e `SmartWholesale.sln` | Console que compila diretamente o núcleo de produção, incluído na solução |
| `scripts/Test-Plugin.ps1` | Contrato Cecil atualizado para uma única superfície de mutação e HUD somente de leitura |
| `CHANGELOG.md`, `docs/architecture.md`, `docs/integration-map.md` | Documentação da integração e limites; este relatório e plano completam a entrega |

CartReader, CartSnapshot, HudBehaviour, ShoppingHud, HudLayout/HudVisibility/ProductLabel,
WarehouseReader/Audit/Stock e testes anteriores não foram refatorados nem alterados.
O Observer0.1.0, seus scripts/projeto/fontes e documentação prévia permanecem preservados.

## Fluxo de confirmação

1. Na entrada de Interact físico externo: hold=true/custom=false, jogador local e contexto
   offline conhecido, scanner/tablet/computador inativos. Captura snapshot completo antes
   do corpo e dos gates; não substitui o baseline na entrada de Purchase.
2. Requer HoldingInteract do mesmo PurchasableProduct como pai imediato de Purchase.
   O IPurchaser deve ser o PlayerPurchaser do componente de interação local. Essa relação
   também corresponde ao caminho estático de HoldingInteract investigado. Não comparar
   ponteiro de PlayerInstance com ponteiro de PlayerPurchaser como se fossem iguais.
3. Dentro de Purchase: exatamente um gate interno true com original executado, mesmo
   produto/comprador; um Spend contendo um ApplyTransaction do mesmo comprador/custo.
4. Dentro de Apply: uma MoneyTransition com delta negativo do custo e tipo SUPPLY_COSTS=2,
   original executado e retorno normal. Confere débito conforme seção seguinte.
5. Um SpawnBoxLocalMarket filho de Purchase retorna Box/Data válidas, ProductID igual e
   UID bruto positivo. O Interact interno deve encontrar os mesmos Box/Data/UID/ProductID.
6. Purchase, HoldingInteract e Interact externo fecham normalmente com originais executados,
   ordem de escopos consistente e sem invalidação. Nenhum desses sinais sozinho confirma.
7. Reserva UID como aquisição vista; item ausente/estrutura ambígua é no-op terminal.
   Candidato elegível aguarda frame posterior ao início/fechamento síncrono da interação.
8. No dispatcher Unity: reconfirma contexto e fonte atual, revisão/snapshot/mapping e então
   faz uma única chamada nativa. Releitura exige exatamente−1 no alvo e nenhuma alteração
   de quantidade dos demais produtos/categorias. Com1, espera remoção do registro.

Prefix/Postfix não são compras; Spend/Apply não são duas cobranças. Interact interno não
abre compra. Spawn fora dessa árvore, callbacks, notificação ou caixa já existente não
geram candidato. Sem Postfix normal, escopo expira e não confirma aquisição.

## Critério de débito e identificação da caixa

O núcleo exige saldo antes/depois de ApplyTransaction na mesma Progression existente,
finito, com queda efetiva e compatível com a operação Single `antes - cost`. Tolerância:
duas ULP no resultado, com custo maior que essa tolerância. Não usar percentual, centavos
arredondados, saldo isolado ou custo como identidade de compra. Uma transição extra ou
origem financeira incompatível invalida a tentativa, inclusive havendo caixa.

A fronteira lê `SaveManager.Progression.Money` após verificar singleton existente. Os
acessores de Progression/Money são campos gerados IL2CPP, verificados por Cecil; não
invoca MoneyManager.Money, CachedMoney ou setter. A resolução de singleton usa o padrão
HasInstance→Instance existente no projeto; sua adequação no mundo vivo segue pendente.
Nenhum arquivo de save é aberto. MoneyTransition pode retornar sem débito: nesse caso,
a evidência financeira falha e a lista não é reduzida.

Caixa: lê `Box.m_Data`, `BoxData.ProductID` e **m_UID bruto**, sem getter que possa gerar
UID. Guarda apenas identidades/valores gerenciados no contexto, não wrappers nativos entre
frames/saves. UID não é ViewID; não se deriva um do outro. Retorno nulo, ID incompatível,
UID<=0, múltiplas caixas ou interação interna divergente bloqueiam a compensação.

Não há leitura da flag nem chamada de helper do Loading Service. Veículo cheio, distante
ou falha de transporte não participam do predicado. Se o transporte impedir o retorno
normal da cadeia, a aquisição fica inconclusiva; não se presume reembolso ou rollback.

## API nativa e mapping

A semântica da investigação foi reconferida contra o código nativo preservado: ReduceCart
encaminha para MarketShoppingCart.ReduceProduct, que compara FirstItemID e subtrai1,
atualiza preços/UI e chama RemoveProduct quando count<=0. Há rede implícita em sessão
conectada, motivo para bloquear esse modo. Não chamar também métodos internos/Network,
setters de quantidade, UI ou callbacks para completar o trabalho.

Ler as quatro listas de CartData, todos os pares e identidades. Para o alvo, exigir um
único registro de ProductInCarts, uma única chave Products igual ao ProductID adquirido,
FirstItemID correspondente, quantidade positiva e ausência de outro registro com o mesmo
ID/FirstItemID. Resolve novamente a instância nativa existente no executor; não cria item.
Contagem agregada de produtos também precisa concordar com o total nativo em caixas.

Dados nulos, incompletos, multichave/duplicados, produtos bakery, IDs inconsistentes ou
limites excedidos ficam sem compensação. Nenhuma conversão de unidades/peso/preço em caixas.
Não há comprovação universal para todas as categorias; categorias especiais/remapeadas
continuam exigindo investigação própria. Nenhuma caixa em mão/veículo é somada ao armazém.

## Deduplicação, fila e concorrência

SessionId novo por carga do coordenador; WorldEpoch por fronteira de save/mundo, sem
identificador de save persistido/lido. AttemptId/token monotônico local. O conjunto de UIDs
é restrito a essa sessão/mundo; um AttemptId novo não autoriza reusar uma UID vista.
Não deduplicar por ProductID/tempo; duas caixas do mesmo produto têm UIDs distintas.

UID é registrada antes de enfileirar/despachar e nunca reabre após ausência de produto,
leitura incerta, erro ou exceção. Uma chamada tentada consome a reserva mesmo se lançar
após modificar o carrinho. Não há retry, rollback, restauração de snapshot ou segunda API.
O sucesso exige pós-estado exato; resultado incerto desliga a sincronização até investigação.

Limites:16 níveis síncronos,16 candidatos,128 registros por lista/512 pares totais,
4096 UIDs por mundo,5s de validade. Não há LRU que permita repetir UID antiga. Saturação
do ledger desliga o recurso; excesso de fila/contexto invalida candidatos. Sem crescimento
ilimitado ou persistência. Mesmo mundo com CartData substituída não limpa UIDs consumidas.
Clear/ApplySaveData cancela contextos e renova WorldEpoch; Initialize invalida sem limpar UID.
Cena/player trocados cancelam pendências; retorno tardio não restaura contexto antigo.

Toda mutação relevante é marcada desde o Interact externo. Monitorados os onze alvos
centrais pedidos, além de TryAdd/AddProduct/Network, edição de CartItem/UI e variantes.
Os hooks de Purchase/PurchaseNetwork/CleanCart/Sync são apenas invalidação, sem adaptação
de delivery. Dentro da chamada própria só se aceita a sequência correspondente de
ReduceCart→ReduceProduct→RemoveProduct opcional, com mesmo registro/ID/PRODUCT; efeito
extra altera revisão e impede considerar o resultado seguro.

Alteração externa, mesmo9→8→9, bloqueia candidato. Snapshot final divergente também bloqueia
uma escrita direta persistente não observada por hook. Duas compras enfileiradas com
baseline9 usam somente pós-estados próprios verificados: primeira9→8, segunda revalida8
e faz8→7. O snapshot da segunda não é rebaseado se já foi capturado depois da primeira.
Isso é observação transitória, não segunda lista, projeção de estoque ou histórico persistente.

**Garantia limitada:** no máximo uma invocação do nosso executor por UID no mundo observado.
“Exatamente uma” redução é a pós-condição do caminho comprovado, não garantia de transação
global sob qualquer falha/mod. Escrita direta transitória revertida e redução assíncrona
tardia de terceiro podem escapar aos hooks e snapshots. Não se afirma que todo mod usa
os métodos monitorados; detectar interferência/incompatibilidade exige bloquear suporte,
sem tentar compensar por estimativa ou configurar o outro mod.

## Compatibilidade e isolamento

O startup verifica SHA-256 de GameAssembly e interop contra a versão investigada; mudança
desliga sincronização, preservando HUD. Resolve34 assinaturas exatas e instala somente
Prefix/Postfix de owner `smartwholesale.sync.localmarket.v040`. Não substitui argumentos,
retornos, delegates, métodos originais ou patches alheios. Unload remove somente owner próprio.
Lock serializa estado dos adaptadores; outra thread não lê Unity e invalida contexto.

Inventário de patches é conferido no startup, interação elegível e despacho. Patches de
assemblies desconhecidos ou transpilers/finalizers nos alvos bloqueiam a integração.
Os nomes conhecidos do conjunto auditado são aceitos; isso **não prova compatibilidade com
todas as versões futuras desses assemblies**. Mudança de mod requer nova validação.
Prioridade própria First para baseline e Last para leitura dos resultados; despacho adiado
permite concluir postfixes síncronos conhecidos sem depender da ordenação do Loading Service.

SmartScanner/Scannable não são alterados; o segundo não fornece ancestral HoldingInteract
na rota Update→Purchase e fica sem compensação. Notepad/Customer Counter permanecem intactos.
Observer é opcional, sem referência de projeto/assembly/dependência, consumo de log ou uso
do seu estado. Não foram adicionados RPCs ou dependências de mods; sessão conectada,
autoridade/contexto incertos e reconexão durante a cadeia bloqueiam compensação.

Configuração **própria e futura**, gerada somente quando a nova DLL for carregada:
`Synchronization.PhysicalPurchases=false` por padrão para entrada ausente. Desligar interrompe candidatos sem reabrir UIDs.
Nenhuma configuração instalada foi escrita nesta execução. Falhas do sincronizador são
isoladas e mantêm HUD, leitura de estoque e funcionamento manual.

## Testes e revisão

Testes novos compilam **WholesaleSyncCore.cs de produção**, não uma reprodução independente
da regra. Executam Enter/Exit/Flush reais, verificando argumentos do executor e estado
resultante; a chamada Unity é a única fronteira substituída pelo teste. O primeiro teste
foi observado falhar (esperado1, obtido0), depois passar com o núcleo implementado.

Cobertura: compra listada, ausente, rejeitada, débito ausente/incompatível, UID inválida,
produto divergente, rota desconhecida/scanner, Interact interno, reentrada, originais pulados,
duplicidade, últimas unidades, duas caixas pendentes/consecutivas, mutação antes/durante
Purchase e revertida, CartData/manager trocados, mapping multichave/duplicado/FirstID incorreto,
erro após reserva/escrita, pós-estado errado, outro produto/categoria alterados, expiração,
troca de mundo, conexão bloqueada e saturação. Transporte não faz parte do contrato;
casos de cheio/distância/falha exercitam a mesma aquisição paga sem exigir sinal veicular.

Resultados finais e SHA da Release estão registrados na seção de verificação abaixo e em
`artifacts/phase05-6/`. Os42 testes antigos cobrem as regras puras da HUD/estoque, não
renderização visual completa. Os22 do Observer foram executados sem alterar suas fontes.
Nenhum teste iniciou jogo, injetou DLL, comprou ou modificou save/estoque/carrinho real.

Revisão independente da implementação inicial05.6: **nenhum problema Critical/Important confirmado**. Dois
testes incompletos foram substituídos/reforçados por cadeia válida com apenas o fator
adverso alterado: mutação antes de Purchase e original Purchase pulado. Reviewer não
declarou execução real de Harmony/IL2CPP, callbacks da UI ou compatibilidade ao vivo.

## Verificação final e binário

| Verificação | Resultado |
| --- | --- |
| Solução Debug | Zero avisos e zero erros |
| Solução Release | Zero avisos e zero erros |
| Regras de sincronização/configuração de produção |52 testes aprovados |
| Regressões puras HUD/estoque |42 testes aprovados |
| Observer existente |22 testes aprovados, fontes preservadas |
| Total automatizado |116 verificações aprovadas |
| Auditoria Cecil |Padrão false, evento e gates de configuração;34 assinaturas exatas; saldo/UID por campo; único executor nativo; hooks void/argumentos por valor; sem dependência obrigatória de mod |
| Revisão independente | Sem Critical/Important; dois testes fracos corrigidos, sem pendência menor restante identificada |

Release final: `src/SmartWholesale/bin/Release/net6.0/SmartWholesale.dll`, **84.480bytes**.
SHA-256: `A495691A549F158B647619F5DFC5E31659892BC35FC01056E9A171BF155FC99A`.
Esse hash identifica a compilação no repositório; não é hash de uma DLL0.4.0 instalada.

Comandos utilizados, com a instalação local fornecida por `-GameDir`/`-p:GameDir`:

```powershell
& .tools/dotnet/dotnet.exe build SmartWholesale.sln -c Debug '-p:GameDir=<instalação>'
& .tools/dotnet/dotnet.exe build SmartWholesale.sln -c Release '-p:GameDir=<instalação>'
& .tools/dotnet/dotnet.exe run --project tests/SmartWholesale.Sync.Checks -c Release '-p:GameDir=<instalação>'
& .tools/dotnet/dotnet.exe run --project tests/SmartWholesale.Checks -c Release
& .tools/dotnet/dotnet.exe run --project tests/SmartWholesale.Observer.Checks -c Release
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Test-Plugin.ps1 -GameDir '<instalação>'
```

Bypass é somente do processo de verificação; nenhuma política do sistema foi alterada.
Logs e resultado de preservação: `artifacts/phase05-6/`, ignorado pelo Git. O baseline
lista64 arquivos preexistentes versionáveis, incluindo trabalho anterior não commitado.
Sete arquivos rastreados foram alterados intencionalmente conforme a tabela de arquitetura;
os57 restantes são conferidos por hash, tamanho e modificação na verificação final. Nenhum
relatório anterior das Fases05–05.5 ou fonte/script do Observer foi reescrito.
HEAD continua `f8b342593b72b66146b025c6511d02b9c9a30285`.

## Instalação e validação futuras — não executadas

Não há instalador nem lançamento automático. Após revisão e autorização explícita, planejar
uma sessão futura de instalação com o jogo já fechado pelo usuário; não encerrar a sessão
atual. Preservar DLL instalada0.3.0 e log com nomes exclusivos, comparar hash da Release
aprovada, substituir somente SmartWholesale.dll em sua pasta e verificar hash do destino.
Não copiar dependências ou alterar Observer/configurações de terceiros. Iniciar manualmente.

Primeiro conferir startup, fingerprint, ausência de erros e HUD aprovada. Depois, somente
com autorização/participação do usuário: uma caixa de produto listado (9→8), produto ausente,
última unidade e duas compras separadas; conferir saldo, UID, quantidade e log de sincronização.
Validar rejeição sem débito, transporte cheio/falho, troca de save, scanner/delivery sem
compensação e modificação manual concorrente em cenários separados e necessários ao jogador.
Não editar dinheiro/save ou provocar corrupção para fabricar testes.

A sincronização começa desligada em configuração nova. Validar primeiro a HUD/leitura
com false; para o experimento de compensação, habilitar explicitamente a opção própria
apenas na etapa autorizada. Se já houver true salvo, Bind o manterá; revisar esse valor
manualmente na futura preparação, sem assumir que o novo padrão substitui preferência antiga.

Rever visualmente posição/largura374, fontes/sprites, transparência/cores, total, scroll,
F8/Shift e configuração de tecla/escala, localização/fallback, ocultação por scanner/tablet/
computador/carrinho/pausa/menu/roda/item na mão, foco, troca de cena/save e estoque físico
com `—` quando inconsistente/especial. Manter polling350ms, gate100ms e estoque2s.

Se faltar confirmação, a lista não reduz; usar funcionamento manual e auditar a razão.
Resultado incerto após chamada não deve ser repetido. Não generalizar validação offline
para multiplayer, promoções, categorias especiais ou versões diferentes do jogo/mods.

**Encerramento:** aguardando revisão do usuário e autorização explícita para instalar.
