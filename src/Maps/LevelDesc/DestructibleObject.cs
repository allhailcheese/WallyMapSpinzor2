using System;
using System.Linq;
using System.Xml.Linq;

namespace WallyMapSpinzor2;

public sealed class DestructibleObject : AbstractAsset, IDeserializable<DestructibleObject>, ISerializable, ICollisionParent, IAssetParent
{
    public double HP { get; set; } = 100;
    public double ImpulseDamageMult { get; set; } = 1;
    public double HurtThreshold { get; set; } = 100;
    public string? DestroyPower { get; set; }
    public AbstractCollision[] Collisions { get; set; } = [];
    public Asset[] Assets { get; set; } = [];
    public Asset[] HurtAssets { get; set; } = [];
    public Asset[] TrimAssets { get; set; } = [];

    public DestructibleObject() : base() { }
    private DestructibleObject(XElement e) : base(e)
    {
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

    public override void Serialize(XElement e)
    {
        base.Serialize(e);
        if (HP != 100) e.SetAttributeValue("HP", HP);
        if (ImpulseDamageMult != 1) e.SetAttributeValue("ImpulseDamageMult", ImpulseDamageMult);
        if (HurtThreshold != HP) e.SetAttributeValue("HurtThreshold", HurtThreshold);
        if (DestroyPower is not null) e.SetAttributeValue("DestroyPower", DestroyPower);
        e.AddManySerialized(Collisions);
        e.AddManySerialized(Assets, "Asset");
        e.AddManySerialized(HurtAssets, "HurtAsset");
        e.AddManySerialized(TrimAssets, "TrimAsset");
    }

    string ISerializable.GetXmlName() => "DestructibleCollision";

    public override void DrawOn(ICanvas canvas, Transform trans, RenderConfig config, RenderContext context, RenderState state)
    {
        Transform colTrans = trans * Transform.CreateTranslate(X, Y);
        foreach (AbstractCollision col in Collisions)
            col.DrawOn(canvas, colTrans, config, context, state);

        Transform assetTrans = trans * Transform;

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