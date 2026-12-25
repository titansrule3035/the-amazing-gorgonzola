using Godot;
using Godot.Collections;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks.Dataflow;
using Directions = MissileMorty.Directions;

public partial class ItemMissileMortyLauncher : EditorItemObject
{
    // If right clicked, MissileMortyLauncher will be instantiated with its direction set to left
    bool rightClicked = false;

    string[] propNames = new string[] { "Direction" };

    Dictionary<string, Variant> Properties = new() { { "Direction", Variant.From(Directions.Right) } };

    protected override void OnLeftClick()
    {
        base.OnLeftClick();

        if (selected)
        {
            SendDataToEditor(Properties);
            GD.Print("sent dto to editor on left click");
        }
        else
        {
            GD.Print("left clicked, not selected, data withheld");
        }
    }

    protected override void OnRightClick()
    {
        rightClicked = !rightClicked;

        for (int i = 0; i < Properties.Count; i++)
        {
            GD.Print($"{Properties.Keys.ElementAt(i)}: {Properties.Values.ElementAt(i).ToString()}");
        }
        
        if (selected)
        {
            SendDataToEditor(Properties);
            
            GD.Print("sent dto to editor on right click");
        }
        else
        {
            GD.Print("right clicked, not selected, data withheld");
        }
    }

    public override void _Process(double delta)
    {
        base._Process(delta);

        FlipH = rightClicked;
        
        Properties[propNames[0]] = Variant.From(rightClicked ? Directions.Left : Directions.Right);
    }
}