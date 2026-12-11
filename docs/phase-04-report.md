# Fase 04 — Smart Wholesale 0.3.0

Data: 2026-12-11, America/Sao_Paulo. **Implementada, compilada, revisada e instalada.**
Jogo fechado durante toda a substituição; não iniciado automaticamente. Após iniciar
manualmente, o usuário confirmou: **“Funcionou perfeitamente!”**, aprovando o funcionamento
da 0.3.0. Em seguida autorizou salvar o marco em commits separados por escopo.
Os cenários específicos abaixo não foram todos confirmados individualmente.

## Resultado e evidência física

A coluna reservada agora apresenta `(estoque físico/capacidade física)` independentemente
da quantidade no carrinho. A confirmação real do usuário para tomate é a referência:

| Posição no diagnóstico | BoxCount | RackedBoxDatas.Count | UIDs | Capacidade nativa |
| --- | ---: | ---: | --- | ---: |
| Rack 0, slot 0 | 4 | 4 | 36, 37, 38, 39 | 4 |
| Rack 0, slot 1 | 3 | 3 | 40, 41, 42 | 4 |
| Total | 7 | 7 | 7 identidades distintas | 8 |

ProductID 187, weighted=true, bakery=false. Duas posições etiquetadas, nenhuma caixa sem
etiqueta identificada, sem conflito de identidade/contagem. Resultado esperado **`(7/8)`**.
Nenhum valor ou desvio específico desse ID existe no código de produção.

Smart Scanner mostra Storage 291/336, Store 84/84 e Total 375/420. Os conteúdos das sete
caixas somam 291 (seis registros 42 e um 39). Esses números não são caixas físicas;
nenhuma divisão por unidades, peso ou nominal é feita. Etiquetas 20.2/14.8 não são usadas
como capacidade física. O retorno bruto da tupla nativa foi removido por não ser confiável.

## Implementação e APIs

`WarehouseReader` lê RackManager.m_Racks → Rack.RackSlots → RackSlot.Data.
Usa activeInHierarchy, IsPlacingMode e OwnRack para delimitar racks/slots válidos.
HasLabel e RackSlotData.ProductID definem atribuição; RackedBoxDatas fornece BoxData.UID
e ProductID. BoxCount é confrontado com o tamanho da lista, sem somar fontes duplicadas.

- Estoque = quantidade de UIDs positivos únicos de caixas físicas nos registros dos racks.
- Capacidade = soma de GetSlotBoxCapacity(slot, productID) por posição única etiquetada,
  incluindo posições vazias. Não usa a quantidade do carrinho.
- Índices GetAllRackslotsWithLabel e RackManager.RackSlots devem apontar para o mesmo
  conjunto de identidades dos slots percorridos; igualdade de contagens apenas não basta.
- PlayerManager.PlayerInstances → PlayerObjectHolder.CurrentObject → Box.Data identifica
  UIDs segurados. São excluídos; referência residual de rack causa `—`, sem soma parcial.
- Não enumera objetos de chão, caminhonete ou displays; não há varredura global da cena.
- IDManager.ProductSO/IsBakeryProduct e RackManager.m_FrozenBakeryProductIds fazem o gate
  conservador de categorias especiais. Nenhuma chamada a OnlyBoxesGetRackAmountEach.

`WarehouseAudit` mantém os motivos por produto. `WarehouseStock` publica valor imutável;
`WarehouseStockCache` retém somente IDs atuais e é descartado em falha/reset. Não armazena
wrappers nativos entre amostras ou dados persistentes em save.

Duplicidade de UID/ponteiro, identidade inválida, BoxCount divergente, lista nula,
ProductID conflitante, capacidade indisponível, índice divergente ou caixa sem etiqueta
produzem `—`. Ausência de atribuição também é `—`, distinta de capacidade zero nativa
num slot atribuído, que pode produzir `(0/0)`. Falha conhecida por produto afeta aquele
produto; estrutura global ilegível ou cobertura desconhecida invalida a amostra toda.
Estoque superior à capacidade preserva os valores reais e gera aviso; nenhum clamp.

## Categorias e limites

WeightedProductSO herda ProductSO; no tomate, UID identifica sete caixas mesmo com conteúdo
parcial. Comuns e ponderados usam o mesmo cálculo, condicionado à consistência estrutural.
Não se declara validação física de outros produtos ou de toda a categoria weighted.

Há m_FrozenBakeryProductIds e GetRackSlotIncludeFreezeBox, evidência de um caminho específico
de bakery/freezer cuja cobertura ainda não foi comprovada. IsBakeryProduct ou ID frozen
permanece `—`, sem combinar fontes. Índice frozen nulo impede classificar com segurança:
`UnsupportedCategory` e `frozenIndex=null` no log; nesse caso os demais números também
permanecem indisponíveis até haver evidência, em vez de assumir uma lista vazia.

Posições sem etiqueta com caixas invalidam o produto até comprovar cobertura/atribuição.
Atualização de referências nativas ao retirar/depositar caixas, holders remotos, outros
racks especiais e troca efetiva de save precisam de teste real. Não há promessa de
detecção universal de registros nativos obsoletos de chão/veículo.

## Interface e frequência

Preservados largura 374, topo esquerdo `(18,-18)`, margens, alpha 0.90, fontes 22/20/21/19,
sprites 32×32, cabeçalho, quantidade/total do carrinho, espaços, rolagem, F8 e gates.
Apenas texto/cor do componente de estoque existente são atualizados quando o valor muda:
positivo #89D6A2, zero #FF9167, indisponível branco alpha 0.45. Alinhamento à direita.
Nenhum novo controle ou texto explicativo na HUD.

