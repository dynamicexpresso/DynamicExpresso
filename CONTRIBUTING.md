# Contributing to Dynamic Expresso

## Build and test

With the .NET 10 SDK installed, run the NUnit suite from the repository root:

```sh
dotnet test test/DynamicExpresso.UnitTest -c Release -f net10.0
```

This command restores dependencies and builds the test project and library.
To run a single fixture, append `--filter FullyQualifiedName~LambdaExpressionTest`.
To save test results in TRX format, append `--logger trx`.

The [CI workflow](.github/workflows/ci.yml) also runs tests on .NET 8 and 9,
and on .NET Framework 4.6.2 on Windows. To test another target locally, install
its runtime and replace `net10.0` with the corresponding
[test project](test/DynamicExpresso.UnitTest/DynamicExpresso.UnitTest.csproj) target.

The Release build of the full solution also creates NuGet packages in
`src/DynamicExpresso.Core/bin/Release`:

```sh
dotnet build DynamicExpresso.sln -c Release
```

To package an existing Release build without rebuilding, run
`dotnet pack DynamicExpresso.sln -c Release --no-build`.

## Where to start

- [Interpreter](src/DynamicExpresso.Core/Interpreter.cs) is the public entry point for configuring the interpreter, parsing expressions and evaluating them.
- [Parser](src/DynamicExpresso.Core/Parsing/Parser.cs) turns expression text into .NET expression trees.
- [MethodResolution](src/DynamicExpresso.Core/Resolution/MethodResolution.cs) handles overload resolution.
- [Unit tests](test/DynamicExpresso.UnitTest) show how the interpreter handles supported expressions and reports errors.
- [Web shell](sample/DynamicExpressoWebShell/README.md) is a sample application for trying expressions interactively.

## Design principles

Dynamic Expresso implements a [subset of C#](README.md#limitations). Follow C# semantics
for supported features and explain any intentional differences. Preserve existing
expression behavior, public APIs and compatibility with .NET Standard 2.0.
Keep dependencies to a minimum.

Callers can pass expression trees to LINQ providers rather than execute them directly.
When changing how expressions are built, consider whether a provider can translate
the resulting tree even if the expression evaluates correctly in memory.

Preserve the documented [thread-safety guarantees](README.md#performance-and-multithreading)
and [security restrictions](README.md#security), including the default limits on reflection.

## Pull requests

- Describe the behavior before and after the change. For parser changes, include a small example expression and its expected result or error.
- Add a regression test for each bug fix. Cover invalid inputs as well as valid ones where relevant.
- Update the [README](README.md) for changes to supported syntax, public APIs, interpreter options or documented behavior.

## Releases and package publishing

Creating a [GitHub release](https://github.com/dynamicexpresso/DynamicExpresso/releases)
automatically triggers the [publishing workflow](.github/workflows/publish.yml)
for an official release.

| Release type | GitHub Packages | NuGet.org |
| --- | --- | --- |
| Snapshot | Yes | No |
| Official | Yes | Yes |

Manual runs default to a snapshot of `main`. To publish from a different
branch, tag or commit, set `ref`. For an official release, set `isSnapshot` to `false`.
