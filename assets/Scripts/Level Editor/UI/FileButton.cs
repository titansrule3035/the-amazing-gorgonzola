using Godot;
using System;

public partial class FileButton : ToolBarButton
{
    public FileDialog importDialog;
    public FileDialog exportDialog;
    public FileDialog exportAsDialog;

    public Action<string>? filePicked;
    public Action<string>? fileSaved;

    private LevelEditorMain main;

    public override void _Ready()
    {
        base._Ready();

        var scene = GetTree().CurrentScene;
        main = scene.GetNode<LevelEditorMain>("editor/main");

        QuitMenu quitMenu = scene.GetNode<QuitMenu>("editor/main/CanvasLayer/UI/QuitMenu");
        quitMenu.cancelButton.Pressed += HideMenuAndEnableClicks;

        menuButtons[0] = menu.GetNode<Button>("OpenButton/Button");
        menuButtons[1] = menu.GetNode<Button>("SaveButton/Button");
        menuButtons[2] = menu.GetNode<Button>("SaveAsButton/Button");
        menuButtons[3] = menu.GetNode<Button>("CloseButton/Button");

        menuButtons[0].Pressed += OpenButtonPressed;
        menuButtons[1].Pressed += SaveButtonPressed;
        menuButtons[2].Pressed += SaveAsButtonPressed;
        menuButtons[3].Pressed += CloseButtonPressed;

        importDialog = scene.GetNode<FileDialog>("editor/main/CanvasLayer/UI/ImportScreen/Dialog");
        exportDialog = scene.GetNode<FileDialog>("editor/main/CanvasLayer/UI/ExportScreen/Dialog");
        exportAsDialog = scene.GetNode<FileDialog>("editor/main/CanvasLayer/UI/ExportAsScreen/Dialog");

        importDialog.FileSelected += OnLevelFilePicked;
        exportDialog.FileSelected += OnFileSaved;
        exportAsDialog.FileSelected += OnFileSaved;

        importDialog.VisibilityChanged += () => OnDialogVisibilityChanged(importDialog);
        exportDialog.VisibilityChanged += () => OnDialogVisibilityChanged(exportDialog);
        exportAsDialog.VisibilityChanged += () => OnDialogVisibilityChanged(exportAsDialog);

        foreach (var dialog in new[] { importDialog, exportDialog, exportAsDialog })
        {
            dialog.UseNativeDialog = false;
            dialog.Access = FileDialog.AccessEnum.Filesystem;
            dialog.CurrentDir = Runtime.GetLevelsDirectory();
        }
    }

    public override void _Process(double delta)
    {
        base._Process(delta);

        if (!main.IsInputBlocked && Input.IsActionPressed("ctrl"))
        {
            if (Input.IsActionJustPressed("o"))
            {
                OpenButtonPressed();
            }

            if (Input.IsActionJustPressed("s") && !Input.IsActionPressed("shift"))
            {
                SaveButtonPressed();
            }

            if (Input.IsActionJustPressed("s") && Input.IsActionPressed("shift"))
            {
                SaveAsButtonPressed();
            }

            if (Input.IsActionJustPressed("c"))
            {
                CloseButtonPressed();
            }

            if (Input.IsActionJustPressed("q"))
            {
                GetTree().CurrentScene.GetNode<QuitMenu>("editor/main/CanvasLayer/UI/QuitMenu").SetMenuVisibility(true);
            }
        }

        if (Input.IsActionJustPressed("escape"))
        {
            foreach (var dialog in new[] { importDialog, exportDialog, exportAsDialog })
            {
                if (dialog.Visible && main.IsInputRestrictedBy(dialog))
                {
                    dialog.Hide();
                    break;
                }
            }
        }
    }

    private void OpenButtonPressed()
    {
        UpdateMenuAndButton(false);
        main.SetInputRestriction(importDialog, true, true);
        importDialog.PopupCenteredRatio();
    }

    private void SaveButtonPressed()
    {
        UpdateMenuAndButton(false);
        main.SetInputRestriction(exportDialog, true, true);
        exportDialog.PopupCenteredRatio();
    }

    private void SaveAsButtonPressed()
    {
        UpdateMenuAndButton(false);
        main.SetInputRestriction(exportAsDialog, true, true);
        exportAsDialog.PopupCenteredRatio();
    }

    private void CloseButtonPressed()
    {
        Runtime runtime = Runtime.GetInstance();

        UpdateMenuAndButton(false);

        runtime.filePath = "";
        main.levelName = "Untitled";

        EditorObject.GetInstance().history.Clear();
        runtime.ClearGroups();

        main.SetGameState(true);
        main.GetNode<EditorObject>("EditorObject").itemObject?.SetActiveItem(null);
    }

    private void OnLevelFilePicked(string path)
    {
        filePicked?.Invoke(path);
    }

    private void OnFileSaved(string path)
    {
        fileSaved?.Invoke(path);
    }

    private void HideMenuAndEnableClicks()
    {
        UpdateMenuAndButton(false);
    }

    private void OnDialogVisibilityChanged(FileDialog dialog)
    {
        main.SetInputRestriction(dialog, dialog.Visible, dialog.Visible);

        Control mouseBlock = dialog.GetParent().GetNode<Control>("MouseBlock");
        mouseBlock.MouseFilter = dialog.Visible ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
    }
}