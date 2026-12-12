# Fase 05.12 — finalização do versionamento 0.4.2

2026-12-12. **Finalização exclusivamente de versão e documentação, concluída sem instalação.**
A implementação aprovada no [relatório da Fase 05.12](phase-05.12-hud-lifecycle-report.md)
foi preservada. A DLL instalada continua sendo a 0.4.1 anterior à intervenção de HUD.

## Alterações de identificação

| Origem / metadado | Antes | Final |
| --- | --- | --- |
| `src/SmartWholesale/SmartWholesale.csproj`: Version | 0.4.1 | **0.4.2** |
| AssemblyVersion | 0.4.1.0 | **0.4.2.0** |
| FileVersion | 0.4.1.0 | **0.4.2.0** |
| InformationalVersion gerado pelo SDK | 0.4.1 + revisão | **0.4.2+6aeb753fbcdd7b4099730301fb07e23794e25031** |
| `src/SmartWholesale/Plugin.cs`: BepInPlugin | 0.4.1 | **0.4.2** |
| Mensagem de inicialização em Plugin.Load | Smart Wholesale 0.4.1 loaded… | **Smart Wholesale 0.4.2 loaded…** |

InformationalVersion já era derivado de Version pelo SDK, com sufixo de revisão Git.
Esse padrão foi mantido, sem definir propriedade redundante ou editar fontes geradas.
O sufixo identifica o HEAD utilizado pelo SDK; não afirma que as alterações locais estejam
commitadas. Nenhum commit foi criado nesta intervenção.

Mensagem completa confirmada no IL de Debug e Release:

```text
Smart Wholesale 0.4.2 loaded; native cart HUD and read-only physical warehouse stock preserved.
```

Confirmação estática da identificação que será emitida: o jogo não foi iniciado e nenhum
log do jogo foi gerado, lido para validar carregamento ou alterado nesta finalização.

Arquivos editados nesta intervenção:

- `src/SmartWholesale/SmartWholesale.csproj`: somente os três valores de versão acima.
- `src/SmartWholesale/Plugin.cs`: somente versão BepInPlugin e texto de identificação.
- `README.md`, `CHANGELOG.md` e `docs/hud-implementation.md`: identificação atual 0.4.2.
- `docs/phase-05.12-hud-lifecycle-report.md`: nota de registro histórico e referência a este complemento.
- Este complemento: novo registro da finalização, auditorias e artefato final.

Referências históricas à 0.4.1, inclusive sua sincronização já existente, foram mantidas
como histórico/proveniência. Dependências, GUID do plugin, Observer, propriedades de build
não relacionadas à versão e todas as configurações/padrões permanecem iguais.

## Preservação do baseline e artefatos

Antes da primeira edição, foram registrados os hashes dos **80 arquivos de trabalho**
versionáveis da Fase 05.12, incluindo os arquivos novos ainda não commitados. A comparação
usa esse baseline aprovado, não o HEAD anterior à implementação da HUD.

Resultado: **74 arquivos idênticos, seis alterações autorizadas e zero alterações
inesperadas**, além deste complemento novo. Isso inclui os fontes de HUD, leitores,
CartSnapshot, sincronização, Observer, testes e script de auditoria IL, sem alterações.
Plugin.cs e csproj, comparados novamente após normalizar apenas 0.4.2 → 0.4.1,
ficam exatamente iguais às cópias anteriores; configurações e padrões estão preservados.

Foram também comparados **748 corpos de métodos** no total entre os binários anteriores
e finais de Debug/Release: IL idêntico, exceto pela mensagem de identificação de Plugin.Load.
Nenhum comportamento funcional foi modificado, refatorado, reorganizado ou otimizado.
Nenhuma inconsistência funcional que exigisse nova alteração foi identificada nesta auditoria.

O diretório `artifacts/hud-lifecycle/build` anterior foi copiado integralmente antes da
recompilação para:

`artifacts/hud-lifecycle/versioning-0.4.2-1a76e7b159d54d44b8db68abccc5c241/build-before/`

A DLL Release anterior permanece nesse backup, com 87.552 bytes e SHA-256:

`633A5F81FABDCE003AFE25AB41256D56ACCE82BB51E33973D966AC3BF1D0355B`

