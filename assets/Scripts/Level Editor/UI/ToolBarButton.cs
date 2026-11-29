using Godot;
using System;

public partial class ToolBarButton : Button
{
    public Action<ToolBarButton>? toolBarButtonPressed;
    public Action<ToolBarButton>? toolBarButtonHovered;

    [Export] public bool showMenu = false;
    [Export] public ToolBarMenu menu;
    [Export] public Godot.Collections.Array<Button> menuButtons;

    private AnimationPlayer fillController;
    private bool lastMenuState = false;
    private bool initialized = false;

    public override void _Ready()
    {
        Pressed += ToolBarButtonPressed;
        MouseEntered += ToolBarButtonHovered;

        fillController = GetNode<AnimationPlayer>("animation_player");

        if (menu != null)
        {
            menu.parentButton = this;
        }

        showMenu = false;

        SyncMenuState(true);
        initialized = true;
    }

    public override void _Process(double delta)
    {
        SyncMenuState();
    }

    private void SyncMenuState(bool force = false)
    {
        if (!initialized && !force)
        {
            return;
        }

        if (!force && lastMenuState == showMenu)
        {
            return;
        }

        lastMenuState = showMenu;

        if (menu != null)
        {
            menu.Visible = showMenu;
        }

        if (fillController != null)
        {
            string animation = showMenu ? "on" : "off";

            if (fillController.HasAnimation(animation))
            {
                fillController.Play(animation);
            }
        }
    }

    public void UpdateMenuAndButton(bool state)
    {
        showMenu = state;
        SyncMenuState();
    }

    public void ToolBarButtonPressed()
    {
        toolBarButtonPressed?.Invoke(this);
    }

    private void ToolBarButtonHovered()
    {
        toolBarButtonHovered?.Invoke(this);
    }
}