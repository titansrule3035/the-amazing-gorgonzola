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

    bool stopShooting = false;

    public override void _Ready()
    {
        sprite = GetNode<Sprite2D>("sprite");
        muzzle = GetNodeOrNull<Marker2D>("muzzle");

        if (Engine.IsEditorHint()) return;

        Enemy.KillAll += OnKillAll;

        AdjustForDirection();
        
        ShootLoop();
    }

    public override void _ExitTree()
    {
        if (!Engine.IsEditorHint())
        {
            Enemy.KillAll -= OnKillAll;
            stopShooting = true;
        }
    }

    void OnKillAll() => stopShooting = true;

    public override void _Process(double delta)
    {
        AdjustForDirection();
    }

    async void ShootLoop()
    {
        // Initial delay before the first shot.
        await ToSignal(GetTree().CreateTimer(shotRate, processAlways: false), SceneTreeTimer.SignalName.Timeout);

        while (!stopShooting)
        {
            if (!IsInstanceValid(this) || !IsInsideTree()) return;

            Fire();

            // Delay between subsequent shots.
            await ToSignal(GetTree().CreateTimer(shotRate, processAlways: false), SceneTreeTimer.SignalName.Timeout);
        }
    }

    void Fire()
    {
        if (stopShooting || !IsInsideTree()) return;

        string path = (Runtime.editorMode ? "editor" : "game") + "/main/level/level_assets/hazards";
        var parent = GetTree().CurrentScene.GetNodeOrNull<Node2D>(path);

        if (parent == null)
        {
            GD.PushError($"Launcher: hazards node not found at '{path}'");
            return;
        }

        Node2D spawnPoint = GetNode<Node2D>("spawn_point");

        spawnPoint.Position = _direction == Directions.Right ? new Vector2(36, -32) : new Vector2(-68, -32);

        MissileMorty.Spawn(missileMorty, parent, spawnPoint.GlobalPosition, _direction);
    }

    void AdjustForDirection()
    {
        if (Direction == _direction) return;

        _direction = Direction;
        sprite.FlipH = _direction == Directions.Left;
    }
}