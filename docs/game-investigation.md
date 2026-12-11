# Investigação da instalação

Auditoria estática em 2026-12-11. Nas referências abaixo, `GameDir` significa a pasta da
instalação informada pelo usuário. Caminhos relativos evitam registrar dados pessoais.

## Identificação confirmada

| Dado | Resultado | Evidência |
| --- | --- | --- |
| Jogo | Supermarket Simulator, Nokta Games | `Supermarket Simulator_Data/app.info` e PlayerSettings |
| Versão | **v1.7.3(236)** | `BepInEx/LogOutput.log:122`, Game Info; `globalgamemanagers` PlayerSettings.bundleVersion e string em offset 2000 |
| Steam | AppID 2670630, Build ID **26240035** | `steamapps/appmanifest_2670630.acf`, campos buildid/TargetBuildID; nenhum dado de conta reproduzido |
| Unity | **6000.3.6f1** (`bbb010bdb8a3`) | UnityPlayer.dll ProductVersion, cabeçalho de globalgamemanagers e log |
| Arquitetura | x64 | PE Machine `0x8664` no executável e log Process bitness |
| Backend | IL2CPP | GameAssembly.dll + il2cpp_data/Metadata/global-metadata.dat; carregador e wrappers presentes |
| Carregador | **BepInEx 6.0.0-be.755** | AssemblyInformationalVersion e log; commit `3fab71a1914132a1ce3a545caf3192da603f2258` |
| Runtime hospedado | **.NET 6.0.7** | Log Runtime information; `dotnet/` na instalação |
| Harmony | **HarmonyX 2.10.2** | core/0Harmony.dll, assembly/file/informational version e canal HarmonyX no log |
| Il2CppInterop | **1.5.1-ci.829** | core/Il2CppInterop.Runtime.dll, assembly 1.5.1.0; commit `6d9007c18cc8440830379c5e1d5714085e7ec577` |

FileVersion do executável é a do Unity, **não** a versão comercial do jogo.
O log é de execução anterior, não de uma sessão iniciada nesta investigação.

## Estrutura real

- `GameAssembly.dll` (82.208.768 bytes), `UnityPlayer.dll`, executável x64.
- `Supermarket Simulator_Data/il2cpp_data/Metadata/global-metadata.dat`.
- `Supermarket Simulator_Data/Plugins/x86_64`, assets/níveis/StreamingAssets/Resources.
- `BepInEx/core`: carregador, HarmonyX, Il2CppInterop, Cpp2IL/LibCpp2IL 2022.1.0,
  AsmResolver 6.0.0, Cecil 0.11.4 e dependências.
- `BepInEx/interop`: **146 arquivos** na enumeração, incluindo Assembly-CSharp.dll,
  Assembly-CSharp-firstpass.dll, UnityEngine.*, Unity.TextMeshPro, Unity.Localization,
  Unity.InputSystem e PhotonUnityNetworking. Não há diretório Managed usado como fonte atual.
- `BepInEx/unity-libs`, `cache`, `config`, `plugins`, `patchers`, `ConfigurationManager`.
- Diretórios ocultos `.tobey.bepinex.pack` contêm plugins e patcher adicionais; foram incluídos
  na enumeração final com `-Force`.
- `dotnet/` contém o runtime CoreCLR local do pacote; não é um SDK de desenvolvimento.

`doorstop_config.ini`: enabled=true; target_assembly=`BepInEx/core/BepInEx.Unity.IL2CPP.dll`;
coreclr_path=`dotnet/coreclr.dll`; corlib_dir=`dotnet`. `.doorstop_version` presente.

## Logs e configurações

`BepInEx/LogOutput.log` (~95 KB na leitura) registra 15 plugins carregados e startup completo;
`BepInEx/ErrorLog.log` (132 bytes) tem mensagens Steam/breakpad, sem diagnóstico suficiente
para atribuir falha. Não reproduzir identificadores de conta presentes em logs.

Avisos preexistentes: `Class::Init signatures have been exhausted`, tipos Unity UIElements
não carregáveis e ReflectionTypeLoadException durante descoberta de tipos por HarmonyX.
Eles não provam falha de Smart Wholesale, que não foi carregado; exigem atenção em validação futura.

Configuração BepInEx: UpdateInteropAssemblies=true, ScanMethodRefs=true,
DumpDummyAssemblies=false, PreloadIL2CPPInteropAssemblies=true; log em disco habilitado.
Regeneração interop automática significa que hashes e assinaturas podem mudar após atualização.
Nenhuma configuração foi alterada.

## Impressões digitais

SHA-256 para relacionar a investigação aos arquivos observados:

| Arquivo relativo | SHA-256 |
| --- | --- |
| GameAssembly.dll | `B24E369FFE86433C198672A5E7A856D7C993BD941D5DB0F8EEDBFD2A4B66DC45` |
| Supermarket Simulator_Data/globalgamemanagers | `B5D8E825C0D708219365D28C25DFAC885B4DE069569E0C846442BBFD9DE176E6` |
| Supermarket Simulator_Data/il2cpp_data/Metadata/global-metadata.dat | `2A2AA98C48A09EC86604E9F151E5F83033A75618C896B4EFCE51C0D1818C08BE` |
| BepInEx/interop/Assembly-CSharp.dll | `7B02586E028541DB4A793D22C8C82246831A644BC7A34253B85E42300951BA33` |

Não foram gerados novos interop/dummy assemblies nem aplicado Cpp2IL ao binário nativo.
Os wrappers bastam para mapear superfícies públicas; não expõem o corpo original de compra.
A análise nativa mais profunda ou observação em execução é pendência, não pré-requisito
para compilar o plugin mínimo.
