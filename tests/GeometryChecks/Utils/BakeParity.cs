// Compare nested mesh, metadata and animation fields against the reference fingerprints.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using MoreSailwindSails.Sails.FishermansFlyingSail;
using MoreSailwindSails.Sails.FishermansStaysail;
using MoreSailwindSails.Sails.LooseFootedSpritsail;
using MoreSailwindSails.Sails.TopsailGaff;
using MoreSailwindSails.Sails.Utils.Resources;
using YamlDotNet.RepresentationModel;

namespace MoreSailwindSails.Tests.GeometryChecks.Utils;

internal static class BakeParity
{
    private static string Fingerprint(params object[] values)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        void Write(object value)
        {
            writer.Write(value != null);
            switch (value)
            {
                case null:
                    break;
                case float number:
                    writer.Write(number);
                    break;
                case int index:
                    writer.Write(index);
                    break;
                case bool flag:
                    writer.Write(flag);
                    break;
                case string text:
                    writer.Write(text);
                    break;
                case Enum kind:
                    writer.Write(Convert.ToInt32(kind));
                    break;
                case Array array:
                    writer.Write(array.Length);
                    foreach (var item in array)
                        Write(item);
                    break;
                default:
                    // Compare the original bake schema independently of cache keys and storage.
                    const BindingFlags flags =
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    var fields = value.GetType().GetFields(flags).Cast<MemberInfo>();
                    if (value is ISailBake)
                        fields = fields
                            .Where(f => f.Name != "Build")
                            .Concat(value.GetType().GetProperties(flags).Where(p => p.CanWrite));
                    if (value is SailMeshPart)
                        fields = fields.Where(f => f.Name != "Key");
                    foreach (var field in fields.OrderBy(f => f.Name, StringComparer.Ordinal))
                    {
                        // Animation channels and struck assemblies have separate legacy fingerprints.
                        if (
                            field.Name == "Animation"
                            && (
                                value is FishermansStaysailMeshData
                                || value is FishermansFlyingSailMeshData
                            )
                        )
                            continue;
                        if (
                            field.Name == "Struck"
                            && (
                                value is TopsailGaffAssetData
                                || value is LooseFootedSpritsailAssetData
                            )
                        )
                            continue;
                        writer.Write(field.Name);
                        if (field is PropertyInfo property)
                            Write(property.GetValue(value));
                        else
                        {
                            var info = (FieldInfo)field;
                            var item = info.GetValue(value);
                            // Absent optional parts used to be zero-initialized structs.
                            if (
                                item == null
                                && typeof(SailMeshPart).IsAssignableFrom(info.FieldType)
                            )
                                item = Activator.CreateInstance(info.FieldType);
                            Write(item);
                        }
                    }
                    break;
            }
        }
        Write(values);
        return Convert.ToHexString(SHA256.HashData(stream.ToArray()));
    }

    internal static BakedMeshResource Configured(string definition, string field, BakeKind expected)
    {
        using var stream = typeof(BakeParity).Assembly.GetManifestResourceStream(
            definition + (field == "struckAsset" ? ".family.yaml" : ".sail.yaml")
        );
        using var reader = new StreamReader(stream);
        var yaml = new YamlStream();
        yaml.Load(reader);
        return BakedMeshResource.Load(
            asset: ((YamlScalarNode)yaml.Documents.Single().RootNode[field]).Value,
            expected: expected
        );
    }

    internal static FishermansStaysailReader Staysail(string mark) =>
        new(resource: Configured($"FishermansStaysailMk{mark}", "asset", BakeKind.Staysail));

    internal static FishermansFlyingSailReader FlyingSail() =>
        new(resource: Configured("FishermansFlyingSail", "asset", BakeKind.FlyingSail));

    internal static TopsailGaffReader Gaff(string mark) =>
        new(
            resource: Configured($"TopsailGaffMk{mark}", "asset", BakeKind.Gaff),
            struck: Configured("TopsailGaff", "struckAsset", BakeKind.GaffStruck)
        );

    internal static LooseFootedSpritsailReader Spritsail(string mark) =>
        new(
            resource: Configured($"LooseFootedSpritsailMk{mark}", "asset", BakeKind.Spritsail),
            struck: Configured("LooseFootedSpritsail", "struckAsset", BakeKind.SpritsailStruck)
        );

    private static object[] Shared(Type type, object instance = null) =>
        type.GetFields(
                (instance == null ? BindingFlags.Static : BindingFlags.Instance)
                    | BindingFlags.NonPublic
            )
            .Where(f => !f.IsPrivate && f.Name != "Blocks")
            .OrderBy(f => f.Name, StringComparer.Ordinal)
            .Select(f => f.GetValue(instance))
            .ToArray();

    internal static void Run()
    {
        void Check(string asset, string expected, params object[] values)
        {
            string actual = Fingerprint(values);
            if (actual != expected)
                throw new Exception($"{asset} decoded data changed: {actual}");
        }
        var flying = FlyingSail().Create();
        Check(
            "FishermansFlyingSailBakedMesh",
            "0001D952BDABD27983EED7610AC90186C9701A4D9C6E93815B34D9295FB2DC5D",
            flying,
            flying.Animation.ReefIn,
            flying.Animation.ReefOut,
            flying.Animation.Sheet
        );
        var mkA = Staysail("A").Create();
        Check(
            "FishermansStaysailMkABakedMesh",
            "2541497F9F77BFE0AA879208A6F69CB921BABC759DFC518F64153AECAA3CC5B2",
            mkA,
            mkA.Animation
        );
        var mkB = Staysail("B").Create();
        Check(
            "FishermansStaysailMkBBakedMesh",
            "EB7C5B5465E3692CA6B146D96A001AFF063FF4954335855589C32E52E23658F1",
            mkB,
            mkB.Animation
        );
        var mkC = Staysail("C").Create();
        Check(
            "FishermansStaysailMkCBakedMesh",
            "BF67FB8AB68A19F807B83A864C623D70827BD8D1A3440F67371A312A34950280",
            mkC,
            mkC.Animation
        );
        Check(
            "LooseFootedSpritsailMkABakedAsset",
            "6509A5F9A224B1E2C881DAD379DDE8DCFFB4C33F11CF3DF34962224831963552",
            Spritsail("A").Create()
        );
        Check(
            "LooseFootedSpritsailMkBBakedAsset",
            "49364301B62E6059E15B80A771E671D3888E26BC0699348443FA4AE2C7B8A10B",
            Spritsail("B").Create()
        );
        Check(
            "LooseFootedSpritsailMkCBakedAsset",
            "34665B8C4E7F0D9EC954AE3C938AEFDC083527882897FDFE900FE4EF2B8AC032",
            Spritsail("C").Create()
        );
        Check(
            "LooseFootedSpritsailMkDBakedAsset",
            "38886B82EFCCB61855ACA7331BBC18589C880DAA41FB8412BBC3512D35C0B13B",
            Spritsail("D").Create()
        );
        Check(
            "LooseFootedSpritsailStruckBakedAsset",
            "C3DDEFEAE67DFA4D08C0279182A55B39B38067D09B17B03FCC52B29F171F6A7E",
            Shared(typeof(LooseFootedSpritsailStruck), Spritsail("A").Create().Struck)
        );
        Check(
            "TopsailGaffMkABakedAsset",
            "DBA95CC61303973C3622BA50BAE7E861A6CA39642856054DB771CE5FE003C286",
            Gaff("A").Create()
        );
        Check(
            "TopsailGaffMkARBakedAsset",
            "9EA06BF3A471B0BBA129E2E3A1B999499BF6C288053C1A7F2F2895DB3F9ADC4C",
            Gaff("AR").Create()
        );
        Check(
            "TopsailGaffMkBBakedAsset",
            "F4E926E67E664A8A02E70F78F5F07838AF327C80D8CF6FF081823963B550E13D",
            Gaff("B").Create()
        );
        Check(
            "TopsailGaffMkBRBakedAsset",
            "2A1B04E739385CBCCD2FBE0C44E4CE0B7FA5BEA154365EAC9A1A0736185CA613",
            Gaff("BR").Create()
        );
        Check(
            "TopsailGaffMkCBakedAsset",
            "B68069C1F86D4E23F0BAC3C626A776AE0FACD3C4680510AC201843BAB7B8FCF6",
            Gaff("C").Create()
        );
        Check(
            "TopsailGaffMkCRBakedAsset",
            "A32F84D3EE5C72DBA8E7D92D937DA0D4CB7C33B301F11A04DD3AB304C18079E8",
            Gaff("CR").Create()
        );
        Check(
            "TopsailGaffMkDBakedAsset",
            "E18D618EAF033717968C24C49D4C5DA402D0F5871BE639F3D9A0B9647FCBB235",
            Gaff("D").Create()
        );
        Check(
            "TopsailGaffMkDRBakedAsset",
            "9F2C88FFAD0EE420F7CED6A5130BDC3668FD34E4419517EC440FA8DE9711AF5C",
            Gaff("DR").Create()
        );
        Check(
            "TopsailGaffStruckBakedAsset",
            "6AC5203F5AB2FD09B14C9448385B97C90C3D4F2637E12F74954CD09E73548F90",
            Shared(typeof(TopsailGaffStruck), Gaff("A").Create().Struck)
        );
        Console.WriteLine("PASS: 19 decoded assets match the reference fingerprints.");
    }
}
