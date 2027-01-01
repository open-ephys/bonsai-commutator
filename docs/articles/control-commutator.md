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

The headstage is assumed to be level when its Z axis points up, with the tether leaving upward along that axis. For any other arrangement, use `QuaternionToTwist` and `SerialCommutator` directly.

## Set the axes

[QuaternionToTwist](xref:OpenEphys.Commutator.QuaternionToTwist) calculates the twist of the tether, in turns. It needs two directions:

- `HeadstageAxis` is the direction in which the tether leaves the headstage, in the sensor's own coordinates. For example, use `1, 0, 0` if the sensor's X axis points up when the headstage is level.
- `CommutatorAxis` is the direction in which the tether enters the commutator, in the room's coordinates. This is `0, 0, 1` for a commutator mounted above the animal.

The twist is not defined when these two directions are exactly opposite, such as when the headstage is upside down. Near that orientation, the twist is held at its last value. `FallbackThreshold` sets how near, as the cosine of the angle between the directions. Afterwards, the twist can differ from the true one by a whole number of turns.

`Output` selects the values that are produced:

- `Total` is the twist since the first orientation. Errors do not build up in it, however long the workflow runs.
- `Change` is the twist since the previous orientation.

To follow a headstage with your own axes, do what `AutoCommutator` does:

1. Set `Output` to `Total`.
2. Reduce the rate with `SampleInterval`, using an interval of 0.1 s. Keep `QuaternionToTwist` before it, at the full rate of the sensor, because successive orientations must be less than half a turn apart.
3. Connect the result to `SerialCommutator`, with `MotionMode` set to `Absolute`.

## Turn by a chosen amount

[SerialCommutator](xref:OpenEphys.Commutator.SerialCommutator) turns the commutator by the number of turns in each value it receives when `MotionMode` is `Relative`, which is the default. The sign sets the direction.

:::workflow
![Turn by a chosen amount](../workflows/turn.bonsai)
:::

Set `PortName`, start the workflow, and change the value of `Turns`. Each new value is added to the turns already requested, so setting `0.5` and then `0.25` turns the commutator by 0.75 turns in total.

## Turn to a position

When `MotionMode` is `Absolute`, each value is a total number of turns, and the first value stands for the commutator's position when the workflow starts. If the commutator misses a command, the next one corrects it.

This needs firmware that supports position commands. With older firmware, `SerialCommutator` sends the differences between positions as turns. It still works, but missed commands are not corrected.
