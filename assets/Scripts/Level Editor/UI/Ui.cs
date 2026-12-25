using Godot;
using Godot.Collections;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CursorMode = EditorObject.CursorMode;

public partial class Ui : Control
{
    public LevelEditorMain main;

    public Label toolBarLabel;

    [Export] public QuitMenu quitMenu;

    private bool levelLoaded => !string.IsNullOrEmpty(Runtime.GetInstance().filePath);

    private CursorMode lastCursorMode = CursorMode.Null;

    private List<List<Color>> bgColors = new List<List<Color>>
    {
        new List<Color>
        {
            Color.FromHtml("383852"), //enabled light
            Color.FromHtml("32324b") // enabled dark
        },
        new List<Color>
        {
            Color.FromHtml("545454"), //disabled light
            Color.FromHtml("4d4d4d") // disabled dark
        }
    };

    public override void _Ready()
    {
        main = GetTree().CurrentScene.GetNode<LevelEditorMain>("editor/main");

        toolBarLabel = GetNode<Label>("ToolBar/ToolBarLabel");

        MouseEntered += OnMouseEntered;
        MouseExited += OnMouseExited;

        main.OnGameStarted += () =>
        {
            int index = 1;

            Gradient gradient = new Gradient();
            gradient.SetColor(0, bgColors[index][0]);
            gradient.SetColor(1, bgColors[index][1]);

            GradientTexture1D gradientTexture = new GradientTexture1D();
            gradientTexture.Gradient = gradient;

            foreach (Node node in GetNode<Control>("Bg").GetChildren())
            {
                if (node is TextureRect bgPanel && bgPanel.Material is ShaderMaterial shaderMaterial)
                {
                    shaderMaterial.SetShaderParameter("swap_texture", gradientTexture);
                }
            }
        };

        main.OnGamePaused += () =>
        {
            int index = 0;

            Gradient gradient = new Gradient();
            gradient.SetColor(0, bgColors[index][0]);
            gradient.SetColor(1, bgColors[index][1]);

            GradientTexture1D gradientTexture = new GradientTexture1D();
            gradientTexture.Gradient = gradient;

            foreach (Node node in GetNode<Control>("Bg").GetChildren())
            {
                if (node is TextureRect bgPanel && bgPanel.Material is ShaderMaterial shaderMaterial)
                {
                    shaderMaterial.SetShaderParameter("swap_texture", gradientTexture);
                }
            }
        };
    }

    private void OnMouseEntered()
    {
        EditorObject editor = GetTree().CurrentScene.GetNode<EditorObject>("editor/main/EditorObject");
        if (lastCursorMode != CursorMode.Null && editor.currentCursorMode == CursorMode.Mouse && GetTree().Paused)
        {
            editor.currentCursorMode = lastCursorMode;
            lastCursorMode = CursorMode.Null;
        }

        editor.canPlace = true;
        editor.hideCursor = false;
    }

    private void OnMouseExited()
    {
        EditorObject editor = GetTree().CurrentScene.GetNode<EditorObject>("editor/main/EditorObject");
        if (editor.currentCursorMode != CursorMode.Mouse)
        {
            lastCursorMode = editor.currentCursorMode;
            editor.currentCursorMode = CursorMode.Mouse;
        }

        editor.canPlace = false;
        editor.hideCursor = true;
    }

    public void AnimateAssetsBG(bool enabled)
    {
        if (enabled)
        {
            ResumeAssetsBGAnimation();
        }
        else
        {
            PauseAssetsBGAnimation();
        }
    }

    public void PauseAssetsBGAnimation()
    {
        AnimationPlayer animPlayer = GetNode<AnimationPlayer>("Bg/anim_player");
        animPlayer.Pause();
    }

    public void ResumeAssetsBGAnimation()
    {
        AnimationPlayer animPlayer = GetNode<AnimationPlayer>("Bg/anim_player");
        animPlayer.Play("default");
    }

    public override void _Process(double delta)
    {
        // Center quitMenu within this UI control
        quitMenu.Position = (Size - quitMenu.Size) / 2;

        string trail;
        bool dirty = main.editorObject.history.IsDirty;

        if (main == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(main.levelName))
        {
            trail = (main.editorObject.history.IsDirty ? "(Unsaved)" : "");
        }
        else
        {
            trail = (main.editorObject.history.IsDirty ? "* (Unsaved)" : "");
        }

        toolBarLabel.Text = main.levelName + trail;
    }

    public void SetBGTransparent(bool state)
    {
        GetNode<CanvasLayer>("../../level/BackgroundCanvasLayer").Visible = state;
    }

    public void SetBGParallax(float backgroundFactor, float foregroundFactor)
    {
        GetNode<WorldAnchoredBg>("../../level/BackgroundCanvasLayer/WorldAnchoredBg1").parallaxFactor = backgroundFactor;
        GetNode<WorldAnchoredBg>("../../level/BackgroundCanvasLayer/WorldAnchoredBg2").parallaxFactor = foregroundFactor;
    }
}