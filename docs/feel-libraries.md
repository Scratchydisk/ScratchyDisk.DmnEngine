# FEEL libraries

DMN 1.7 adds FEEL libraries (§10.3.5): platform-independent declarations of functions that a model can import and call. The declaration fixes the library namespace, the library name, function names, parameter types and return types. The implementation is deliberately host-specific; the specification does not prescribe how a Java, Python or .NET runtime supplies it.

> **Status:** DMN 1.7 support is experimental while the specification is in Beta. The declaration format, import binding and provider mechanism may change when 1.7 is finalised.

This page covers the declaration format, the import syntax, and how the engine binds a host implementation.

## Library declaration

A library is a text declaration, not a DMN XML document:

```
namespace org.omg.feel.stringUtil;
stringLib {
    // Checks if str is empty ("" or null).
    function isEmpty(str: string) : boolean;
    // The capitalized str, null if str is null.
    function capitalize(str: string) : string
}
```

The declaration contains:

- a `namespace` and a library name (`stringLib`);
- one or more `function` declarations;
- a parameter list with names and FEEL types;
- a return type.

The functions have no bodies. Two libraries are distinct when their namespace and name differ.

## Importing a library

A DMN 1.7 model imports a library with the FEEL namespace as the import type:

```xml
<definitions xmlns="https://www.omg.org/spec/DMN/"
             dmnVersion="1.7"
             expressionLanguage="https://www.omg.org/spec/DMN/FEEL/">
  <import namespace="org.omg.feel.stringUtil"
          name="myLib"
          importType="https://www.omg.org/spec/DMN/FEEL/"
          locationURI="stringLib.feel"/>
  <decision id="d1" name="D1">
    <variable id="v1" name="D1" typeRef="boolean"/>
    <literalExpression id="le1"><text>myLib.isEmpty("")</text></literalExpression>
  </decision>
</definitions>
```

The import `name` is the prefix used in expressions. `myLib.isEmpty("")` calls the library function. An empty `name` puts the functions in the default namespace.

The engine also accepts the dated FEEL URI `https://www.omg.org/spec/DMN/20240513/FEEL/`.

## Supplying the implementation

The declaration and the implementation are separate. Parse the declaration, attach delegates, and register the library in the execution options:

```csharp
var library = FeelLibraryParser.ParseFile("stringLib.feel");

library.SetImplementation("isEmpty",
    args => string.IsNullOrEmpty(args[0] as string));
library.SetImplementation("capitalize",
    args => (args[0] as string)?.ToUpperInvariant());

var context = DmnExecutionContextFactory.CreateExecutionContext(definition,
    options => options.FeelLibraries.Add(library));

var result = context.ExecuteDecision("D1");
```

The engine binds each imported library as a FEEL context under the import alias. Positional and named arguments both work:

```
myLib.isEmpty("")
myLib.isEmpty(str: "")
```

A library can also be created programmatically without a declaration file:

```csharp
var library = new FeelLibrary("org.omg.feel.stringUtil", "stringLib");
library.AddFunction("isEmpty", new[] { "str" }, "boolean",
    args => string.IsNullOrEmpty(args[0] as string));
options.FeelLibraries.Add(library);
```

## CLI and testbed

Package a provider in an assembly:

```csharp
public sealed class MyFeelLibraries : IFeelLibraryProvider
{
    public IEnumerable<FeelLibrary> GetLibraries()
    {
        var library = new FeelLibrary("org.example.libraries", "math");
        library.AddFunction("double", new[] { "n" }, "number",
            args => Convert.ToDecimal(args[0]) * 2);
        yield return library;
    }
}
```

Pass the assembly to the tool:

```bash
# CLI
dmnrunner model.dmn --feel-library path/to/MyLibraries.dll

# Testbed: path-separator-delimited list
DMN_FEEL_LIBRARIES=path/to/MyLibraries.dll dotnet run --project ScratchyDisk.DmnEngine.Testbed
```

`FeelLibraryLoader` instantiates every public, concrete `IFeelLibraryProvider` with a parameterless constructor and registers the libraries it returns.

## Discovery

The library declaration can be found in three ways:

1. **`locationURI` on the import** — resolved relative to the importing DMN file and parsed when the definition is built.
2. **`DmnModelSet.LoadDirectory`** — indexes `*.feel` files by their declared namespace, so an import can resolve by namespace alone.
3. **Host registration** — `options.FeelLibraries` supplies both the declaration and the implementation by namespace.

If a namespace has more than one library, namespace-only resolution is ambiguous; use `locationURI` or register the intended library.

## Behaviour when something is missing

- No declaration and no registered library: execution fails with a clear error naming the import alias and namespace.
- A declaration is present but a function has no implementation: the model builds and imports, and invoking that function throws a clear evaluation error.
- A library declaration with no functions is rejected at parse time.
- A declaration whose namespace does not match the import namespace is rejected when the definition is built.

Declared parameter and return types are exposed through `FeelLibraryFunction.Parameters` and `ReturnType`. The evaluator uses the parameter names for named-argument invocation and checks arity; it does not statically type-check the arguments, because FEEL is dynamically typed.

## Scope

The engine implements the declaration format, import binding, file discovery and host registration. It does not load Java jars or Python modules; those are the platform-specific artifacts the specification leaves to the vendor. This is the 1.7 feature set; DMN 1.6 has no FEEL library imports.

Current limitations:

- FEEL library aliases must be unique across the root and imported models after flattening. Two models that use the same alias for different namespaces are reported as an error; rename one import.
- Declared types are metadata for named-argument and arity handling, not a static type system.

## References

- DMN 1.7 Beta 1 §10.3.5 — FEEL Libraries
- DMN 1.7 Beta 1 §6.3.3 — Import metamodel
- DMN 1.7 Beta 1 specification — <https://www.omg.org/spec/DMN/1.7/Beta1/PDF>
- Engine: `feel/libraries/FeelLibrary.cs`, `feel/libraries/FeelLibraryParser.cs`, `feel/libraries/FeelLibraryRegistry.cs`, `engine/definition/FeelLibraryImport.cs`, `engine/definition/FeelLibraryImportResolver.cs`
- Tests: `ScratchyDisk.DmnEngine.Test.Shared/unit/v17/FeelLibraryTests.cs`
- [FEEL and B-FEEL](feel-vs-b-feel.md)
