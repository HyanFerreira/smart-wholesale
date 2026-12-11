# Armazém — investigação e resultado 0.3.0

## Conclusão da Fase 04 (substitui as pendências históricas abaixo)

O usuário confirmou fisicamente **tomate, ProductID 187, weighted=true e bakery=false**:
duas posições, 4 caixas/capacidade 4 e 3 caixas/capacidade 4; UIDs 36–42, todos únicos.
BoxCount e RackedBoxDatas.Count concordam (4 e 3); sem caixas não etiquetadas no diagnóstico.
Logo, estoque/capacidade físicos **7/8**, agora referência para a regra genérica.

Smart Scanner: Storage 291/336, Store 84/84, total 375/420. Os conteúdos das caixas são
42,42,42,42,42,42,39 (soma 291); são conteúdo, não contagem de caixas. Não é necessário nem
permitido deduzir caixas por divisão. As etiquetas 20.2/14.8 não entram no cálculo físico.
A tupla nativa repetia valores inválidos, como 539374688: a chamada OnlyBoxesGetRackAmountEach
foi removida do plugin e da lista de consultas permitidas. Não é fonte alternativa ou fallback.

**Fórmula implementada:** caixas = número de UIDs positivos únicos nos registros dos slots
ativos de racks ativos, fora do modo de posicionamento. Capacidade = soma de
GetSlotBoxCapacity(slot, productID) dos slots únicos etiquetados/atribuídos ao produto,
incluindo vazios. BoxCount deve concordar com o tamanho da lista; conflitos, duplicatas,
capacidade nula, caixa sem etiqueta ou índice divergente tornam o produto indisponível.
Sem atribuição é `—`; uma posição atribuída com capacidade nativa zero pode mostrar `(0/0)`.
Estoque maior que capacidade aparece sem limite artificial, acompanhado de aviso.

O leitor não enumera chão, caminhonete nem displays. UIDs de caixas em CurrentObject dos
PlayerObjectHolder de PlayerInstances são excluídos; referências de rack ainda apontando
para essas caixas provocam indisponibilidade, sem publicar uma soma parcial. A atualização
dos registros nativos ao retirar/depositar precisa de validação manual, inclusive multiplayer.
Listas globais ilegíveis impedem provar cobertura: a amostra toda fica indisponível.

Categorias: WeightedProductSO herda ProductSO; a identidade BoxData.UID/ProductID permanece
a mesma no tomate real. Caixas comuns/ponderadas passam pela mesma regra sem inspecionar
conteúdo. RackManager também expõe m_FrozenBakeryProductIds e GetRackSlotIncludeFreezeBox:
isso é evidência de caminho especial, não prova de inclusão nos racks comuns. Não misturar
essas fontes sem comprovar cobertura/deduplicação. IsBakeryProduct e IDs do índice frozen
ficam `—` nesta versão. Se esse índice estiver nulo, falta a classificação segura: `—`,
UnsupportedCategory e frozenIndex=null no log. Não se declara bakery ou outros produtos
fisicamente validados. Testes de categoria são sintéticos, sem wrappers Unity.

WarehouseReader executa na thread Unity a cada no mínimo 2 s (efetivamente cerca de 2,1 s
quando acionado pelo tick de 350 ms), mesmo sem mudança no carrinho e com logs desativados.
Compara a identidade dos slots percorridos com GetAllRackslotsWithLabel e RackManager.RackSlots,
não apenas quantidades. Falha por produto limpa aquele valor; falha global limpa toda projeção.
Troca de cena/player/CartData e ausência de player descartam o cache. Remover e reintroduzir
um ID não recupera uma leitura velha antes da próxima amostra. Não há cache persistido em save.

Logs atuais usam `[Warehouse]`, por mudança, com motivos e HUD=(x/y) ou `—`.
Diagnostics.Warehouse controla detalhes; inconsistências continuam sendo registradas.
Limites 256 racks/2048 slots/8192 registros por amostra permanecem. Custo real e ciclo de
vida efetivo de save ainda precisam ser medidos em jogo. Ver [relatório](phase-04-report.md).

## Histórico da investigação 0.2.0

Data: 2026-12-11. **Etapa de diagnóstico: nenhum valor de armazém foi liberado na HUD.**
O usuário confirmou que iniciará o jogo manualmente e fornecerá um produto real, caixas,
posições etiquetadas e capacidade por posição. Sem compras, movimentos ou alterações de save
para criar cenários. Comparar primeiro; investigar divergências antes de implementar/liberar
a apresentação numérica. Não há configuração para contornar essa validação.

## Evidências e classificação

Assembly: `BepInEx/interop/Assembly-CSharp.dll`, SHA-256
`7B02586E028541DB4A793D22C8C82246831A644BC7A34253B85E42300951BA33`, igual à investigação inicial.
Metadados completos em `artifacts/phase03/warehouse-signatures.txt`; wrappers locais estudados
com ILSpyCmd já instalado, sem atualizar ferramentas. Esses artefatos são ignorados pelo Git.

