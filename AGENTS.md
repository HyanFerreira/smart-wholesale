# Smart Wholesale — regras permanentes

- **KISS:** simplicidade; sem camadas, interfaces ou frameworks sem necessidade demonstrada.
- **Single Source of Truth:** o carrinho nativo é a única lista. Nunca criar editor independente,
  cadastro manual, banco de dados, lista persistente paralela ou histórico próprio de compras.
- **Native UI First:** reutilizar sprites, nomes localizados, fontes e componentes nativos quando
  simples e seguro. Uma HUD própria com a mesma identidade visual é permitida.
- **Compatibility First:** preservar scanner, delivery, multiplayer e outros mods; não substituir
  métodos originais nem assumir autoridade sobre transações de rede.
- **Zero Hard Dependencies:** somente o carregador necessário; SmartScanner sempre opcional.
- **Event Driven:** preferir eventos; na ausência deles, hooks pontuais validados e atualização
  consolidada. Não fazer buscas globais, reflexão ou reconstrução da HUD por frame.
- **Fail Safe:** falhas isolam/desativam a integração afetada, sem comprometer o jogo; nunca
  compensar uma falha tentando inventar uma compra ou alterar saldo/saves.
- **Evidence Driven:** registrar assembly, assinatura e evidência; diferenciar assinatura,
  hipótese e comportamento observado. Nunca inventar classes ou APIs.
- **Performance First:** cache por sessão/idioma, reutilização de linhas; invalidar no ciclo de vida.
- **Localization First:** nomes localizados do jogo e textos próprios em português/inglês.
- **Security First:** sem telemetria, rede no plugin ou transmissão de dados pessoais.
- **Minimal Scope:** não desenvolver fases futuras automaticamente.

## Visual aprovado e unidades

HUD compacta no extremo esquerdo, fundo escuro semitransparente `#303238`, cantos discretos,
texto branco, divisor `#55575C`, colunas alinhadas e quantidades à direita:

```text
🛒 Lista de compras                  25
─────────────────────────────────────
[sprite] Cenoura             9x (0/8)
[sprite] Cebola              4x (2/6)
```

O emoji do cabeçalho é referência; produtos usam sprites originais, nunca emojis.
Cabeçalho = total de caixas no carrinho; `9x` = caixas daquele ID; `(0/8)` = caixas físicas
atuais/capacidade física total das posições atribuídas no armazém. Não dividir unidades
nominais para inventar capacidade. Caixa parcial continua ocupando uma posição física.
Vazio `#FF9167`, existente `#89D6A2`; altura máxima responsiva e rolagem discreta.
Sem botões, formulários ou editor. Não substituir arbitrariamente este conceito.

## Segurança e desenvolvimento

Na Fase 01, jogo/mods/configurações/saves são somente leitura. Não executar o jogo, instalar
plugin, aplicar patches ou implementar HUD/carrinho/sincronização. Não instalar mods,
usar Docker, alterar Steam, fazer commits/push ou criar remoto sem nova instrução explícita.
Não versionar DLLs proprietárias, código de terceiros sem permissão, logs brutos ou caminhos
pessoais. Referências via `GameDir`; sem cópia/instalação automática no jogo.
Compilar Debug e Release; sucesso de build não comprova compatibilidade em execução.
Documentação detalhada em `docs/`; registrar pendências antes de declarar investigação concluída.

Fase 02 autorizada: HUD somente de leitura, configuração própria e instalação explícita
apenas de SmartWholesale.dll em pasta própria. Inicializar o jogo para verificar carregamento
está autorizado; interação com produtos/compras/estoque exige participação do usuário.
Não implementar redução automática nesta fase. Indicadores não validados ficam indisponíveis,
sem estimativas apresentadas como fatos. Não fechar uma sessão do usuário para atualizar a DLL.
