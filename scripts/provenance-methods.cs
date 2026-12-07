using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

if (args.Length != 2)
{
    Console.Error.WriteLine("Supply the shipped and rebuilt .nupkg paths.");
    return 2;
}

using var shipped = ZipFile.OpenRead(args[0]);
using var rebuilt = ZipFile.OpenRead(args[1]);
foreach (var framework in new[] { "net10.0", "netstandard2.1" })
{
    var member = $"lib/{framework}/Nager.SmtpServerCore.dll";
    var shippedMethods = ReadMethodRecords(shipped, member);
    var rebuiltMethods = ReadMethodRecords(rebuilt, member);
    var equalRecords = shippedMethods.Zip(rebuiltMethods).Count(pair => pair.First == pair.Second);
    var totalBodies = shippedMethods.Count(record => record.BodyHash is not null);
    Console.WriteLine($"{framework}: {equalRecords}/{shippedMethods.Count} shipped method records matched; "
        + $"{rebuiltMethods.Count} rebuilt method records; {totalBodies} shipped records with method bodies.");
}

return 0;

static List<MethodRecord> ReadMethodRecords(ZipArchive package, string member)
{
    using var entry = (package.GetEntry(member) ?? throw new InvalidDataException(member)).Open();
    using var assembly = new MemoryStream();
    entry.CopyTo(assembly);
    assembly.Position = 0;
    using var pe = new PEReader(assembly);
    var metadata = pe.GetMetadataReader();
    var methods = new List<MethodRecord>();

    foreach (var handle in metadata.MethodDefinitions)
    {
        var method = metadata.GetMethodDefinition(handle);
        var type = metadata.GetTypeDefinition(method.GetDeclaringType());
        var name = metadata.GetString(type.Namespace) + "." + metadata.GetString(type.Name)
            + "::" + metadata.GetString(method.Name);
        var signature = Convert.ToHexString(metadata.GetBlobBytes(method.Signature));
        string? bodyHash = null;
        if (method.RelativeVirtualAddress != 0)
        {
            var body = pe.GetMethodBody(method.RelativeVirtualAddress);
            var bytes = pe.GetSectionData(method.RelativeVirtualAddress).GetContent(0, body.Size);
            bodyHash = Convert.ToHexString(SHA256.HashData(bytes.AsSpan()));
        }

        methods.Add(new MethodRecord(name, signature, bodyHash));
    }

    return methods;
}

record MethodRecord(string Name, string Signature, string? BodyHash);
