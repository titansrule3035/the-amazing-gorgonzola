using Godot;
using System;

public partial class WindowButton : ToolBarButton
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

        scrollingAssetsCB = menu.GetNode<CheckBox>("BgScrollToggleButton/check_box");
        scrollingAssetsCB.Toggled += BgScrollToggleButtonToggled;

        ui = GetNode<Ui>("../../../UI");

        bool checkBoxValue = Runtime.GetValueFromSettings(settingsFields[0], true);

        scrollingAssetsCB.SetPressedNoSignal(checkBoxValue);

        if (checkBoxValue)
        {
            ui.ResumeAssetsBGAnimation();
        }
    }

    void BgScrollToggleButtonToggled(bool value)
    {
        ui.AnimateAssetsBG(value);
        Runtime.SetValueToSettings(settingsFields[0], value);
    }
}