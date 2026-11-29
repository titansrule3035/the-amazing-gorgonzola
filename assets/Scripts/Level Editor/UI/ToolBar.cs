using Godot;
using Godot.Collections;
using System;

public partial class ToolBar : Control
{
    public bool MenuOpen => fileButton.showMenu || windowButton.showMenu || editorButton.showMenu;

    public FileButton fileButton;
    public WindowButton windowButton;
    public EditorButton editorButton;

    LevelEditorMain main;

    public override void _Ready()
    {
        main = GetTree().CurrentScene.GetNode<LevelEditorMain>("editor/main");

        fileButton = GetNode<FileButton>("FileButton");
        fileButton.toolBarButtonPressed += ArrangeMenuVisibility;
        fileButton.toolBarButtonHovered += HoverMenu;

        windowButton = GetNode<WindowButton>("WindowButton");
        windowButton.toolBarButtonPressed += ArrangeMenuVisibility;
        windowButton.toolBarButtonHovered += HoverMenu;

        editorButton = GetNode<EditorButton>("EditorButton");
        editorButton.toolBarButtonPressed += ArrangeMenuVisibility;
        editorButton.toolBarButtonHovered += HoverMenu;
    }

    public override void _Process(double delta)
    {
        if (MenuOpen)
        {
            if (!main.IsInputBlocked && Input.IsActionJustPressed("escape"))
            {
                CloseMenus();
            }
        }

        if (!main.IsInputBlocked && Input.IsActionPressed("alt"))
        {
            if (Input.IsActionJustPressed("f"))
            {
                fileButton.ToolBarButtonPressed();
            }

            if (Input.IsActionJustPressed("w"))
            {
                windowButton.ToolBarButtonPressed();
            }

            if (Input.IsActionJustPressed("e"))
            {
                editorButton.ToolBarButtonPressed();
            }
        }
    }

    public void CloseMenus()
    {
        fileButton.UpdateMenuAndButton(false);
        windowButton.UpdateMenuAndButton(false);
        editorButton.UpdateMenuAndButton(false);
    }

    void ArrangeMenuVisibility(ToolBarButton button)
    {
        bool wasOpen = button.showMenu;

        CloseMenus();

        button.UpdateMenuAndButton(!wasOpen);
    }

    private void HoverMenu(ToolBarButton button)
    {
        if (!MenuOpen)
        {
            return;
        }

        if (button.showMenu)
        {
            return;
        }

        CloseMenus();
        button.UpdateMenuAndButton(true);
    }
}