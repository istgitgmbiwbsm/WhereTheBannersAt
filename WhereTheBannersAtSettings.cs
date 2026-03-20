using ExileCore.Shared.Attributes;
using ExileCore.Shared.Interfaces;
using ExileCore.Shared.Nodes;
using SharpDX;

namespace WhereTheBannersAt;

public class WhereTheBannersAtSettings : ISettings
{
    public ToggleNode Enable { get; set; } = new ToggleNode(false);
    public ToggleNode IgnoreFullscreenPanels { get; set; } = new ToggleNode(false);
    public ToggleNode IgnoreLargePanels { get; set; } = new ToggleNode(false);
    public ToggleNode DisableDrawOnLeftOrRightPanelsOpen { get; set; } = new ToggleNode(false);

    public DefianceBannerSettings Defiance { get; set; } = new();
    public DreadBannerSettings Dread { get; set; } = new();
    public WarBannerSettings War { get; set; } = new();
}

[Submenu(CollapsedByDefault = true)]
public class DefianceBannerSettings
{
    public ToggleNode Enable { get; set; } = new ToggleNode(true);
    public ToggleNode DrawWorld { get; set; } = new ToggleNode(true);
    public ToggleNode DrawMap { get; set; } = new ToggleNode(true);
    public ColorNode Color { get; set; } = new ColorNode(new Color(135, 206, 250));
    public RangeNode<float> Radius { get; set; } = new RangeNode<float>(46f, 10f, 150f);
    public RangeNode<int> Thickness { get; set; } = new RangeNode<int>(3, 1, 10);
    public RangeNode<int> Segments { get; set; } = new RangeNode<int>(24, 8, 64);
}

[Submenu(CollapsedByDefault = true)]
public class DreadBannerSettings
{
    public ToggleNode Enable { get; set; } = new ToggleNode(true);
    public ToggleNode DrawWorld { get; set; } = new ToggleNode(true);
    public ToggleNode DrawMap { get; set; } = new ToggleNode(true);
    public ColorNode Color { get; set; } = new ColorNode(new Color(220, 50, 50));
    public RangeNode<float> Radius { get; set; } = new RangeNode<float>(46f, 10f, 150f);
    public RangeNode<int> Thickness { get; set; } = new RangeNode<int>(3, 1, 10);
    public RangeNode<int> Segments { get; set; } = new RangeNode<int>(24, 8, 64);
}

[Submenu(CollapsedByDefault = true)]
public class WarBannerSettings
{
    public ToggleNode Enable { get; set; } = new ToggleNode(true);
    public ToggleNode DrawWorld { get; set; } = new ToggleNode(true);
    public ToggleNode DrawMap { get; set; } = new ToggleNode(true);
    public ColorNode Color { get; set; } = new ColorNode(new Color(255, 215, 0));
    public RangeNode<float> Radius { get; set; } = new RangeNode<float>(46f, 10f, 150f);
    public RangeNode<int> Thickness { get; set; } = new RangeNode<int>(3, 1, 10);
    public RangeNode<int> Segments { get; set; } = new RangeNode<int>(24, 8, 64);
}
