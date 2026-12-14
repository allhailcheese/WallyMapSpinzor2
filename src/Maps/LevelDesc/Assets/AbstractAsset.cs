using System;
using System.IO;
using System.Xml.Linq;

namespace WallyMapSpinzor2;

public abstract class AbstractAsset : ISerializable, IDrawable
{
    public double Rotation { get; set; } = 0;
    public double ScaleX { get; set; } = 1;
    public double ScaleY { get; set; } = 1;
    public double X { get; set; }
    public double Y { get; set; }

    public IAssetParent? Parent { get; set; }

    public AbstractAsset() { }
    protected AbstractAsset(XElement e)
    {
        Rotation = e.GetDoubleAttribute("Rotation", 0);
        if (e.HasAttribute("Scale"))
        {
            double scale = e.GetDoubleAttribute("Scale", 1);
            ScaleX = scale;
            ScaleY = scale;
        }
        else
        {
            ScaleX = e.GetDoubleAttribute("ScaleX", 1);
            ScaleY = e.GetDoubleAttribute("ScaleY", 1);
        }
        X = e.GetDoubleAttribute("X", 0);
        Y = e.GetDoubleAttribute("Y", 0);
    }

    public virtual void Serialize(XElement e)
    {
        if (Rotation != 0)
            e.SetAttributeValue("Rotation", Rotation);

        bool hasScaleX = ScaleX != 1;
        bool hasScaleY = ScaleY != 1;
        if (hasScaleX && hasScaleY && ScaleX == ScaleY)
        {
            e.SetAttributeValue("Scale", ScaleX);
        }
        else
        {
            if (hasScaleX)
                e.SetAttributeValue("ScaleX", ScaleX);
            if (hasScaleY)
                e.SetAttributeValue("ScaleY", ScaleY);
        }

        if (X != 0)
            e.SetAttributeValue("X", X);
        if (Y != 0)
            e.SetAttributeValue("Y", Y);
    }

    public virtual DrawPriorityEnum DrawPriority => DrawPriorityEnum.MIDGROUND;

    public abstract void DrawOn(ICanvas canvas, Transform trans, RenderConfig config, RenderContext context, RenderState state);

    public virtual Transform Transform => Transform.CreateFrom(
        x: X,
        y: Y,
        rot: Rotation * Math.PI / 180,
        scaleX: ScaleX,
        scaleY: ScaleY
    );
}

// MAY have an AssetName, not must
public abstract class AbstractAssetWithAssetName : AbstractAsset
{
    public string? AssetName { get; set; }
    public double? W { get; set; }
    public double? H { get; set; }

    public AbstractAssetWithAssetName() : base() { }
    protected AbstractAssetWithAssetName(XElement e) : base(e)
    {
        AssetName = e.GetAttributeOrNull("AssetName");
        W = e.GetDoubleAttributeOrNull("W");
        H = e.GetDoubleAttributeOrNull("H");
    }

    public override void Serialize(XElement e)
    {
        if (AssetName is not null)
            e.SetAttributeValue("AssetName", AssetName);
        base.Serialize(e);
        if (H is not null)
            e.SetAttributeValue("H", H);
        if (W is not null)
            e.SetAttributeValue("W", W);
    }

    public override void DrawOn(ICanvas canvas, Transform trans, RenderConfig config, RenderContext context, RenderState state)
    {
        if (!config.ShowAssets)
            return;

        if (AssetName is null)
            return;

        if (context.AssetDir is null)
            throw new InvalidOperationException("Attempting to draw an asset, but the render context is missing the AssetDir.");

        string path = Path.Combine(context.AssetDir, AssetName);
        canvas.DrawTextureRect(path, 0, 0, W, H, trans * Transform, DrawPriority, this);
    }

    public override Transform Transform => AssetName is null ? base.Transform : Transform.CreateFrom(
        x: X,
        y: Y,
        rot: Rotation * Math.PI / 180,
        scaleX: W is not null ? 1 : ScaleX,
        scaleY: H is not null ? 1 : ScaleY
    );
}

public interface IAssetParent
{
    public AbstractAsset[]? GetChildrenArray(AbstractAsset child);
    public void SetChildrenArray(AbstractAsset child, AbstractAsset[] newArray);
}