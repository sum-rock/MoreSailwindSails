// Compare nested mesh, metadata and animation fields against the reference fingerprints.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using MoreSailwindSails.FishermansStay;
using MoreSailwindSails.Sails.FishermansFlyingSail;
using MoreSailwindSails.Sails.FishermansStaysail;
using MoreSailwindSails.Sails.LooseFootedSpritsail;
using MoreSailwindSails.Sails.TopsailGaff;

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
                    foreach (
                        var field in value
                            .GetType()
                            .GetFields(
                                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                            )
                            .OrderBy(f => f.Name, StringComparer.Ordinal)
                    )
                    {
                        // Struck assemblies have their own legacy fingerprints below.
                        if (
                            field.Name == "Struck"
                            && (
                                value is TopsailGaffAssetData
                                || value is LooseFootedSpritsailAssetData
                            )
                        )
                            continue;
                        writer.Write(field.Name);
                        Write(field.GetValue(value));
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
            definition + (field == "struckAsset" ? ".family.json" : ".sail.json")
        );
        using var json = JsonDocument.Parse(stream);
        return BakedMeshResource.Load(
            asset: json.RootElement.GetProperty(field).GetString(),
            expected: expected
        );
    }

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
        Check(
            "FishermansFlyingSailBakedMesh",
            "0001D952BDABD27983EED7610AC90186C9701A4D9C6E93815B34D9295FB2DC5D",
            FishermansFlyingSailReader.Create(),
            FishermansFlyingSailReader.CreateReefIn(),
            FishermansFlyingSailReader.CreateReefOut(),
            FishermansFlyingSailReader.CreateSheet()
        );
        Check(
            "FishermansStayBakedMesh",
            "4D31FA06C11F4736C7586474EDA90E5DC54522D9A7453EA66D4935C90A412A78",
            new object[] { FishermansStayReader.CreateCollar(), FishermansStayReader.CreateRope() }
                .Concat(Shared(typeof(FishermansStayReader)))
                .ToArray()
        );
        Check(
            "FishermansStaysailMkABakedMesh",
            "2541497F9F77BFE0AA879208A6F69CB921BABC759DFC518F64153AECAA3CC5B2",
            FishermansStaysailReader.Create(mark: "A"),
            FishermansStaysailReader.CreateAnimation(mark: "A")
        );
        Check(
            "FishermansStaysailMkBBakedMesh",
            "EB7C5B5465E3692CA6B146D96A001AFF063FF4954335855589C32E52E23658F1",
            FishermansStaysailReader.Create(mark: "B"),
            FishermansStaysailReader.CreateAnimation(mark: "B")
        );
        Check(
            "FishermansStaysailMkCBakedMesh",
            "BF67FB8AB68A19F807B83A864C623D70827BD8D1A3440F67371A312A34950280",
            FishermansStaysailReader.Create(mark: "C"),
            FishermansStaysailReader.CreateAnimation(mark: "C")
        );
        Check(
            "LooseFootedSpritsailMkABakedAsset",
            "B04AF3A186F5700D9A7B625A7CDE6E5587A33D23611A59486F96CDBBA5701494",
            Spritsail("A").Create()
        );
        Check(
            "LooseFootedSpritsailMkBBakedAsset",
            "2E0EA3A4276FD51853DA5D11556966C66AEAFE538B00F796EBC4D4A92C445D19",
            Spritsail("B").Create()
        );
        Check(
            "LooseFootedSpritsailMkCBakedAsset",
            "9AB17E09ED7D9E60DA3420C0F3BFC08726C9C7763C3F34CA6DBB4060FB4C30EE",
            Spritsail("C").Create()
        );
        Check(
            "LooseFootedSpritsailMkDBakedAsset",
            "47C4F3EE467A64278F08D895ECAB17ED8142BF906BF398922800920A0B9BBB8E",
            Spritsail("D").Create()
        );
        Check(
            "LooseFootedSpritsailStruckBakedAsset",
            "C3DDEFEAE67DFA4D08C0279182A55B39B38067D09B17B03FCC52B29F171F6A7E",
            Shared(typeof(LooseFootedSpritsailStruck), Spritsail("A").Create().Struck)
        );
        Check(
            "TopsailGaffMkABakedAsset",
            "9344B72A50FE686B5D52A665EA659B8239C85F07C74F486DE583F7BBC45C56DF",
            Gaff("A").Create()
        );
        Check(
            "TopsailGaffMkARBakedAsset",
            "3698FE34DC96E30663FAABADB283F2C3DF4CB30AA5506B05E00D497EABC47BF3",
            Gaff("AR").Create()
        );
        Check(
            "TopsailGaffMkBBakedAsset",
            "BE25E468BF66B03D1C9B1291202489639BE7C8230E16C645D81198CFA737355D",
            Gaff("B").Create()
        );
        Check(
            "TopsailGaffMkBRBakedAsset",
            "33B254A24419988A6E28BEB3D28C9454CE944AC7A234C5087CACA5D92DE5036F",
            Gaff("BR").Create()
        );
        Check(
            "TopsailGaffMkCBakedAsset",
            "6FD44C1A340285477027784695EFA37499C5CA57331DD0ACBA730CD10F083E69",
            Gaff("C").Create()
        );
        Check(
            "TopsailGaffMkCRBakedAsset",
            "F2A89BC7E83CAD09E8E5D86A626D41ACBB65D02EB17E950C125812C656E72CAD",
            Gaff("CR").Create()
        );
        Check(
            "TopsailGaffMkDBakedAsset",
            "A03C7576824CE40DCDE02F7AA35208516AA7063A27531170079815CDA297E9FC",
            Gaff("D").Create()
        );
        Check(
            "TopsailGaffMkDRBakedAsset",
            "A01F4855203FA61D6FB404B82E7CB53EF8CF24DDB860A344025B22A2F920160D",
            Gaff("DR").Create()
        );
        Check(
            "TopsailGaffStruckBakedAsset",
            "C354323ECECBB19A08A74646C7AD5483954EDF1CDFB419CC8097823F8A2B5E65",
            Shared(typeof(TopsailGaffStruck), Gaff("A").Create().Struck)
        );
        Console.WriteLine("PASS: 19 decoded assets match the reference fingerprints.");
    }
}
