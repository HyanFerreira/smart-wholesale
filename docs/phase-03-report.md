# Fase 03 — 0.2.0 preparada para validação manual

Atualização posterior: o usuário confirmou tomate em **7 caixas de 8**, duas posições 4/4 e
3/4, UIDs 36–42. A largura 374 foi aprovada. A implementação decorrente está no
[relatório da Fase 04](phase-04-report.md); o conteúdo abaixo registra a entrega histórica.

Data: 2026-12-11, America/Sao_Paulo. **HUD mais compacta e diagnóstico instalados. Valores
reais de armazém ainda não liberados; a validação física desta fase permanece pendente.**

O usuário confirmou a aprovação da base 0.1.1 e autorizou preparar diagnóstico somente de
leitura. Depois de instalar, ele iniciará manualmente e informará um produto real, caixas,
posições etiquetadas e capacidade individual. Qualquer divergência será investigada antes
de implementar/liberar números na HUD. Até lá, manter `—`, sem estimativas ou bypass.

## Largura e preservação visual

Largura lógica **440 → 374**, exatamente 15% menor. A escala por resolução/configuração
continua a mesma; não se fixou largura em pixels da captura. Preservados anchor/pivot top-left,
offset `(18,-18)`, fontes 22/20/21/19, sprites de produto 32×32, alpha 0.90, divisor, cores,
altura por quantidade de linhas, viewport/rolagem e atalho Shift+F8.

Colunas derivadas da nova largura, sem deslocar quantidade por nome longo: nome com ellipsis,
caixas à direita, espaço reservado para a futura métrica. Cabeçalho/total permanecem em áreas
próprias com os mesmos tamanhos de fonte. A comparação visual com o limite vermelho e a
legibilidade na resolução/escala atual aguardam o usuário; não foram aprovadas por screenshot.

## Diagnóstico de armazém

APIs reais e assinaturas completas em
[warehouse-inventory-investigation.md](warehouse-inventory-investigation.md).
Leituras principais: RackManager.m_Racks, Rack.RackSlots/IsPlacingMode, RackSlot.Data/HasLabel,
RackSlotData.ProductID/BoxCount/RackedBoxDatas, BoxData.ProductID/UID/ProductCount,
InventoryManager.GetSlotBoxCapacity(RackSlot,int) e índices/totais nativos para comparação.

- **Estoque candidato:** registros de caixas únicos por identidade nas posições de rack
  visitadas, identificados por BoxData.ProductID. Não soma BoxCount à mesma lista de caixas.
- **Capacidade candidata:** soma de GetSlotBoxCapacity nas posições únicas etiquetadas para
  aquele ID. Não divide unidades/peso nem limita estoque artificialmente à capacidade.
- **Sem etiqueta:** também visitado; caixas são registradas à parte como unlabelledBoxes,
  sem atribuir automaticamente capacidade. Ausência de atribuição difere de capacidade zero.
- **Vazia atribuída:** contabiliza atribuição/capacidade candidata, distinguindo lista vazia
  de null/incompleta. Divergência de IDs, contagens ou identidades produz diagnóstico explícito.
- **Parciais/bakery/ponderados:** um registro candidato é uma caixa, sem conversão de conteúdo.
  A validade dessa representação nas categorias/racks especiais ainda precisa ser comprovada.

Tudo é **candidato não verificado**, inclusive quando as checagens internas não encontram
problemas. O código de diagnóstico não fornece esses valores ao render da HUD. Não foram
implementadas ainda a apresentação `(atual/capacidade)` ou as cores verde/laranja de estoque.

## Atualização e desempenho

Carrinho: mesmo polling 350 ms. Contexto/F8: gate 100 ms da 0.1.1 preservado.
Diagnóstico: **2 s**, thread Unity, independentemente de alteração do carrinho. Logs só quando
mudam, IDs restritos ao carrinho, sem adicionar produtos por existirem no armazém. Sem busca
de cena por frame ou dependências de outros mods.
Há limites explícitos de racks/slots/caixas e truncamento de detalhes; erros do diagnóstico
são capturados internamente e não afetam a HUD principal. Custo real ainda não medido em jogo.