Carrinho 350 ms e contexto 100 ms preservados; hash de CartReader.cs permaneceu
`CE362FB9C8B90FE731CE2DE4FB5736545A172F37356B9D17A777EAFC23F9957E`.
Armazém tem intervalo mínimo de 2 s, acionado pelo tick de carrinho (cerca de 2,1 s), mesmo
sem alterações no carrinho e com a HUD oculta. Tudo executa na thread Unity.
Diagnostics.Warehouse controla detalhes do log, sem desativar estoque. `[Warehouse]`
registra pares/motivos por mudança; falha global é limitada a aviso a cada 30 s.
Limites por amostra: 256 racks, 2048 slots, 8192 registros; detalhes até 12 slots e oito UIDs
por slot. Custo em execução ainda não medido; nenhuma varredura pesada por frame.

Falha limpa valores antigos; ID removido/reintroduzido não recupera cache anterior antes
do próximo poll. Cena, player ou CartData novos, ausência de player e OnDestroy limpam a
sessão. A integração real do ciclo de save continua no roteiro manual.

## Verificações executadas

- Debug e Release: sucesso, zero avisos e zero erros, SDK local 8.0.428, alvo net6.0 x64.
- **42 testes puros aprovados**, console net8, usando arquivos reais das regras.
- Fixture do tomate reproduz UIDs 36–42, 4/4+3/4 e conteúdos 291 ignorados no contador;
  repetida com outro ID para comprovar ausência de tratamento especial.
- Capacidades diferentes, posições vazias, zero atribuído, ausência de atribuição,
  parcial/ponderado/comum (identidade independente do conteúdo), bakery indisponível,
  duplicatas, contagem nula/divergente, conflitos de ID, falta de capacidade, sem etiqueta,
  excesso sem clamp, alteração de atribuição, estoque e remoção/reintrodução de produto.
- Cache testado com carrinho inalterado, valores imutáveis e limpeza usada por falha/save.
  Esses testes não simulam o carregamento nativo efetivo de save ou wrappers de categoria.
- Test-Plugin.ps1 aprovado na Release **e na DLL instalada**: consultas/getters permitidos,
  singleton correto, metadados 0.3.0, sem Harmony/BepInDependency. A tupla foi retirada da
  lista permitida. Não há dependências de SmartScanner, Notepad ou Loading Service.
- Revisão independente concluída: dois achados corrigidos (cache de ID removido e leituras
  diagnósticas no caminho funcional); nova revisão do cache e 42 testes sem bloqueios.

Testes sintéticos verificam regras, não renderização ou comportamento interno universal.
Não foram desativados/removidos mods para simular cenários de compatibilidade.
SmartScanner, scanner nativo, Notepad, Customer Counter e Loading Service não foram alterados.
Nenhuma compra, movimentação, alteração de etiqueta, dinheiro ou save realizada.

## Instalação verificada

Nenhum processo Supermarket ativo antes do inventário, imediatamente antes da cópia ou
após validação. Backup exclusivo, sem sobrescrever anteriores, em:

`artifacts/phase04/SmartWholesale-before-0.3.0-20261211T224225Z-871aa26c2fc8450484131216c90d5c8c.dll`

SHA-256 do backup 0.2.0:
`186A506F6A8938130CC2A11669952036D1224DE679D3FBE7E4FA2B0D3904B026`.
LogOutput.log anterior também preservado em phase04 com o mesmo sufixo.

Origem: `src/SmartWholesale/bin/Release/net6.0/SmartWholesale.dll`.
Destino na instalação Steam: `BepInEx/plugins/SmartWholesale/SmartWholesale.dll`.
Somente essa DLL foi substituída. SHA-256 idêntico na origem e destino:

`419B22899EF079BC6A48D8A9D4A8BEAEABE1957B2BA5EA9182FA93568B198AF8`

Tamanho instalado **40.448 bytes**; modificação **2026-12-11 19:41:53 -03:00**
(UTC 22:41:53.1854864). Inventário recursivo antes/depois: **579 arquivos**, nenhum
adicionado/removido; **578 demais arquivos idênticos em SHA-256, tamanho e data de modificação**,
incluindo outros plugins, configurações, carregador e arquivos do jogo.
Evidência local ignorada pelo Git em `artifacts/phase04/installation-20261211T224225Z-871aa26c2fc8450484131216c90d5c8c.json`
e inventário game-before com o mesmo sufixo.

## Aceitação e cenários adicionais

Funcionamento da 0.3.0 aprovado pelo usuário após a instalação. A lista abaixo permanece
como roteiro para cenários adicionais, sem presumir que todos foram executados nessa sessão.

Iniciar manualmente, carregar o mesmo save e deixar tomate no carrinho. Sem mudar estoque,
confirmar `(7/8)`, cor verde, legibilidade e preservação visual/contextual. Se aparecer `—`,
examinar `[Warehouse]` e o motivo antes de liberar qualquer dado divergente.

Depois, mediante participação do usuário: comparar um produto comum real; zero com etiqueta;
mudança natural de caixas/etiquetas, atualização com carrinho inalterado, retirada de caixa
sem inclusão de mão/chão/veículo, bakery permanecendo `—`, troca de save sem cache antigo,
F8/scroll/gates e compatibilidade com os mods ativos. Nenhum desses testes foi executado
automaticamente. A remoção pelo scanner continua manual, sem sincronização de compras.
