using Godot;
using System;

public partial class WindowButton : ToolBarButton
{
    string[] settingsFields =
    {
        "Fullscreen",
        "ScrollingAssetsBG",
        "TransparentBG"
    };

    Ui ui;
    CheckBox fullscreenCB;
    CheckBox scrollingAssetsCB;
    CheckBox transparentBgCB;

    public override void _Ready()
    {
        base._Ready();

        ui = GetNode<Ui>("../../../UI");

        fullscreenCB = menu.GetNode<CheckBox>("FullscreenToggleButton/check_box");
        fullscreenCB.Toggled += FullscreenButtonToggled;
        
        scrollingAssetsCB = menu.GetNode<CheckBox>("BgScrollToggleButton/check_box");
        scrollingAssetsCB.Toggled += BgScrollToggleButtonToggled;

        transparentBgCB = menu.GetNode<CheckBox>("TransparentBgToggleButton/check_box");
        transparentBgCB.Toggled += TransparentBgButtonToggled;

        bool checkBox1Value = Runtime.GetValueFromSettings(settingsFields[0], true);
        bool checkBox2Value = Runtime.GetValueFromSettings(settingsFields[1], true);
        bool checkBox3Value = Runtime.GetValueFromSettings(settingsFields[2], false);

        fullscreenCB.SetPressedNoSignal(checkBox1Value);
        scrollingAssetsCB.SetPressedNoSignal(checkBox2Value);
        transparentBgCB.SetPressedNoSignal(checkBox3Value);

        if (checkBox2Value)
        {
            ui.ResumeAssetsBGAnimation();
        }

        ui.SetBGTransparent(!checkBox3Value);

    }

void FullscreenButtonToggled(bool value)
    {
        Runtime.GetInstance().SetWindowMode(value);
        Runtime.SetValueToSettings(settingsFields[0], value);
    }

    void BgScrollToggleButtonToggled(bool value)
    {
        ui.AnimateAssetsBG(value);
        Runtime.SetValueToSettings(settingsFields[1], value);
    }

    void TransparentBgButtonToggled(bool value)
    {
        ui.SetBGTransparent(!value);
        Runtime.SetValueToSettings(settingsFields[2], value);
    }
}