---
title: Register an extension
tags: [extensions, cli-usage]
---
## Command

Use the extension registration command:

```bash
didot extensions register <reference>
```

Optional friendly name override:

```bash
didot extensions register <reference> --name "My Extension"
```

## Supported references

Supported `<reference>` values are:

- a DLL path (absolute or relative),
- a directory containing exactly one DLL with valid Didot extension metadata (dependency and invalid DLLs are ignored),
- a non-path identifier (extension id, extension name, or assembly name).

Examples:

```bash
didot extensions register ./Didot.Expressif.dll
didot extensions register ./extensions/Didot.Expressif/
didot extensions register Didot.Expressif
```

## Lookup order for non-path references

When `<reference>` is not a path, Didot searches in this order:

1. current directory
2. current directory `extensions/`
3. Didot installation directory `extensions/`
4. user directory `~/.didot/extensions/`

Additional recursive probe directories may be configured with the
`DIDOT_EXTENSION_PATH` environment variable, separated by the platform path
separator (semicolon on Windows, colon on Unix).

For example, in PowerShell:

```powershell
$env:DIDOT_EXTENSION_PATH = 'C:\my-extensions;D:\shared-extensions'
didot extensions register my.company.transform
```

Programmatic callers can supply custom directories to
`ExtensionReferenceResolver` using its constructor's `customLocations` argument.
Inaccessible directories are skipped. If no extension matches, Didot lists the
searched locations. Multiple matches are listed in deterministic path order
and registration requires an explicit path.

## Registry behavior

On success, Didot stores the extension in `didot.extensions.registry.json` with:

- id,
- name,
- assembly path,
- enabled flag,
- version,
- registration timestamp,
- optional string key/value configuration.

Didot rejects duplicate registrations by id or assembly path.
