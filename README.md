# OpenEphys.Commutator

OpenEphys.Commutator is a [Bonsai](https://bonsai-rx.org/) library for controlling [Open Ephys commutators](https://open-ephys.org/commutators). It can follow the orientation of a headstage so that a tether does not twist, or turn the commutator by an amount that a workflow chooses.

## Installing

Install the `OpenEphys.Commutator` package using the Bonsai [package manager](https://bonsai-rx.org/docs/articles/packages.html).

## Documentation

- The [library documentation](https://open-ephys.github.io/bonsai-commutator/) explains how to use the operators.
- The [commutator guide](https://open-ephys.github.io/commutator-docs/) covers the hardware.

## Building

From the root of the repository:

```
dotnet build
dotnet test
```

The tests target .NET Framework and run on Windows. To build the documentation, download the submodules, then run:

```
dotnet tool restore
dotnet pack -c Release
docs/build.ps1
```

This requires PowerShell 7 and a Bonsai environment in the `.bonsai` folder.

## License

OpenEphys.Commutator is released under the [MIT license](https://github.com/open-ephys/bonsai-commutator/blob/main/LICENSE).
