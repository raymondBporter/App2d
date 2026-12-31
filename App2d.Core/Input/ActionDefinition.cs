namespace App2d.Core.Input;

public readonly record struct ActionDefinition<TAction>(
    TAction Action, string Name, ButtonBinding Default, MouseButtons Mouse = MouseButtons.None);
