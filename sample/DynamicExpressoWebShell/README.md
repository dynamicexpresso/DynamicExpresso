# Dynamic Expresso Web Shell

A web-based interactive shell for evaluating Dynamic Expresso expressions in the browser.

## Architecture

This standalone Blazor WebAssembly app runs the **released NuGet package**,
not the local library project. To update the demo after a release, update
the package version in [the project](DynamicExpressoWebShell.csproj) and the
version assertion in [the smoke test](../../test/DynamicExpressoWebShell/smoke.mjs).
The badge reads the loaded assembly version.

## Run and verify

From the repository root with the .NET 10 SDK:

```sh
dotnet run --project sample/DynamicExpressoWebShell
dotnet publish sample/DynamicExpressoWebShell -c Release -o dist
```

For the browser smoke test, serve **dist/wwwroot** at http://127.0.0.1:5184/DynamicExpresso/
with a static HTTP server supporting application/wasm. With Chrome and Node.js
installed, run the following from the root (no Node dependencies ship to users):

```sh
npm install --no-save --ignore-scripts playwright-core@1.66.1
node test/DynamicExpressoWebShell/smoke.mjs
```

## Session variables

Run each line separately:

```csharp
x = 21
x * 2
x = x + 1
isReady = x == 22
name = "Ada"
"Hello " + name
date = new DateTime(2024, 2, 28)
date.AddDays(1).Day
```

The shell recognizes a leading `name = expression` and registers the result
with `Interpreter.SetVariable`. This is a shell shortcut, not new parser syntax.
Variables can hold any value returned by the interpreter, including objects,
arrays and `null`. JSON is only a preview, not the stored value. **Clear session** or reload
removes the variables; `Commands.Clear()` only clears command history.

## Behavior and trade-offs

- Each tab keeps the last 50 submissions in memory. Commands.Count includes the
  current command and failed evaluations. Commands.Clear() clears the interpreter's
  list, not the total or keyboard history. **Clear session** or reload resets all three.
- The 200-character input limit and truncated display are usability limits, not
  security boundaries. Expressions can still consume the tab's CPU and memory.
  Do not auto-run input from links. See [security](../../README.md#security).
- Browser time, culture and available runtime APIs can differ from the server.
  Trimming is off because the interpreter resolves arbitrary members at runtime.
  This increases the initial download; enable compression and test published output.

## Deploy to GitHub Pages

The shell is a single static page. Its relative base URL supports both the
development server root and the project path `/DynamicExpresso/`. Keep the
trailing slash and the entire `_framework` directory.

1. In **Settings → Pages → Build and deployment**, select **GitHub Actions**
   as the source. For extra protection, open **Settings → Environments →
   github-pages → Deployment branches and tags**, choose **Selected branches
   and tags** and allow only the branch `main` (no tags). This limits which
   workflow runs can deploy, not who can view the site.
2. Run **Actions → Web shell → Run workflow** on main. The
   [workflow](../../.github/workflows/webshell.yml) publishes the Release build,
   tests it under the project path in Chrome and deploys the tested static files.
   Pull requests only build and test. NuGet releases do not trigger deployment.
3. Open the URL reported by the deployment (normally
   https://dynamicexpresso.github.io/DynamicExpresso/). Verify the version,
   run Math.Sqrt(81) and check that it returns 9 without a network request.
   To roll back, revert to the last verified version on main and rerun.
