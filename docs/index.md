# OpenEphys.Commutator

OpenEphys.Commutator is a [Bonsai](https://bonsai-rx.org/) library for controlling [Open Ephys commutators](https://open-ephys.org/commutators). It can follow the orientation of a headstage so that a tether does not twist, or turn the commutator by an amount that a workflow chooses.

## Operators

- **AutoCommutator** turns the commutator to follow a sequence of headstage orientations. This is the one to use in most experiments.
- [QuaternionToTwist](xref:OpenEphys.Commutator.QuaternionToTwist) converts headstage orientations to tether twist.
- [SerialCommutator](xref:OpenEphys.Commutator.SerialCommutator) sends motion commands to the commutator.

[Control a commutator](articles/control-commutator.md) shows how to use them. The [commutator guide](https://open-ephys.github.io/commutator-docs/) covers the hardware, including the buttons and the serial commands.

## Installing

Install the `OpenEphys.Commutator` package using the Bonsai [package manager](https://bonsai-rx.org/docs/articles/packages.html).
