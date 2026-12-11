using System.Security.Cryptography;
using System.Text;

namespace Shopping.Domain.Common;

/// <summary>Name-based UUID (RFC 4122, version 5): the same namespace and name always give the same Guid.</summary>
public static class UuidV5
{
    public static Guid Create(Guid namespaceId, string name)
    {
        // RFC 4122 hashes the namespace in network byte order, while .NET stores Guid groups little-endian.
        var namespaceBytes = namespaceId.ToByteArray();
        SwapByteOrder(namespaceBytes);

        var hash = SHA1.HashData([.. namespaceBytes, .. Encoding.UTF8.GetBytes(name)]);
        var bytes = hash[..16];

        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x50); // version 5
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80); // RFC 4122 variant

        SwapByteOrder(bytes);
        return new Guid(bytes);
    }

    private static void SwapByteOrder(byte[] guid)
    {
        Array.Reverse(guid, 0, 4);
        Array.Reverse(guid, 4, 2);
        Array.Reverse(guid, 6, 2);
    }
}