Configuração própria nova: `Diagnostics.Warehouse=true`, para logs temporários. As opções
ShowByDefault, ToggleKey e Scale foram preservadas. Nenhum arquivo de configuração foi alterado
durante a instalação; a nova chave própria será gerada pelo BepInEx ao iniciar manualmente.

## Evidências e testes separados

| Tipo | Resultado |
| --- | --- |
| Automatizados | **30 testes puros aprovados**, incluindo regressões anteriores, capacidade agregada, referências/UIDs duplicados e conflitantes, posições sem etiqueta, ausência de dados e excesso não limitado |
| Compilação | **Debug e Release: zero avisos / zero erros**, SDK existente, sem pacotes novos |
| Estático | Contrato Cecil somente leitura, singleton correto, nenhuma chamada Harmony/BepInDependency; versão do artefato confere com o projeto |
| Regressão de fonte | CartReader preservado: SHA-256 `CE362FB9C8B90FE731CE2DE4FB5736545A172F37356B9D17A777EAFC23F9957E` antes/depois |
| Revisão independente | Encontrou conflito de identidades descartado sem aviso; corrigido com regressão RED→GREEN e flags explícitas. Nenhuma regressão concreta de largura/gates ou liberação de números encontrada |
| Execução 0.2.0 | **Não realizada**: jogo não foi iniciado, nenhum teste físico aprovado |

O teste de contrato agora rejeita uma DLL antiga cujo metadado não corresponda à versão do
projeto, evitando aceitar uma saída anterior após falha de compilação. As regras puras usam
dados sintéticos e não provam BoxCount/GetSlotBoxCapacity nativos em execução.

## Instalação e integridade

Jogo confirmado fechado antes/depois. Substituído exclusivamente
`BepInEx/plugins/SmartWholesale/SmartWholesale.dll`, **0.2.0**, **36.864 bytes**.
SHA-256 da origem e destino:
`186A506F6A8938130CC2A11669952036D1224DE679D3FBE7E4FA2B0D3904B026`.

Backup único da versão instalada 0.1.1:
`artifacts/phase03/SmartWholesale-before-0.2.0-20261211T221635Z-0d6767b01099421bb1d47e090640ce4f.dll`.
Log anterior preservado em
`artifacts/phase03/BepInEx-before-0.2.0-20261211T221635Z-0d6767b01099421bb1d47e090640ce4f.log`.
Backups anteriores mantidos; nenhuma remoção. Os outros **578 arquivos da instalação**
mantiveram hash, tamanho e data de modificação. Sem alterações de Steam, outros mods, saves,
dinheiro ou estoque, sem Docker/atualização de ferramentas/commits/push.

## Próximo passo dentro desta fase

1. Usuário inicia manualmente, escolhe um produto no carrinho e observa suas posições reais.
2. Informa nome, total de caixas, número de posições etiquetadas e capacidade de cada uma.
3. Consultar os registros `[Warehouse UNVERIFIED]` gerados; confrontar totais e detalhes.
4. Investigar diferenças, inclusive posições sem etiqueta, registros nulos, identidade de caixas,
   índices e ordem da tupla nativa. Não mover caixas/alterar etiquetas sem participação/autorização.
5. Somente após comprovação, implementar/liberar o indicador real e validar categorias especiais.

Pendentes: largura visual e cabeçalho/quantidades na escala atual, todos os cenários físicos
vazio/parcial/cheio/várias posições/sem atribuição, mudanças de caixa/etiqueta, bakery/ponderado,
save/multiplayer, desempenho e regressões em execução com os mods instalados. A base anterior
foi aprovada pelo usuário; esta versão exige conferência real antes de ser considerada aprovada.

Riscos: wrappers não revelam corpos nativos, GetSlotBoxCapacity é privado no jogo, registros
físicos e índices podem divergir durante sincronização, e racks/freezers especiais podem exigir
outra fonte nativa. Nenhuma dessas lacunas foi mascarada com zero, clamp ou estimativa.
Sincronização automática de compras continua fora de escopo. Aguardar os dados do usuário;
não avançar automaticamente para outra fase.
