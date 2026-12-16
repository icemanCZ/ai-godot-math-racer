using System.Collections.Generic;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// The things of the ice-cream parlour (<c>docs/ICECREAM_PLAN.md</c>): a cone with its scoops, a mug of hot chocolate,
/// the load of the cart on the trailer and the wish that floats over a waiting customer. Built of the plain shapes of
/// <see cref="Art"/>, each new for its node.
/// </summary>
internal static class IceCreamModels
{
    /// <summary>A wafer cone with a scoop of each flavour on top of each other, its tip at the node.</summary>
    internal static Node3D Cone(IReadOnlyList<Flavour> scoops, float scale = 1)
    {
        var cone = new Node3D { Name = "Cone", Scale = Vector3.One * scale };
        var wafer = Art.Cylinder(cone, new Vector3(0, .45f, 0), .02f, .3f, .9f, IceCreamPlans.WaferColor);
        wafer.Name = "Wafer";
        // The criss-cross of the wafer: two darker rings.
        Art.Cylinder(cone, new Vector3(0, .55f, 0), .2f, .2f, .04f, "b98445");
        Art.Cylinder(cone, new Vector3(0, .78f, 0), .27f, .27f, .04f, "b98445");
        for (int i = 0; i < scoops.Count; i++)
        {
            var scoop = Art.Ball(
                cone,
                new Vector3(0, 1.05f + i * .42f, 0),
                new Vector3(.66f, .56f, .66f),
                IceCreamPlans.ScoopColor(scoops[i])
            );
            scoop.Name = $"Scoop{i}";
        }
        // A cherry on the top scoop.
        float top = 1.05f + (scoops.Count - 1) * .42f + .32f;
        if (scoops.Count > 0)
            Art.Ball(cone, new Vector3(.06f, top, 0), new(.14f, .14f, .14f), "d8352a");
        return cone;
    }

    /// <summary>A red mug of hot chocolate with steam over it, its foot at the node.</summary>
    internal static Node3D Mug(float scale = 1)
    {
        var mug = new Node3D { Name = "Mug", Scale = Vector3.One * scale };
        Art.Cylinder(mug, new Vector3(0, .35f, 0), .34f, .38f, .7f, IceCreamPlans.MugColor);
        Art.Cylinder(mug, new Vector3(0, .69f, 0), .32f, .32f, .03f, IceCreamPlans.CocoaColor);
        var handle = Art.Cylinder(mug, new Vector3(.42f, .38f, 0), .13f, .13f, .08f, IceCreamPlans.MugColor);
        handle.RotationDegrees = new Vector3(90, 0, 0);
        for (int i = 0; i < 3; i++)
            Art.Ball(mug, new Vector3((i - 1) * .12f, .95f + i * .2f, 0), new(.16f, .2f, .16f), "f4f2ec");
        return mug;
    }

    /// <summary>
    /// The load of the trailer on a shift: a pale blue freezer box with a pink and white striped awning on four posts,
    /// a giant cone on the awning and a cone in each hole of its lid for every cone the cart still has; in the winter or
    /// the rain a kettle and mugs instead. The trailer is seen from behind, so it looks along −Z.
    /// </summary>
    internal static Node3D Cart(int cones, bool cocoa)
    {
        var cart = new Node3D { Name = "IceCreamCart" };
        Art.Block(cart, new Vector3(0, .45f, 0), new(1.5f, .9f, 1.9f), "bfe6f2");
        Art.Block(cart, new Vector3(0, .92f, 0), new(1.56f, .08f, 1.96f), "f4f2ec");
        foreach (var (x, z) in new[] { (-.7f, -.85f), (.7f, -.85f), (-.7f, .85f), (.7f, .85f) })
            Art.Cylinder(cart, new Vector3(x, 1.5f, z), .04f, .04f, 1.2f, "f4f2ec");
        for (int i = 0; i < 6; i++)
            Art.Block(
                cart,
                new Vector3(-.75f + (i + .5f) * .25f, 2.12f, 0),
                new(.25f, .08f, 2.1f),
                i % 2 == 0 ? IceCreamPlans.AwningPink : IceCreamPlans.AwningWhite
            );
        var big = Cone(new[] { Flavour.Strawberry, Flavour.Vanilla }, .8f);
        big.Position = new Vector3(0, 2.16f, 0);
        cart.AddChild(big);
        if (cocoa)
        {
            Art.Cylinder(cart, new Vector3(0, 1.2f, .3f), .3f, .25f, .5f, "b8bcc4");
            Art.Cylinder(cart, new Vector3(0, 1.5f, .3f), .08f, .08f, .12f, "3a3a40");
            for (int i = 0; i < cones; i++)
            {
                var mug = Mug(.42f);
                mug.Position = new Vector3(-.5f + (i % 4) * .33f, .96f, -.5f - (i / 4) * .32f);
                cart.AddChild(mug);
            }
            return cart;
        }
        for (int i = 0; i < cones; i++)
        {
            var cone = Cone(new[] { (Flavour)(i % 5) }, .34f);
            cone.Position = new Vector3(-.54f + (i % 4) * .36f, .8f, -.55f + (i / 4) * .5f);
            cart.AddChild(cone);
        }
        return cart;
    }

    /// <summary>
    /// The wish over a waiting customer: what it wants, a cone of its flavour (five scoops for the dragon) or a mug,
    /// large, on a white disc that stays lit at night, so that it is seen from far away.
    /// </summary>
    internal static Node3D Wish(Flavour flavour, bool cocoa, int scoops)
    {
        var wish = new Node3D { Name = "IceCreamWish" };
        var disc = Art.Cylinder(wish, new Vector3(0, .9f, -.15f), 1.25f, 1.25f, .08f, "fffaf0");
        disc.RotationDegrees = new Vector3(90, 0, 0);
        // A bubble that is light by day and by night, as a sign is.
        disc.MaterialOverride = new StandardMaterial3D
        {
            AlbedoColor = new Color("fffaf0"),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        disc.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        if (cocoa)
        {
            var mug = Mug(1.1f);
            wish.AddChild(mug);
        }
        else
        {
            var list = new List<Flavour>();
            for (int i = 0; i < scoops; i++)
                list.Add(i == 0 ? flavour : (Flavour)(((int)flavour + i) % 5));
            var cone = Cone(list, scoops > 1 ? .55f : .85f);
            cone.Position = new Vector3(0, scoops > 1 ? -.2f : 0, 0);
            wish.AddChild(cone);
        }
        return wish;
    }
}
