using Godot;
using System;

public partial class ItemGreenOnOffBlock : EditorItemObject
{
    AnimationPlayer animationPlayer;

    public override void _Ready()
    {
        animationPlayer = GetNode<AnimationPlayer>("TextureAnimationPlayer");

        OnStateChanged(OnOffManager.on);

        OnOffManager.OnStateChanged += OnStateChanged;

        base._Ready();
    }

    void OnStateChanged(bool state)
    {
        animationPlayer.Play(state ? "close" : "open");
    }

    public override void _ExitTree()
    {
        OnOffManager.OnStateChanged -= OnStateChanged;
    }

    protected override void OnRightClick()
    {
        OnOffManager.ToggleState();
    }
}