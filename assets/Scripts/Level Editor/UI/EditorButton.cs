using Godot;
using System;

public partial class EditorButton : ToolBarButton
{
    string[] settingsFields =
    {
        "ScrollingAssetsBG"
    };

    Ui ui;
    CheckBox scrollingAssetsCB;

    public override void _Ready()
    {
        base._Ready();

        menuButtons[4] = menu.GetNode<Button>("QuitButton/Button");
        menuButtons[4].Pressed += QuitButtonPressed;

        scrollingAssetsCB = menu.GetNode<CheckBox>("BgScrollToggleButton/check_box");
        scrollingAssetsCB.Toggled += BgScrollToggleButtonToggled;

        ui = GetNode<Ui>("../../../UI");

        bool checkBoxValue = Runtime.GetValueFromSettings(settingsFields[0], true);

        scrollingAssetsCB.SetPressedNoSignal(checkBoxValue);

        if (checkBoxValue)
        {
            ui.ResumeAssetsBGAnimation();
        }
        else
        {
            ui.PauseAssetsBGAnimation();
        }
    }

    void QuitButtonPressed()
    {
        GetTree().CurrentScene.GetNode<QuitMenu>("editor/main/CanvasLayer/UI/QuitMenu").ShowMenu();
    }

    void BgScrollToggleButtonToggled(bool value)
    {
        ui.AnimateAssetsBG(value);
        Runtime.SetValueToSettings(settingsFields[0], value);
    }
}