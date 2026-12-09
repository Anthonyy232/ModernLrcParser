# Working on ModernLrc

A .NET library that parses, edits and writes `.lrc` lyrics files, kept Native AOT and trim compatible. It reaches users as the `ModernLrc` package on nuget.org, with a landing page and docs on GitHub Pages.

## Building

You need the .NET 11 SDK.

```sh
dotnet build -c Release
dotnet test -c Release
```

## Done means

- `dotnet build -c Release`, `dotnet test -c Release` and `dotnet format --verify-no-changes` pass with zero warnings; library changes also pass the AOT smoke test that CI runs.

## Agents

- Pushing, amending and force-pushing are allowed. Ask before publishing a release or submitting to a store.
- The README is for users: update it only for a feature big enough that they would care.