**Confirmado estaticamente:** tipos, membros e parâmetros abaixo, compilação e regras de
agregação sintéticas. **Inferido:** relação dessas superfícies com caixas/capacidade física.
**Não confirmado em execução:** semântica completa, inclusão de caixas especiais/sem etiqueta,
ordem dos totais da tupla e equivalência com a situação real do armazém.

## APIs efetivamente encontradas

Namespace global, salvo os tipos Unity/Il2CppSystem.
As listas/dicionários do jogo usam `Il2CppSystem.Collections.Generic`.

| Tipo | Membro / assinatura | Observação |
| --- | --- | --- |
| RackManager | `List<Rack> m_Racks` | Registro de racks, sem busca por cena |
| RackManager | `List<RackData> Data` | Modelo de dados disponível; não ler arquivos de save |
| RackManager | `Dictionary<int,List<RackSlot>> RackSlots` | Índice por produto; inclusão de posições vazias/sem etiqueta pendente |
| RackManager | `List<RackSlot> GetAllRackslotsWithLabel(int productID)` | Índice adicional para comparar com visita física |
| Rack | `List<RackSlot> RackSlots`, `RackData Data`, `bool IsPlacingMode` | IsPlacingMode é propriedade, não método |
| RackData | `List<RackSlotData> RackSlots`, `int FurnitureID` | Dados serializáveis ligados ao rack |
| RackSlot | `RackSlotData Data`, `Rack OwnRack`, `bool HasLabel` | Conferir vínculo ao rack e atribuição nativa |
| RackSlotData | `int ProductID`, `int BoxID` | ProductID não é substituído por um sentinel inventado |
| RackSlotData | `int BoxCount` | Getter nativo; corpo não está no wrapper |
| RackSlotData | `List<BoxData> RackedBoxDatas` | Campo nativo exposto; lista vazia e null são distinguidos |
| BoxData | `int ProductID`, `int UID`, `int ProductCount` | Identidade/produto e contagem interna bruta; não converter em caixas |
| InventoryManager | `int GetSlotBoxCapacity(RackSlot slot, int productID)` | Wrapper público de método nativo privado; sem reflexão/patch |
| InventoryManager | `Il2CppSystem.ValueTuple<int,int> OnlyBoxesGetRackAmountEach(int productID)` | Tupla registrada como raw, sem assumir ordem ou regras de inclusão |
| InventoryManager | `BoxSO BoxSOOfProduct(int productID)` | Identificado; não usado para inventar capacidade |
| BoxSO | `BoxGridLayout3D.GridLayout GridLayout` | GridLayout.boxCount existe, mas não foi adotado como capacidade universal |

RackSlot.Data referencia RackSlotData; esse modelo referencia BoxData mesmo quando não existem
GameObjects de caixas materializadas. `RackSlot.Boxes` não é utilizado como fonte universal.
O fato de ser uma lista de dados não prova, sozinho, quando ela é atualizada pelo jogo/rede.

ILSpy mostra BoxCount e GetSlotBoxCapacity encaminhando para `IL2CPP.il2cpp_runtime_invoke`.
Não há corpo C# original comprovando o cálculo. A assinatura privada no nativo é um risco
de manutenção; não implica que o resultado represente qualquer unidade presumida.

## Coleta implementada — somente diagnóstico

`WarehouseDiagnostics` visita `RackManager.m_Racks` uma vez por amostra, filtra racks ativos
fora de modo de posicionamento e percorre seus RackSlots. Confere OwnRack e Data. Deduplica
racks, slots e dados pelo ponteiro nativo dentro da amostra. Nenhum wrapper de jogo é guardado
entre amostras/saves. Somente IDs já presentes no carrinho geram candidatos/relatórios.

Para cada posição, coleta HasLabel, ProductID, BoxCount, RackedBoxDatas.Count e dados das caixas.
Consulta GetSlotBoxCapacity somente para atribuições de produtos no carrinho. Índices e tupla
nativa são registrados separadamente para descobrir lacunas da visita física, não somados.

Não varre prateleiras, cena, InventoryManager.Boxes, chão, veículo ou holder do jogador.
Isso evita incluí-los diretamente; ainda é necessário comprovar a atualização das referências
dos racks ao retirar/colocar caixas. Rack em transporte/posicionamento é excluído pela regra
candidata, a validar em execução.

### Fórmulas candidatas, não valores liberados

- `candidateBoxes(id)` = número de registros físicos únicos com BoxData.ProductID=id,
  encontrados nas posições visitadas. Uma caixa corresponde a um registro/identidade, não
  à divisão de unidades ou peso. UID positivo e ponteiro ajudam a deduplicar.
- `candidateCapacity(id)` = soma dos retornos não negativos de GetSlotBoxCapacity nas
  posições únicas com HasLabel=true e Data.ProductID=id.
