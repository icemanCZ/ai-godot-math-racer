using System.Collections.Generic;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// The models of the shape yard (<c>docs/SHAPES_PLAN.md</c>): each solid as a piece standing on its base, a stack of
/// them, the skittles, and the flat prints of their faces. Each model is made for its own place; the meshes are not
/// shared between instances.
/// </summary>
internal static class ShapeSolids
{
    /// <summary>
    /// A piece standing with the middle of its base at the node's origin, <paramref name="scale"/> times the size of
    /// the yard's pieces. The roof shows its triangle towards -Z and +Z, as seen from the gate.
    /// </summary>
    internal static Node3D Piece(ShapePiece piece, float scale = 1)
    {
        var node = new Node3D { Name = $"{piece.Solid}" };
        float u = ShapePlans.Unit * scale;
        string color = ShapePlans.Hex(piece.Color);
        switch (piece.Solid)
        {
            case ShapeSolid.Cube:
                Art.Mesh(node, new BoxMesh { Size = new Vector3(u, u, u) }, new(0, u / 2, 0), Vector3.One, color);
                // The dots of a die on its front, so that a cube reads as one.
                Art.Ball(node, new(0, u / 2, -u / 2), new(u * .16f, u * .16f, u * .04f), "fbfbf7");
                break;
            case ShapeSolid.Block:
                Art.Mesh(
                    node,
                    new BoxMesh { Size = new Vector3(u, u * 1.5f, u) },
                    new(0, u * .75f, 0),
                    Vector3.One,
                    color
                );
                break;
            case ShapeSolid.Ball:
                Art.Mesh(
                    node,
                    new SphereMesh
                    {
                        Radius = u / 2,
                        Height = u,
                        RadialSegments = 20,
                        Rings = 10,
                    },
                    new(0, u / 2, 0),
                    Vector3.One,
                    color
                );
                Art.Ball(node, new(u * .14f, u * .72f, -u * .3f), Vector3.One * u * .14f, "fff6d0");
                break;
            case ShapeSolid.Cylinder:
                Art.Mesh(
                    node,
                    new CylinderMesh
                    {
                        TopRadius = u / 2,
                        BottomRadius = u / 2,
                        Height = u,
                        RadialSegments = 20,
                    },
                    new(0, u / 2, 0),
                    Vector3.One,
                    color
                );
                break;
            case ShapeSolid.Cone:
                Art.Mesh(
                    node,
                    new CylinderMesh
                    {
                        TopRadius = 0,
                        BottomRadius = u / 2,
                        Height = u * 1.25f,
                        RadialSegments = 20,
                    },
                    new(0, u * .625f, 0),
                    Vector3.One,
                    color
                );
                break;
            default:
                Art.Mesh(
                    node,
                    new PrismMesh { Size = new Vector3(u, u * .8f, u) },
                    new(0, u * .4f, 0),
                    Vector3.One,
                    color
                );
                break;
        }
        return node;
    }

    /// <summary>A stack of pieces from the bottom up, each standing on the one under it.</summary>
    internal static Node3D Stack(IReadOnlyList<ShapePiece> pieces, float scale = 1)
    {
        var node = new Node3D { Name = "Stack" };
        float y = 0;
        foreach (var piece in pieces)
        {
            var model = Piece(piece, scale);
            model.Position = new Vector3(0, y, 0);
            node.AddChild(model);
            y += ShapePlans.Height(piece.Solid) * scale;
        }
        return node;
    }

    /// <summary>The height of a stack (m).</summary>
    internal static float StackHeight(IReadOnlyList<ShapePiece> pieces, float scale = 1)
    {
        float y = 0;
        foreach (var piece in pieces)
            y += ShapePlans.Height(piece.Solid) * scale;
        return y;
    }

    /// <summary>A white skittle with a red band, its foot at the node's origin.</summary>
    internal static Node3D Skittle()
    {
        var node = new Node3D { Name = "Skittle" };
        Art.Cylinder(node, new(0, .35f, 0), .2f, .13f, .7f, "fbfbf7");
        Art.Ball(node, new(0, .78f, 0), new(.26f, .3f, .26f), "fbfbf7");
        Art.Cylinder(node, new(0, .58f, 0), .14f, .14f, .1f, "d8352a");
        return node;
    }

    /// <summary>
    /// The print of a face on the ground, flat, in <paramref name="color"/>: a square, a circle, a triangle or a
    /// rectangle, about a piece's side across.
    /// </summary>
    internal static Node3D Print(ShapeHole face, string color, float size = ShapePlans.Unit)
    {
        var node = new Node3D { Name = $"Print{face}" };
        switch (face)
        {
            case ShapeHole.Square:
                Art.Block(node, Vector3.Zero, new(size, .03f, size), color);
                break;
            case ShapeHole.Rectangle:
                Art.Block(node, Vector3.Zero, new(size, .03f, size * 1.5f), color);
                break;
            case ShapeHole.Circle:
                Art.Cylinder(node, Vector3.Zero, size / 2, size / 2, .03f, color);
                break;
            default:
            {
                // A triangle: a prism lying flat with its point away from the pad.
                var prism = Art.Mesh(
                    node,
                    new PrismMesh { Size = new Vector3(size, size * .85f, .03f) },
                    Vector3.Zero,
                    Vector3.One,
                    color
                );
                prism.RotationDegrees = new Vector3(-90, 0, 0);
                break;
            }
        }
        foreach (var mesh in node.GetChildren())
            if (mesh is GeometryInstance3D geometry)
                geometry.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return node;
    }

    /// <summary>The hole of a face in a wall, dark, facing -X (out of the wall on the right of the yard).</summary>
    internal static Node3D Hole(ShapeHole face, float size = ShapePlans.Unit * 1.25f)
    {
        var hole = Print(face, "2a2622", size);
        hole.RotationDegrees = new Vector3(0, 0, 90);
        return hole;
    }
}
