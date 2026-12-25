using Godot;
using System;

public partial class ItemSpike : EditorItemObject
{
    private int itemCycle = 0;

    [Export] Texture2D[] images;
    [Export] private PackedScene[] scenes;

    protected override void OnRightClick()
    {
        itemCycle++;

        if (itemCycle > 3)
        {
            itemCycle = 0;
        }

        Texture =  images[itemCycle];
        thisScene = scenes[itemCycle];
        
        if (selected)
        {
            SendItemToEditor();
        }
    }

    // Called every frame. 'delta' is the elapsed time since the previous frame.
    public override void _Process(double delta)
    {
        base._Process(delta);
    }
}