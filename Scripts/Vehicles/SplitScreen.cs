using System.Collections.Generic;
using Godot;

namespace MathRacer.Vehicles;

/// <summary>
/// The screen of the game for two: the valley drawn twice side by side, the first car on the left and the second on
/// the right. Each half is a <see cref="SubViewport"/> that draws the game's own world through a camera of its own,
/// which takes the place and the lens of a <see cref="FollowCamera"/> every frame; the follow cameras stay where they
/// were, so everything that reads the camera of the game (the arrows of the corner panels, the stars, the grass) goes
/// on reading the first car's. While the halves are shown, the window itself draws no valley, only the panels over it.
/// </summary>
public partial class SplitScreen : CanvasLayer
{
    private sealed record Half(SubViewportContainer Frame, SubViewport View, Camera3D Eye, Camera3D Source);

    private readonly List<Half> halves = new();
    private ColorRect? divider;

    /// <summary>The width of the line between the halves, in pixels.</summary>
    private const float DividerWidth = 6;

    public SplitScreen()
    {
        Name = "SplitScreen";
        // Under the panels of the game, which are on the layer 1 and above.
        Layer = -1;
        // After the follow cameras have moved.
        ProcessPriority = 1000;
    }

    internal bool IsOpen => halves.Count > 0;

    /// <summary>The cameras that draw the halves, left and right, for the checks.</summary>
    internal IEnumerable<Camera3D> Eyes
    {
        get
        {
            foreach (var half in halves)
                yield return half.Eye;
        }
    }

    internal IEnumerable<SubViewport> Views
    {
        get
        {
            foreach (var half in halves)
                yield return half.View;
        }
    }

    /// <summary>Divides the screen: <paramref name="left"/> draws the left half, <paramref name="right"/> the right.</summary>
    internal void Open(Camera3D left, Camera3D right)
    {
        Close();
        var window = GetViewport();
        halves.Add(AddHalf(left, 0, .5f, window));
        halves.Add(AddHalf(right, .5f, 1, window));
        divider = new ColorRect
        {
            Name = "Divider",
            Color = new Color("2b3a40"),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        AddChild(divider);
        divider.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        divider.AnchorBottom = 1;
        divider.OffsetLeft = -DividerWidth / 2;
        divider.OffsetRight = DividerWidth / 2;
        divider.OffsetTop = 0;
        divider.OffsetBottom = 0;
        Sync();
        window.Disable3D = true;
    }

    /// <summary>Gives the whole screen back to the first car.</summary>
    internal void Close()
    {
        if (halves.Count == 0)
            return;
        foreach (var half in halves)
        {
            RemoveChild(half.Frame);
            half.Frame.QueueFree();
        }
        halves.Clear();
        if (divider != null)
        {
            RemoveChild(divider);
            divider.QueueFree();
            divider = null;
        }
        GetViewport().Disable3D = false;
    }

    private Half AddHalf(Camera3D source, float from, float to, Viewport window)
    {
        var frame = new SubViewportContainer
        {
            Name = from == 0 ? "LeftHalf" : "RightHalf",
            Stretch = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        AddChild(frame);
        frame.AnchorLeft = from;
        frame.AnchorRight = to;
        frame.AnchorTop = 0;
        frame.AnchorBottom = 1;
        frame.OffsetLeft = frame.OffsetRight = frame.OffsetTop = frame.OffsetBottom = 0;
        // The window's own way of drawing, so that a half looks as the whole screen did.
        var view = new SubViewport
        {
            Name = "View",
            World3D = window.FindWorld3D(),
            HandleInputLocally = false,
            GuiDisableInput = true,
            AudioListenerEnable3D = false,
            Msaa3D = window.Msaa3D,
            ScreenSpaceAA = window.ScreenSpaceAA,
            UseTaa = window.UseTaa,
            UseDebanding = window.UseDebanding,
            UseOcclusionCulling = window.UseOcclusionCulling,
            MeshLodThreshold = window.MeshLodThreshold,
            Scaling3DMode = window.Scaling3DMode,
            Scaling3DScale = window.Scaling3DScale,
            FsrSharpness = window.FsrSharpness,
            TextureMipmapBias = window.TextureMipmapBias,
            AnisotropicFilteringLevel = window.AnisotropicFilteringLevel,
            PositionalShadowAtlasSize = window.PositionalShadowAtlasSize,
            PositionalShadowAtlas16Bits = window.PositionalShadowAtlas16Bits,
            UseHdr2D = window.UseHdr2D,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        frame.AddChild(view);
        var eye = new Camera3D { Name = "Eye", Current = true };
        view.AddChild(eye);
        return new Half(frame, view, eye, source);
    }

    public override void _Process(double delta) => Sync();

    /// <summary>
    /// The window outlives the scene, which is loaded again for another game: it must draw the valley again even when
    /// the screen was divided as the scene went.
    /// </summary>
    public override void _ExitTree()
    {
        if (halves.Count > 0)
            GetViewport().Disable3D = false;
    }

    /// <summary>Puts each camera of a half where its follow camera is, with the same lens.</summary>
    private void Sync()
    {
        foreach (var half in halves)
        {
            var source = half.Source;
            if (!IsInstanceValid(source))
                continue;
            var eye = half.Eye;
            eye.GlobalTransform = source.GlobalTransform;
            eye.Projection = source.Projection;
            eye.KeepAspect = source.KeepAspect;
            eye.Fov = source.Fov;
            eye.Size = source.Size;
            eye.Near = source.Near;
            eye.Far = source.Far;
            eye.HOffset = source.HOffset;
            eye.VOffset = source.VOffset;
            eye.CullMask = source.CullMask;
            eye.Environment = source.Environment;
            eye.Attributes = source.Attributes;
        }
    }
}
