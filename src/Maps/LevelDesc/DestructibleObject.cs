using System;
using System.Linq;
using System.Xml.Linq;

namespace WallyMapSpinzor2;

public sealed class DestructibleObject : IDeserializable<DestructibleObject>, ISerializable, IDrawable, ICollisionParent, IAssetParent
{
    public double X { get; set; }
    public double Y { get; set; }
    public double ScaleX { get; set; } = 1;
    public double ScaleY { get; set; } = 1;
    public double Rotation { get; set; } = 0;

    public double HP { get; set; } = 100;
    public double ImpulseDamageMult { get; set; } = 1;
    public double HurtThreshold { get; set; } = 100;
    public string? DestroyPower { get; set; }
    public AbstractCollision[] Collisions { get; set; } = [];
    public Asset[] Assets { get; set; } = [];
    public Asset[] HurtAssets { get; set; } = [];
    public Asset[] TrimAssets { get; set; } = [];

    public DestructibleObject() { }
    private DestructibleObject(XElement e)
    {
        X = e.GetDoubleAttribute("X");
        Y = e.GetDoubleAttribute("Y");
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
        Rotation = e.GetDoubleAttribute("Rotation", 0);

        HP = e.GetDoubleAttribute("HP", 100);
        ImpulseDamageMult = e.GetDoubleAttribute("ImpulseDamageMult", 1);
        HurtThreshold = e.GetDoubleAttribute("HurtThreshold", HP);
        DestroyPower = e.GetAttributeOrNull("DestroyPower");
        Collisions = e.DeserializeCollisionChildren();
        foreach (AbstractCollision c in Collisions)
            c.Parent = this;
        Assets = e.DeserializeChildrenOfType<Asset>("Asset");
        foreach (Asset a in Assets)
            a.Parent = this;
        HurtAssets = e.DeserializeChildrenOfType<Asset>("HurtAsset");
        foreach (Asset a in HurtAssets)
            a.Parent = this;
        TrimAssets = e.DeserializeChildrenOfType<Asset>("TrimAsset");
        foreach (Asset a in TrimAssets)
            a.Parent = this;
    }
    public static DestructibleObject Deserialize(XElement e) => new(e);

    public void Serialize(XElement e)
    {
        e.SetAttributeValue("X", X);
        e.SetAttributeValue("Y", Y);

        if (ScaleX == ScaleY)
        {
            if (ScaleX != 1)
                e.SetAttributeValue("Scale", ScaleX);
        }
        else
        {
            if (ScaleX != 1)
                e.SetAttributeValue("ScaleX", ScaleX);
            if (ScaleY != 1)
                e.SetAttributeValue("ScaleY", ScaleY);
        }

        if (Rotation != 0)
            e.SetAttributeValue("Rotation", Rotation);

        if (HP != 100) e.SetAttributeValue("HP", HP);
        if (ImpulseDamageMult != 1) e.SetAttributeValue("ImpulseDamageMult", ImpulseDamageMult);
        if (HurtThreshold != HP) e.SetAttributeValue("HurtThreshold", HurtThreshold);
        if (DestroyPower is not null) e.SetAttributeValue("DestroyPower", DestroyPower);
        e.AddManySerialized(Collisions);
        e.AddManySerialized(Assets, "Asset");
        e.AddManySerialized(HurtAssets, "HurtAsset");
        e.AddManySerialized(TrimAssets, "TrimAsset");
    }

    public void DrawOn(ICanvas canvas, Transform trans, RenderConfig config, RenderContext context, RenderState state)
    {
        Transform colTrans = trans * CollisionTransform;
        foreach (AbstractCollision col in Collisions)
            col.DrawOn(canvas, colTrans, config, context, state);

        Transform assetTrans = trans * AssetTransform;

        switch (config.ShowDestructibleObjectAssets)
        {
            case RenderConfig.ShowDestructibleObjectAssetsConfigEnum.Normal:
                foreach (Asset asset in TrimAssets)
                    asset.DrawOn(canvas, assetTrans, config, context, state);
                foreach (Asset asset in Assets)
                    asset.DrawOn(canvas, assetTrans, config, context, state);
                break;
            case RenderConfig.ShowDestructibleObjectAssetsConfigEnum.Hurt:
                foreach (Asset asset in TrimAssets)
                    asset.DrawOn(canvas, assetTrans, config, context, state);
                foreach (Asset asset in HurtAssets)
                    asset.DrawOn(canvas, assetTrans, config, context, state);
                break;
        }
    }

    public Transform CollisionTransform => Transform.CreateTranslate(X, Y);
    public Transform AssetTransform => Transform.CreateFrom(
        x: X,
        y: Y,
        rot: Rotation * Math.PI / 180,
        scaleX: ScaleX,
        scaleY: ScaleY
    );

    (double, double) ICollisionParent.GetOffset(RenderContext context) => (0, 0);
    AbstractCollision[] ICollisionParent.Children { get => Collisions; set => Collisions = value; }

    AbstractAsset[] IAssetParent.GetChildrenArray(AbstractAsset child)
    {
        if (Assets.Contains(child)) return Assets;
        if (HurtAssets.Contains(child)) return HurtAssets;
        if (TrimAssets.Contains(child)) return TrimAssets;
        throw new ArgumentException("DestructibleObject does not have such a child");
    }

    void IAssetParent.SetChildrenArray(AbstractAsset child, AbstractAsset[] newArray)
    {
        if (Assets.Contains(child)) Assets = [.. newArray.Cast<Asset>()];
        else if (HurtAssets.Contains(child)) HurtAssets = [.. newArray.Cast<Asset>()];
        else if (TrimAssets.Contains(child)) TrimAssets = [.. newArray.Cast<Asset>()];
        else throw new ArgumentException("DestructibleObject does not have such a child");
    }
}