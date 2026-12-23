using Godot;
using Directions = MissileMorty.Directions;

[Tool]
public partial class MissileMortyLauncher : Node2D
{
    [Export] PackedScene missileMorty;

    [Export] float shotRate = 2;

    private Directions _direction = Directions.Right;

    [ExportableProp] [Export] public Directions Direction { get; set; } = Directions.Right;

    Sprite2D sprite;
    Marker2D muzzle;

    bool beganShooting = false;

    bool stopShooting = false;

    public override void _Ready()
    {
        sprite = GetNode<Sprite2D>("sprite");
        muzzle = GetNodeOrNull<Marker2D>("muzzle");

        // Exports are already set by now. Treat the loaded value as the baseline
        // so nothing shifts on spawn, scene load, or script reload.
        _direction = Direction;

        if (Engine.IsEditorHint()) return;

        Enemy.KillAll += OnKillAll;

        _direction = Direction;

        // Make the facing match the loaded value without shifting position.
        Scale = new(Mathf.Abs(Scale.X) * (_direction == Directions.Left ? -1 : 1), Scale.Y);
    }

    public override void _ExitTree()
    {
        if (!Engine.IsEditorHint())
        {
            Enemy.KillAll -= OnKillAll;
        }
    }

    void OnKillAll() => stopShooting = true;

    public override void _Process(double delta)
    {
        AdjustForDirection();

        if (Engine.IsEditorHint()) return;

        if (!beganShooting)
        {
            ShootLoop();
            beganShooting = true;
        }
    }

    async void ShootLoop()
    {
        while (!stopShooting)
        {
            await ToSignal(GetTree().CreateTimer(shotRate, false), SceneTreeTimer.SignalName.Timeout);

            if (!IsInstanceValid(this) || !IsInsideTree() || stopShooting) return;

            Fire();
        }
    }

    void Fire()
    {
        string path = (Runtime.editorMode ? "editor" : "game") + "/main/level/level_assets/hazards";
        var parent = GetTree().CurrentScene.GetNodeOrNull<Node2D>(path);

        if (parent == null)
        {
            GD.PushError($"Launcher: hazards node not found at '{path}'");
            return;
        }

        MissileMorty.Spawn(missileMorty, parent, GetMuzzlePosition(), _direction);
    }

    Vector2 GetMuzzlePosition()
    {
        if (muzzle != null) return muzzle.GlobalPosition;

        Vector2 size = sprite.Texture.GetSize();
        return ToGlobal(new Vector2(size.X + 10f, -size.Y / 2f));
    }

    void AdjustForDirection()
    {
        if (Direction == _direction)
        {
            return;
        }

        _direction = Direction;

        int scaleMod = _direction == Directions.Left ? -1 : 1;

        Scale = new(Mathf.Abs(Scale.X) * scaleMod, Scale.Y);

        GlobalPosition = new(GlobalPosition.X + (scaleMod > 0 ? 32 : -32), GlobalPosition.Y);
    }
}