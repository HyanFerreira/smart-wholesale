# Fase 04 — 0.3.0, estoque físico na HUD

Especificação do usuário: tomate 187 confirmado fisicamente em 7/8; implementar algoritmo
genérico, sem valores fixos, sem ProductCount/tupla não confiável para contar caixas.

## Projeto

- Reutilizar WarehouseAudit com verificações estritas por produto; publicar pares imutáveis
  somente quando a amostra, atribuição, identidades, índices e capacidade forem consistentes.
- Caixas únicas por UID; capacidade por posição única etiquetada. Nulo/falha/duplicata/conflito
  não vira zero. Ausência de atribuição é indisponível, distinguível de capacidade zero válida.
- Posições sem etiqueta com caixas ficam indisponíveis para o produto, até confirmar cobertura.
- Bakery/freezers especiais ficam indisponíveis, com motivo, até validação estrutural/física.
  Produtos comuns/ponderados usam a mesma regra, sem conversão de conteúdo ou peso.
- Leitor funcional a cada 2 s independe do toggle de logs. Falha limpa dados antigos; UI principal
  preservada. Snapshot/estado limpos ao trocar de sessão/save. Excluir UIDs conhecidos nas mãos.
- Reutilizar texto da coluna existente, com cor e texto atualizados apenas quando o valor mudar.
  Preservar exatamente layout 374, estilos, margens, carrinho 350 ms, gate 100 ms e F8.

## Execução e verificação

- [x] Regressões: fixture exata do tomate; capacidades diferentes; zero/vazio; comuns/weighted;
  bakery; duplicatas, nulos, IDs, sem etiqueta/atribuição, falhas e excesso sem clamp;
  mudança de dados/produto/save. Observar falha antes da implementação.
- [x] Integrar leitor/publicação e apresentação, retirar nativePairRaw e leitura da tupla.
- [x] Compilar Debug/Release, executar testes e contrato somente leitura.
- [x] Revisão independente; corrigir achados materiais e registrar limites.
- [x] Atualizar documentação; instalar só a DLL com jogo fechado, backup e hashes.

Não iniciar o jogo, fazer compras/movimentações/alterações de save/etiquetas ou commits/push.
Executar no diretório solicitado preservando arquivos preexistentes não commitados.
Teste real confirmado: tomate 7/8. Demais cenários e render da 0.3.0 aguardam usuário.
