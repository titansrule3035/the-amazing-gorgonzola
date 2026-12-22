using Godot;
using System;

public partial class WindowButton : ToolBarButton
{
    string[] settingsFields =
    {
        "Fullscreen",
        "ScrollingAssetsBG",
        "TransparentBG",
        "ParallaxBG"
    };

    Ui ui;
    CheckBox fullscreenCB;
    CheckBox scrollingAssetsCB;
    CheckBox transparentBgCB;
    CheckBox parallaxBgCB;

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

        parallaxBgCB = menu.GetNode<CheckBox>("ParallaxBgToggleButton/check_box");
        parallaxBgCB.Toggled += ParallaxBgButtonToggled;

        bool checkBox1Value = Runtime.GetValueFromSettings(settingsFields[0], true);
        bool checkBox2Value = Runtime.GetValueFromSettings(settingsFields[1], true);
        bool checkBox3Value = Runtime.GetValueFromSettings(settingsFields[2], false);
        bool checkBox4Value = Runtime.GetValueFromSettings(settingsFields[3], true);

        fullscreenCB.SetPressedNoSignal(checkBox1Value);
        scrollingAssetsCB.SetPressedNoSignal(checkBox2Value);
        transparentBgCB.SetPressedNoSignal(checkBox3Value);
        parallaxBgCB.SetPressedNoSignal(checkBox4Value);

        if (checkBox2Value)
        {
            ui.ResumeAssetsBGAnimation();
        }

        ui.SetBGTransparent(!checkBox3Value);

        ui.SetBGParallax(checkBox4Value ? .5f : 0, checkBox4Value ? .75f : 0);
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

    void ParallaxBgButtonToggled(bool value)
    {
        ui.SetBGParallax(value ? .5f : 0, value ? .75f : 0);
        Runtime.SetValueToSettings(settingsFields[3], value);
    }
}