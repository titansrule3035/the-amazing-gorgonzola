using Godot;

public partial class ToolBarMenu : Control
{
    public ToolBarButton parentButton;

    public override void _Input(InputEvent @event)
    {
        if (!IsVisibleInTree() || parentButton == null)
        {
            return;
        }

        if (@event is not InputEventMouseButton mb)
        {
            return;
        }

        if (mb.ButtonIndex != MouseButton.Left || !mb.Pressed)
        {
            return;
        }

        bool clickedThis = GetGlobalRect().HasPoint(mb.GlobalPosition);
        bool clickedParent = parentButton.GetGlobalRect().HasPoint(mb.GlobalPosition);

        if (!clickedThis && !clickedParent)
        {
            parentButton.UpdateMenuAndButton(false);
        }
    }
}