- `assignedSlots(id)` distingue ausência de posições de uma posição com capacidade zero.
- `unlabelledBoxes(id)` é subconjunto das caixas candidatas encontrado em posições sem etiqueta.

BoxCount é uma **comparação de consistência** com a quantidade de registros, nunca uma parcela
somada aos mesmos registros. BoxData.ProductCount só aparece no log bruto para analisar caixa
parcial, bakery e ponderados. Não há arredondamento, conversão ou clamp de estoque/capacidade.

### Casos incertos preservados

- **Vazia etiquetada:** preserva atribuição/capacidade candidata mesmo sem caixas. Se a lista
  for null, não chamar BoxCount presumindo lista válida; registrar null e amostra incompleta.
- **Sem etiqueta:** visitar também posições fora do índice por produto; caixas são identificadas
  pelo ProductID de BoxData e registradas em unlabelledBoxes. Capacidade dessa posição não é
  atribuída artificialmente ao produto. Esse caso não é descartado silenciosamente.
- **Etiqueta e caixa com IDs diferentes:** marcar AssignmentMismatch em ambos os produtos
  presentes no carrinho; não alterar etiqueta nem forçar correspondência.
- **Duplicatas:** slot/dados repetidos não somam novamente; mesmo UID positivo ou ponteiro não
  cria outra caixa. Ponteiro com UID/produto conflitante e UID com produtos diferentes marcam
  IdentityConflict; rejeitar um conflito não reserva um novo UID e não suprime outro registro.
- **UID ausente, capacidade negativa/indisponível, contagens divergentes ou referências nulas:**
  sinalizar problemas, sem declarar o candidato verificado. Campo null não vira zero válido.
- **Atual maior que capacidade:** preservar os candidatos e investigar, inclusive caixas sem
  etiqueta; nenhum Math.Clamp oculta o caso.
- **Sem atribuição:** assignedSlots=0 difere de assignedSlots>0 com soma de capacidade=0.
  A representação final na HUD será decidida após conferir o comportamento real; hoje é `—`.
- **Bakery/ponderados/desmaterializadas:** algoritmo não divide unidades/peso e usa dados de
  caixas; inclusão correta em todos os tipos de racks/freezers ainda é pendência. Comparar
  nativePairRaw e labelIndexUnique com as posições físicas para localizar diferenças.

Consistência interna não equivale a validação física. `problems=None` significa somente que
as checagens implementadas não encontraram inconsistência nessa amostra, nunca que o valor
está aprovado para a HUD.

## Frequência, limites e isolamento

Config própria `Diagnostics.Warehouse=true` habilita a instrumentação temporária.
Com carrinho não vazio e leitura válida: amostra a cada **2 s**, na thread Unity, mesmo se a HUD
estiver oculta. Não depende de mudança do carrinho; alterações de caixas/etiquetas mudam os logs.
Relatório emitido somente quando seu conteúdo muda. Sem eventos/patches novos: os callbacks
de inventário/racks não têm cobertura comprovada para todas as mudanças de atribuição.

Limites por amostra: 256 racks, 2048 slots, 8192 registros de caixa. Detalhes: até 12 posições
por produto e oito caixas por posição; totais candidatos continuam considerando a amostra
completa dentro do orçamento. Truncamento dos detalhes é explícito. Exceder orçamento ou
falhar na leitura gera diagnóstico indisponível, com aviso limitado a 30 s; **não oculta,
destrói nem interrompe a HUD principal**. A desativação da instrumentação não libera números.

## Como comparar manualmente

1. Iniciar o jogo manualmente, carregar seu save e escolher um produto real já armazenado.
2. Mantê-lo no carrinho (se necessário, adicionar pelo scanner; sem comprar).
3. Informar nome, caixas observadas, quantidade de posições etiquetadas e capacidade de cada uma.
   Preferir inicialmente produto com poucas posições; não mover caixas ou etiquetas para testar.
4. Aguardar alguns segundos. O plugin escreve `[Warehouse UNVERIFIED]` no LogOutput.log.
5. Comparar candidateBoxes/candidateCapacity/assignedSlots/unlabelledBoxes, detalhes das posições,
   BoxCount, RackedBoxDatas, retorno GetSlotBoxCapacity, índice e tupla bruta.
6. Investigar qualquer diferença antes de liberar valores; continuar mostrando `—`.

Os índices rack/slot do log são ordinais da amostra, não nomes físicos persistentes.
`RackSlotsIndexRaw=-1` é marcador do diagnóstico para chave/lista indisponível, não estoque negativo.
`labelIndexState=null` não equivale a índice vazio confirmado.

Roteiro subsequente, mediante participação do usuário: posição vazia, parcial, cheia, várias
atribuições, nenhuma atribuição, zero estoque, mudança de caixas/etiqueta, bakery e ponderado.
Não produzir esses cenários automaticamente. Todos os testes reais permanecem pendentes.
