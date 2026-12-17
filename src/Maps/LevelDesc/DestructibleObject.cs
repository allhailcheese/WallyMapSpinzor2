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
    public AssetChild[] AssetChildren { get; set; } = [];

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

        AssetChild[] assets = e.DeserializeChildrenOfType<AssetChild>("Asset");
        foreach (AssetChild child in assets) child.Type = DestructibleObjectChildTypeEnum.BASE;
        AssetChild[] hurtAssets = e.DeserializeChildrenOfType<AssetChild>("HurtAsset");
        foreach (AssetChild child in assets) child.Type = DestructibleObjectChildTypeEnum.HURT;
        AssetChild[] trimAssets = e.DeserializeChildrenOfType<AssetChild>("TrimAsset");
        foreach (AssetChild child in assets) child.Type = DestructibleObjectChildTypeEnum.TRIM;

        AssetChildren = [.. assets, .. hurtAssets, .. trimAssets];
        foreach (AssetChild a in AssetChildren)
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
        e.AddManySerialized(AssetChildren);
    }

    string ISerializable.GetXmlName() => "DestructibleCollision";

    public override void DrawOn(ICanvas canvas, Transform trans, RenderConfig config, RenderContext context, RenderState state)
    {
        Transform colTrans = trans * Transform.CreateTranslate(X, Y);
        foreach (AbstractCollision col in Collisions)
            col.DrawOn(canvas, colTrans, config, context, state);

        // hurtbox
        if (config.ShowDestrucibleObjectHurtbox && Collisions.Length > 0)
        {
            double left = Collisions.Min((col) => Math.Min(col.X1, col.X2));
            double right = Collisions.Max((col) => Math.Max(col.X1, col.X2));
            double top = Collisions.Min((col) => Math.Min(col.Y1, col.Y2));
            double bottom = Collisions.Max((col) => Math.Max(col.Y1, col.Y2));
            canvas.DrawBoxCapsule(left, top, right - left, bottom - top, config.ColorDestructibleObjectHurtbox, colTrans, DrawPriorityEnum.DATA, this);
        }

        if (config.ShowDestructibleObjectAssets != RenderConfig.ShowDestructibleObjectAssetsConfigEnum.None)
        {
            Transform assetTrans = trans * Transform;
            // first trim assets. they are drawn behind.
            foreach (AssetChild asset in AssetChildren)
                if (asset.Type == DestructibleObjectChildTypeEnum.TRIM)
                    asset.DrawOn(canvas, assetTrans, config, context, state);
            // then the other assets
            DestructibleObjectChildTypeEnum toShow = config.ShowDestructibleObjectAssets switch
            {
                RenderConfig.ShowDestructibleObjectAssetsConfigEnum.Normal => DestructibleObjectChildTypeEnum.BASE,
                RenderConfig.ShowDestructibleObjectAssetsConfigEnum.Hurt => DestructibleObjectChildTypeEnum.HURT,
                _ => throw new Exception(),
            };
            foreach (AssetChild asset in AssetChildren)
                if (asset.Type == toShow)
                    asset.DrawOn(canvas, assetTrans, config, context, state);
        }
    }

    (double, double) ICollisionParent.GetOffset(RenderContext context) => (0, 0);
    AbstractCollision[] ICollisionParent.Children { get => Collisions; set => Collisions = value; }

    AbstractAsset[] IAssetParent.Children { get => AssetChildren; set => AssetChildren = [.. value.Cast<AssetChild>()]; }

    public sealed class AssetChild : AbstractAssetWithAssetName, IDeserializable<AssetChild>, ISerializable
    {
        public DestructibleObjectChildTypeEnum Type { get; set; }

        public AssetChild() : base() { }
        private AssetChild(XElement e) : base(e) { }
        public static AssetChild Deserialize(XElement e) => new(e);

        string ISerializable.GetXmlName() => Type switch
        {
            DestructibleObjectChildTypeEnum.BASE => "Asset",
            DestructibleObjectChildTypeEnum.HURT => "HurtAsset",
            DestructibleObjectChildTypeEnum.TRIM => "TrimAsset",
            _ => throw new ArgumentOutOfRangeException($"Unknown destructible object asset child type {Type}"),
        };
    }
}

public enum DestructibleObjectChildTypeEnum
{
    BASE,
    HURT,
    TRIM,
}