No mesmo diretório de versionamento, fora de `build-before`, estão
`baseline-phase05-12.json`, `source-audit.json`, `versioning-audit.txt`, saídas dos checks
em `validation-0.txt` a `validation-3.txt` e `artifact.json`. O manifesto registra também
o caminho absoluto local do artefato, sem introduzir caminhos pessoais na documentação
versionável. Backups e demais artefatos de fases anteriores foram preservados.

## Validação

| Verificação | Resultado |
| --- | --- |
| Build da solução Debug | **0 erros / 0 avisos** |
| Build da solução Release | **0 erros / 0 avisos** |
| Build de SmartWholesale.Observer.Checks Release | **0 erros / 0 avisos** |
| Checks principais | **50/50 aprovados** |
| Checks de sincronização | **65/65 aprovados** |
| Checks do Observer | **22/22 aprovados** |
| Auditoria IL existente `scripts/Test-Plugin.ps1` | Aprovada, incluindo 34 assinaturas de hooks, gates HUD e executor único |
| Auditoria adicional local `artifacts/hud-lifecycle/Audit-Versioning.ps1` | Baseline preservado, versões/log corretos nos dois builds e comparação dos métodos aprovada |
| `git diff --check` | Sem erros de whitespace |

Compilação no diretório isolado solicitado, usando as referências existentes via GameDir;
nenhuma dependência nova ou versão de outro componente foi introduzida.

Comandos principais, com `<GameDir>` substituído pela instalação existente:

```powershell
& .tools/dotnet/dotnet.exe build SmartWholesale.sln --artifacts-path artifacts/hud-lifecycle/build -c Debug '-p:GameDir=<GameDir>'
& .tools/dotnet/dotnet.exe build SmartWholesale.sln --artifacts-path artifacts/hud-lifecycle/build -c Release '-p:GameDir=<GameDir>'
& .tools/dotnet/dotnet.exe build tests/SmartWholesale.Observer.Checks --artifacts-path artifacts/hud-lifecycle/build -c Release
& .tools/dotnet/dotnet.exe artifacts/hud-lifecycle/build/bin/SmartWholesale.Checks/release/SmartWholesale.Checks.dll
& .tools/dotnet/dotnet.exe artifacts/hud-lifecycle/build/bin/SmartWholesale.Sync.Checks/release/SmartWholesale.Sync.Checks.dll
& .tools/dotnet/dotnet.exe artifacts/hud-lifecycle/build/bin/SmartWholesale.Observer.Checks/release/SmartWholesale.Observer.Checks.dll
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Test-Plugin.ps1 -GameDir '<GameDir>' -PluginPath artifacts/hud-lifecycle/build/bin/SmartWholesale/release/SmartWholesale.dll
powershell.exe -NoProfile -ExecutionPolicy Bypass -File artifacts/hud-lifecycle/Audit-Versioning.ps1
```

## DLL final

- Caminho relativo: `artifacts/hud-lifecycle/build/bin/SmartWholesale/release/SmartWholesale.dll`.
- Caminho absoluto: registrado em `artifact.json` no diretório de versionamento acima.
- Tamanho: **87.552 bytes**.
- SHA-256: **`FE49151960D2228D8B2BD991A1F79D8AB548AA2318FA22A89BA694EB7D719997`**.
- BepInPlugin: **0.4.2**; AssemblyVersion/FileVersion: **0.4.2.0**.
- InformationalVersion: **0.4.2+6aeb753fbcdd7b4099730301fb07e23794e25031**.

A DLL instalada 0.4.1 mantém SHA-256
`933F1CC4F0C91F164F76521DB97D7AAC1A0B66DBD88702971D93CF5D32A15CA9`, confirmado
por leitura ao final. Nenhuma DLL foi copiada para o jogo. Configurações, saves e logs não
foram alterados; o jogo não foi iniciado nem encerrado; nenhum commit/push foi realizado.

**Pronta para revisão e autorização explícita de instalação.** Compilação, testes e
auditoria estática não representam novo carregamento/validação em jogo. A finalização não
amplia o escopo funcional nem elimina as limitações de execução já registradas na Fase 05.12.
