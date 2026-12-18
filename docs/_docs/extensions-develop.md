---
title: Develop an extension
tags: [extensions, development]
---
## 1. Create a .NET class library

Create a class library targeting a compatible .NET runtime and reference `Didot.Core`.

## 2. Add extension metadata

Add assembly-level metadata (required for registration metadata discovery):

```csharp
using Didot.Core;

[assembly: DidotExtension("my.company.transform", "My Transform Extension")]
```

## 3. Implement a pipeline hook

Create a class that:

- implements `IPipelineExtensionHook`,
- is decorated with `DidotExtensionAttribute`,
- has a public parameterless constructor. Its class-level ID must match the registered assembly ID for Didot to load it.

```csharp
using Didot.Core;

[DidotExtension("my.company.transform", "My Transform Hook")]
public sealed class MyTransformHook : IPipelineExtensionHook
{
    public object Apply(object model)
    {
        // transform and return model
        return model;
    }
}
```

## 4. Build and register

Build the project and register the produced DLL:

```bash
didot extensions register ./bin/Debug/net8.0/MyExtension.dll
```

Then run Didot as usual (`didot -t ... -s ...`).

## 5. Design guidance

- Keep `Apply` deterministic and side-effect free when possible.
- Always return a non-null model.
- Throw meaningful exceptions for invalid model states.
- Keep hook logic focused on model transformation (not template rendering).

## Configuration and execution failures

The class-level attribute defines the stable step ID and display name. Didot passes
optional extension-specific string settings to the two-argument overload of
`Apply`. Existing one-argument hooks continue to work.

```csharp
public object Apply(object model) => Apply(model, null);

public object Apply(object model, IReadOnlyDictionary<string, string>? configuration)
{
    // Use configuration when provided; supply defaults when it is null.
    return model;
}
```

For CLI rendering, put optional settings in the extension's entry in
`didot.extensions.registry.json`, for example
`"configuration": { "format": "short" }`. Omission passes null.
Select enabled steps in their execution order with
`--extension-step first-id second-id`. Omitting the option executes all enabled
steps in registration order. Identifiers are case-insensitive.

Core callers can register `PipelineExtensionStep` instances in a
`PipelineExtensionRegistry`, enumerate `Identifiers`, resolve an ID with
`Resolve`, and construct a `RenderPipeline(registry, identifiers)`.
For example, after defining two hooks:

```csharp
var registry = new PipelineExtensionRegistry();
registry.Register(PipelineExtensionStep.FromHook(new MyTransformHook()));
registry.Register(PipelineExtensionStep.FromHook(new MyOtherHook()));

var pipeline = new RenderPipeline(registry, ["my.company.other", "my.company.transform"]);
```

Omit the identifiers to select all registered steps. Pass an empty collection to
select none. Duplicate IDs fail with `ExtensionStepRegistrationException` and
unknown IDs fail with `ExtensionStepNotFoundException`.
A registered step that throws or returns null produces an
`ExtensionExecutionException` containing the ID, name, source path when known,
and original cause. The CLI reports this failure with exit code 4.
