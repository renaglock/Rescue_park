# Analizadores de código

DLL de Roslyn que Unity corre al compilar nuestros assemblies (etiqueta `RoslynAnalyzer` en su `.meta`, sin plataformas). Las reglas que se activan, y por qué se apagan algunas, están en `Assets/Default.ruleset`.

| DLL | Paquete de NuGet | Versión | Licencia |
| --- | --- | --- | --- |
| `Microsoft.Unity.Analyzers.dll` | `Microsoft.Unity.Analyzers` | 1.28.0 | MIT |
| `Microsoft.CodeAnalysis.NetAnalyzers.dll` y `Microsoft.CodeAnalysis.CSharp.NetAnalyzers.dll` | `Microsoft.CodeAnalysis.NetAnalyzers` | 9.0.0 | MIT |

Las dos piden Roslyn 3.11 o más nuevo; Unity 6.3 compila con el 4.3. La 10 de NetAnalyzers cambia la forma del paquete y no se probó.

Para actualizar: baja el `.nupkg` de nuget.org, copia las DLL de `analyzers/dotnet/cs/` encima de estas (los `.meta` se quedan) y corrige la versión en esta tabla.
