---
title: Extension concept
tags: [extensions, cli-usage]
---
## Overview

An extension lets you customize Didot's rendering pipeline by injecting your own code.

At runtime, Didot loads registered extension assemblies and executes hooks on the model **before** template rendering.

## What an extension does

A Didot extension implements `IPipelineExtensionHook`:

- Input: the current model object and optional extension-specific configuration.
- Output: the transformed model object.

This allows scenarios such as:

- adding computed fields,
- normalizing or reshaping model data,
- enforcing domain-specific transformations before rendering.

## Runtime behavior

During `didot` execution:

1. Didot reads the extension registry file.
2. Enabled extension sources are resolved to assembly paths.
3. Each assembly is loaded.
4. A compatible hook type (`IPipelineExtensionHook` + `DidotExtensionAttribute`) is instantiated.
5. Hooks are registered by the ID declared in their class-level attribute.
6. Didot executes all enabled steps in registration order, or only the IDs supplied to `--extension-step` in the specified order.

The installation registry records installed assemblies and settings. The pipeline extension registry exposes executable steps, their IDs and display names, and supports selecting and ordering them.

A step that throws an exception or returns null stops rendering. Didot reports an `ExtensionExecutionException` with its ID, display name, source path when available, and underlying cause.

If no registry file is present, Didot runs normally without extension hooks when no specific extension IDs were requested.
