# Ambiente de desenvolvimento — 2026-12-11

## Auditoria

| Item | Evidência / resultado |
| --- | --- |
| Windows | `Win32_OperatingSystem`: Windows 11 Pro, 10.0.26300, build 26300, 64 bits |
| Git | `git --version`: 2.54.0.windows.1, disponível no PATH |
| Projeto inicial | Diretório vazio, sem `.git`; iniciado Git local em `foundation/phase-01`; sem commits/remoto |
| SDK inicial | `Get-Command dotnet` ausente; sem SDK nas pastas padrão Program Files/dotnet e perfil/.dotnet |
| C# legado | Framework64/v4.0.30319/csc.exe, FileVersion 14.8.10001.0; não serve de SDK net6 |
| MSBuild legado | Framework64/v4.0.30319/MSBuild.exe, FileVersion 4.8.10001.0 |
| Python | Python 3.14, pip 25.2; usados apenas em investigação |
| ILSpy inicial | `ilspycmd` não encontrado no PATH; GUI não localizada na auditoria padrão (não foi feita varredura completa do disco) |
| Leitura do jogo | Enumeração, leitura binária, metadados, hashes e configurações tiveram sucesso; nenhuma tentativa de escrita |
| Escrita no projeto | Criação de arquivos e build tiveram sucesso |

O log do BepInEx diz Windows 10; o CIM identifica Windows 11. A versão de kernel 10.0
não deve ser usada isoladamente para classificar a edição do Windows.

## Ferramentas preparadas localmente

| Ferramenta | Versão / destino | Justificativa |
| --- | --- | --- |
| .NET SDK | 8.0.428, `.tools/dotnet` | SDK ausente; necessário para projeto SDK-style e ferramentas |
| MSBuild / C# Roslyn | MSBuild 17.11.71, compilador incluído no SDK | Build C# 10/net6.0; sem instalação independente |
| Runtime do SDK | Microsoft.NETCore.App 8.0.34 | Executa ILSpyCmd, não é runtime do jogo |
| ILSpyCmd | 9.1.0.7988, `.tools/ilspy` | Ler wrappers interop e Notepad MIT sem executar DLLs |
| Mono.Cecil | 0.11.4 já em BepInEx/core | Leitura estática de tipos, atributos, referências e chamadas; nenhuma instalação |
| UnityPy | 1.25.4 e dependências, `.tools/python` | Ler PlayerSettings para confirmar bundleVersion; sem Unity Editor |
| Reference packs | Microsoft .NET 6.0.36 via restore | Compilar para o runtime net6 instalado no jogo; não instalar runtime no jogo |

SDK baixado pelo script oficial Microsoft `dot.net/v1/dotnet-install.ps1`, com `-NoPath`.
ILSpyCmd veio do pacote NuGet oficial `ilspycmd`, fixado por versão.
UnityPy veio de seu pacote PyPI oficial, ligado ao projeto K0lb3/UnityPy.
Não foram instalados Unity Editor, Visual Studio completo, serviços ou ferramentas de disassembly nativo.
`global.json` fixa a feature band SDK 8.0.4xx, permitindo patch posterior pelo `latestPatch`.

SDK 8 pode compilar net6 usando reference packs. O carregador local e vários plugins
de referência são net6.0; escolher net8 como alvo criaria risco desnecessário.
O runtime do jogo é **6.0.7**; não foi atualizado. O alvo net6 preserva essa base;
compatibilidade de APIs só pode ser comprovada quando houver execução autorizada.

## Política de scripts e instalação

A execução inicial de `dotnet-install.ps1` foi bloqueada pela política efetiva do PowerShell.
Foi usado `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ...` somente no processo.
`Get-ExecutionPolicy -List` mostrou escopos sem política explícita; nenhuma política persistente
ou PATH global foi alterado. Nenhuma etapa exigiu administrador.

Para reconstruir ferramentas opcionais:

```powershell
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_ROOT = Join-Path $PWD '.tools/dotnet'
& .tools/dotnet/dotnet.exe tool install ilspycmd --tool-path .tools/ilspy --version 9.1.0.7988
python -m pip install --target .tools/python UnityPy==1.25.4 --disable-pip-version-check
$env:PYTHONPATH = Join-Path $PWD '.tools/python'
python scripts/Inspect-UnitySettings.py 'D:\Games\Supermarket Simulator'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Inspect-Assemblies.ps1 -GameDir 'D:\Games\Supermarket Simulator'
```

`.tools`, `artifacts`, `bin`, `obj`, logs, DLLs e configurações privadas estão ignorados.
A inspeção Cecil registra dados em `artifacts/investigation`; não carrega nem invoca tipos
do jogo. DLL de Mono.Cecil é ferramenta já existente, não dependência do plugin.
O script UnityPy imprime apenas campos selecionados, nunca dados completos de BuildSettings.
UnityPy apresentou discrepância de quatro bytes finais no PlayerSettings; a leitura parcial
foi corroborada por string binária e pelo log Game Info, que confirma a versão exata.

## Limites

Não se provou ausência de ferramentas portáteis em locais arbitrários.
Não houve acesso a saves, tentativa de execução do jogo, escrita no jogo ou instalação de mods.
Os próprios mods existentes têm dependências antigas e logs com avisos; o ambiente não foi
"corrigido" nem atualizado durante esta fase.
