using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks.Dataflow;

public partial class ItemMissileMortyLauncher : EditorItemObject
{
    // If right clicked, MssileMortyLauncher will be instantiated with its direction set to left
    bool rightClicked = false;
    protected override void OnRightClick()
    {
        rightClicked = !rightClicked;
    }

    public override void _Process(double delta)
    {
        base._Process(delta);

        FlipH = rightClicked;
    }


}