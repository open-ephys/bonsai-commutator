---
uid: control-commutator
title: Control a commutator
---

# Control a commutator

Connect the commutator to the computer over USB, and close any other software that uses its serial port. Only one program can use the port at a time.

## Follow a headstage

`AutoCommutator` takes the orientation of the headstage as a sequence of quaternions, and turns the commutator to remove the twist from the tether.

:::workflow
![Follow a headstage](../workflows/follow-headstage.bonsai)
:::

1. Replace the `Orientation` source with the orientation output of your device, such as the quaternion from a headstage's BNO055 sensor.
2. Set the `PortName` property of `AutoCommutator` to the serial port of the commutator.
3. Start the workflow.

| Property | Description |
|---|---|
| `PortName` | Serial port of the commutator |
| `Enable` | Whether the motor is on and follows the headstage |
| `EnableLed` | Whether the commutator's indicator light is on |

The headstage is assumed to be level when its Z axis points up, with the tether leaving upward along that axis. For any other arrangement, use `QuaternionToTotalTwist` and `SerialCommutatorPosition` directly.

## Set the axes

Two operators calculate the twist of the tether, in turns:

- [QuaternionToTotalTwist](xref:OpenEphys.Commutator.QuaternionToTotalTwist) produces the twist since the first orientation. Errors do not build up in it, however long the workflow runs.
- [QuaternionToTwist](xref:OpenEphys.Commutator.QuaternionToTwist) produces the twist since the previous orientation.

Both need two directions, which are read when the workflow starts:

- `HeadstageAxis` is the direction in which the tether leaves the headstage, in the sensor's own coordinates. For example, use `1, 0, 0` if the sensor's X axis points up when the headstage is level.
- `CommutatorAxis` is the direction in which the tether enters the commutator, in the room's coordinates. This is `0, 0, 1` for a commutator mounted above the animal.

The twist is not defined when these two directions are exactly opposite, such as when the headstage is upside down. Near that orientation, the twist is held at its last value. `FallbackThreshold` sets how near, as the cosine of the angle between the directions. Afterwards, the twist can differ from the true one by a whole number of turns.

To follow a headstage with your own axes, do what `AutoCommutator` does:

1. Connect the orientation to `QuaternionToTotalTwist`, and set its axes.
2. Reduce the rate with `SampleInterval`, using an interval of 0.1 s. Keep `QuaternionToTotalTwist` before it, at the full rate of the sensor, because successive orientations must be less than half a turn apart.
3. Connect the result to `SerialCommutatorPosition`.

## Turn by a chosen amount

[SerialCommutator](xref:OpenEphys.Commutator.SerialCommutator) turns the commutator by the number of turns in each value it receives. The sign sets the direction.

:::workflow
![Turn by a chosen amount](../workflows/turn.bonsai)
:::

Set `PortName`, start the workflow, and change the value of `Turns`. Each new value is added to the turns already requested, so setting `0.5` and then `0.25` turns the commutator by 0.75 turns in total.

## Turn to a position

[SerialCommutatorPosition](xref:OpenEphys.Commutator.SerialCommutatorPosition) moves the commutator to the total number of turns in each value it receives. The first value stands for the commutator's position when the workflow starts.

:::workflow
![Turn to a position](../workflows/move-to.bonsai)
:::

In this example, `Sine Wave` produces a new position every 0.1 s, so that the commutator turns back and forth. Set `PortName` and start the workflow. `Amplitude (turns)` sets how far the commutator turns each way, and `Freq (Hz)` sets how many times per second it repeats the movement.

When the workflow starts, it asks the commutator for a status report with `{print:true}`, and repeats the request every second until the report arrives. No other commands are sent before that. If `{print:true}` is the only output, the commutator is not answering: check that `PortName` is correct and that none of the commutator's buttons are in use. Once the report arrives, the commutator moves to the latest position.

With firmware that supports position commands, a command that the commutator misses is corrected by the next one. With older firmware, the differences between positions are sent as turns. It still works, but missed commands are not corrected.
