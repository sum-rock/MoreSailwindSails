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
            "A13B8B85318E57E1246A0515753F8CDBF1A7ABE7D526C2BAB12CE82C82599294",
            Spritsail("A").Create()
        );
        Check(
            "LooseFootedSpritsailMkBBakedAsset",
            "68F1790310A9DF83360DB5F3FDC0FF28415C2473610628DC341C8C7B803DE0F2",
            Spritsail("B").Create()
        );
        Check(
            "LooseFootedSpritsailMkCBakedAsset",
            "0DF0F5CF8DE0A4719A3D980944DF1D4BDB77B3086567A68FAE69D134506A6002",
            Spritsail("C").Create()
        );
        Check(
            "LooseFootedSpritsailMkDBakedAsset",
            "C47269DD2FE576FB6136CA647E7E5ECAD7B3AFAF6F9ECC02C77D371D5F76510E",
            Spritsail("D").Create()
        );
        Check(
            "LooseFootedSpritsailStruckBakedAsset",
            "C3DDEFEAE67DFA4D08C0279182A55B39B38067D09B17B03FCC52B29F171F6A7E",
            Shared(typeof(LooseFootedSpritsailStruck), Spritsail("A").Create().Struck)
        );
        Check(
            "TopsailGaffMkABakedAsset",
            "C8C05762DA404A084E4A331CCC0861BCD73254A59C3F258BBBB6B39BA5E6B66F",
            Gaff("A").Create()
        );
        Check(
            "TopsailGaffMkARBakedAsset",
            "1C3CE35E1735B16D5B2D5D72E5795E02527959837B02C2A871FF706FFA6EDD5E",
            Gaff("AR").Create()
        );
        Check(
            "TopsailGaffMkBBakedAsset",
            "B72433E325F8E1621604490ED057589A49C0F3D2E4CB21648BF4CD24EDA97093",
            Gaff("B").Create()
        );
        Check(
            "TopsailGaffMkBRBakedAsset",
            "55D7435FDEC52210D6F72036687CC23AC4B4C6BE24BE04191D251E956E8C2CF1",
            Gaff("BR").Create()
        );
        Check(
            "TopsailGaffMkCBakedAsset",
            "C56F958BED617F9E8C6D727CB32DDA1B1A073DE47BEDD41A8E11AA4C012AFE33",
            Gaff("C").Create()
        );
        Check(
            "TopsailGaffMkCRBakedAsset",
            "A6A1F301FD7EAEC3CDFA945AF5B10B29DAB3988706404C94E1110DCEED46D084",
            Gaff("CR").Create()
        );
        Check(
            "TopsailGaffMkDBakedAsset",
            "BD5BC8A6DC6BE4D4370D20405B052A25A14805778A1A2CFEA60B7E7AEEDDBA89",
            Gaff("D").Create()
        );
        Check(
            "TopsailGaffMkDRBakedAsset",
            "E6C3AF87FAC665D738D37EE7717DED131598D3E1C406F8252B039F7980D667A0",
            Gaff("DR").Create()
        );
        Check(
            "TopsailGaffStruckBakedAsset",
            "DB538E4959E218BCD6309F7E21C910B41295D9D5C8454789C291229586F865E8",
            Shared(typeof(TopsailGaffStruck), Gaff("A").Create().Struck)
        );
        Console.WriteLine("PASS: 19 decoded assets match the reference fingerprints.");
    }
}
