using Godot;
using System;

public partial class KillPanel : Control
{
    // Singleton instance
    private static KillPanel instance;

    // Events raised on fade operations
    public event Action? OnFadeOut;
    public event Action? OnFadeIn;
    public event Action? OnLevelCompleteFadeOut;

    // Default timings for fade in/out (editable in the inspector)
    [Export] public float fadeinTime = 0.5f;
    [Export] public float fadeoutTime = 1.5f;

    // Cached node references
    private ColorRect colorRect;
    private Tween tween;

    // Lifecycle
    public override void _Ready()
    {
        Show();

        if (instance != null)
        {
            DebugManager.Log($"More than one instance of KillPanel was found in the scene! Deleting this one...", "KillPanel");
            QueueFree();
            return;
        }

        instance = this;
        colorRect = GetNode<ColorRect>("ColorRect");

        colorRect.Color = new Color(96f / 255f, 0f, 0f, 0f);

        colorRect.Visible = false;
    }

    // Public API
    // Public method to fade in with explicit duration
    public void FadeIn(float duration)
    {
        StartFadingIn(duration);
    }

    // Public method to fade in using the exported default duration
    public void FadeIn()
    {
        StartFadingIn(fadeinTime);
    }

    // Public method to fade out with explicit duration and color
    public void FadeOut(float duration)
    {
        StartFadingOut(duration);
    }

    // Public method to fade out using the exported default duration
    public void FadeOut()
    {
        StartFadingOut(fadeoutTime);
    }

    public static KillPanel GetInstance()
    {
        return instance;
    }

    // Internal helpers
    // Starts the fade out tween and invokes the appropriate events when finished.
    private void StartFadingOut(float duration)
    {
        colorRect.MouseFilter = MouseFilterEnum.Stop;

        colorRect.Visible = true;

        Color fadeToColor = new Color(96f / 255f, 0f, 0f, 1f);
        colorRect.Color = new Color(fadeToColor.R, fadeToColor.G, fadeToColor.B, 0);

        tween?.Kill();
        tween = CreateTween();
        tween.TweenProperty(colorRect, "color", fadeToColor, duration);
        tween.Finished += () =>
        {
            colorRect.MouseFilter = MouseFilterEnum.Ignore;

            OnFadeOut?.Invoke();

            GlobalGameManager? ggm = GlobalGameManager.GetInstance();
            if (ggm != null)
            {
                if (ggm.levelCompleted)
                {
                    OnLevelCompleteFadeOut?.Invoke();
                }
            }
        };
    }

    // Starts the fade in tween and invokes the appropriate events when finished.
    private void StartFadingIn(float duration)
    {
        colorRect.Visible = true;
        Color endResult = new Color(colorRect.Color.R, colorRect.Color.G, colorRect.Color.B, 0);

        tween?.Kill();
        tween = CreateTween();
        tween.TweenProperty(colorRect, "color", endResult, duration);
        tween.Finished += () =>
        {
            GlobalGameManager ggm = GlobalGameManager.GetInstance();
            if (ggm != null)
            {
                OnFadeIn?.Invoke();
            }

            colorRect.Visible = false;
        };
    }

    public override void _ExitTree()
    {
        // A duplicate that freed itself in _Ready must not clear the real singleton
        if (instance == this)
        {
            instance = null;
        }

        base._ExitTree();
    }
}