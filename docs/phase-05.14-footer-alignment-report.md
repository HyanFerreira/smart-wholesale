# Ajuste visual do rodapé — Smart Wholesale 0.4.2

2026-12-12. **Implementado e compilado; não instalado.** A versão instalada foi testada
em jogo pelo usuário, que confirmou o funcionamento dos recursos e solicitou somente
a correção do alinhamento horizontal do rodapé. Nenhuma nova execução do jogo nesta intervenção.

## Causa e solução

O texto dos controles usava `MidlineLeft` em um retângulo de X=138 até X=358; o olho
ficava fixo em X=116. Assim, a sobra horizontal permanecia depois do texto, aproximando
o conjunto do centro do painel, embora a área disponível já terminasse à direita.

Alteração restrita a `src/SmartWholesale/ShoppingHud.cs`:

- Texto dos controles passa a `MidlineRight` no mesmo retângulo existente.
- Olho acompanha o início do texto renderizado, mantendo largura 18, altura 12 e
  intervalo de quatro unidades antes da tecla. A dimensão é obtida do próprio TMP,
  respeitando o auto sizing existente e a ToggleKey configurada.
- A malha do texto é atualizada explicitamente somente quando o texto dos controles muda,
  inclusive ao preparar uma HUD ainda oculta. Não há reconstrução da interface.
- Indicador esquerdo permanece em X=16, largura 96; controles terminam em X=358,
  preservando a margem direita de 16 unidades do painel de largura 374. A posição do
  grupo direito não usa o conteúdo nem a largura renderizada do indicador esquerdo.

A distribuição foi obtida com os retângulos já existentes, sem introduzir containers,
LayoutGroups ou alterações à hierarquia. O texto encosta no limite direito da área útil;
o olho se desloca junto ao texto, preservando o conjunto como grupo.

Não foram alterados altura/largura do painel, cores, alpha, fontes, tamanhos configurados,
auto sizing, conteúdo dos controles, sprites, coordenadas verticais ou espaçamentos gerais.
Seis produtos, CTRL + Scroll, F8, visibilidade da sacola, leitores, carrinho, sincronização,
Observer, configurações e metadados 0.4.2 permanecem preservados.

## Builds e validação

| Verificação | Resultado |
| --- | --- |
| Solução Debug | Sucesso, **0 erros / 0 avisos** |
| Solução Release | Sucesso, **0 erros / 0 avisos** |
| Checks principais (HUD/estoque) | **50/50 aprovados** |
| Checks de sincronização | **65/65 aprovados** |
| `scripts/Test-Plugin.ps1` na DLL nova | Aprovado, incluindo gates HUD, executor único e 34 assinaturas nativas |
| Auditoria do diff específico desta intervenção | Apenas alinhamento do texto e posicionamento horizontal do olho |
| Comparação SHA-256 com baseline de entrada | **81 arquivos preexistentes preservados; somente ShoppingHud.cs alterado** |
| `git diff --check` | Sem erros de whitespace |

Os arquivos de testes e o script de auditoria não foram modificados. Não foi acrescentado
teste que apenas replique a fórmula de posicionamento. Os checks existentes validam as
regras funcionais; não verificam renderização do TMP no Unity. A confirmação visual final
do alinhamento permanece pendente da instalação autorizada e da observação em jogo.

Builds em diretório novo: `artifacts/footer-alignment/build/`, com referências existentes
via GameDir. O build e a DLL aprovados anteriormente em `artifacts/hud-lifecycle/build/`
não foram sobrescritos. Baseline e cópia anterior de ShoppingHud.cs preservados em:

`artifacts/footer-alignment/537b94d4994f4ee595d240399e1236b5/`

Esse diretório também contém `artifact.json`, com caminho absoluto, tamanho e hash.

## Artefato Release

- Caminho relativo: `artifacts/footer-alignment/build/bin/SmartWholesale/release/SmartWholesale.dll`.
- Tamanho: **87.552 bytes**.
- SHA-256: **`6791361EF040BC8EB8EEFBE90F620ED5AF3ED0B1DB1044EDC0BC0CA390A73AFD`**.
- Versão mantida: **0.4.2**, AssemblyVersion/FileVersion **0.4.2.0**.

DLL instalada e artefato anterior preservados, ambos com SHA-256:

`FE49151960D2228D8B2BD991A1F79D8AB548AA2318FA22A89BA694EB7D719997`

Arquivos versionáveis modificados nesta intervenção: **ShoppingHud.cs e este relatório novo**.
Não houve instalação, início/encerramento do jogo, alteração de configuração/save/log,
edição de outros fontes, commit ou push. **Aguardar autorização explícita para instalação.**
