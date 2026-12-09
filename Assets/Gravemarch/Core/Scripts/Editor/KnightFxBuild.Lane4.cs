namespace Gravemarch.CoreEditor
{
    public sealed partial class KnightFxBuild
    {
        static readonly (string key, string path)[] ForkKits4 =
        {
            ("bonebreaker.a.land", "Assets/Synty/PolygonDarkFortress/Prefabs/Props/SM_Prop_Bone_02"),
            ("bonebreaker.b.needles", Particles + "ShardVine_Shooting_01"),
            ("bonebreaker.b.dust", Particles + "Smoke_Black_Large_01"),
            ("bulwark.break", Dungeon + "FX_Sparks_02"),
            ("bulwark.b.shock", Toolkit + "Gun Impact"),
            ("aegis.a.shell", Fx + "Step8/FX_Sigil_Step8_ward_blood_wine"),
            ("aegis.a.seep", Brush + "ward_blood"),
            ("aegis.b.shell", Fx + "Step8/FX_Sigil_Step8_ward_blood_t2_wine"),
            ("aegis.b.thickshell", Fx + "Step8/FX_Sigil_Step8_ward_blood_t3_wine"),
            ("aegis.b.break", Particles + "Explosion_Body_01"),
        };
    }
}
