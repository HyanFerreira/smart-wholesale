# Fase 03 — 0.2.0, largura e diagnóstico do armazém

Pedido Fase 03 e confirmação posterior do usuário autorizam diagnóstico somente de leitura
e instalação para validação manual. Não iniciar jogo, comprar, mover caixas, alterar etiquetas,
saves, configurações de terceiros, commits ou push. A 0.1.1 está aprovada pelo usuário.

## Decisões

- Reduzir largura lógica de 440 para 374 (15%), mantendo escala, margens (18,-18), fontes,
  sprites, transparência, altura e rolagem. Redistribuir colunas; ellipsis somente no nome.
- Investigar wrappers locais; o corpo nativo de BoxCount/GetSlotBoxCapacity não é revelado.
- Diagnóstico visita registros dos racks físicos do RackManager, não cena/prateleiras/chão.
  Capturar estado da etiqueta, ProductID, BoxCount, RackedBoxDatas e capacidade nativa.
- Contar candidatos por identidade física, sem somar BoxCount à lista, sem conversão de unidades.
  Verificar explicitamente caixas em posições sem etiqueta e divergências de atribuição.
- Polling controlado de 2 s apenas para IDs do carrinho, thread Unity, logs por mudança.
- Manter `—` na HUD até confronto real com o usuário. Não criar opção para burlar validação.

## Etapas

- [x] Ler contexto e inspecionar assinaturas/metadados/wrappers da instalação atual.
- [x] Confirmar participação do usuário e limites do diagnóstico antes da exibição numérica.
- [x] Testar regras de deduplicação física, capacidade, ausência de etiqueta e inconsistências.
- [x] Implementar diagnóstico protegido e limitar logs/frequência sem interferir no carrinho.
- [x] Ajustar largura e colunas, preservando margens/fontes/sprites/gates.
- [x] Compilar Debug/Release, testes e contrato estático somente leitura; revisar.
- [x] Documentar investigação e validação pendente; instalar exclusivamente DLL com backup.
- [ ] Comparar APIs com um produto real após inicialização manual pelo usuário (pendente).

## Critérios de revisão

Falha do diagnóstico não pode ocultar a HUD principal; não confundir caixas parciais com
frações; não duplicar box/slot referenciado várias vezes; nenhuma perda de informação sobre
estoque sem etiqueta; logs não são validação física nem dados para exibição automática.
