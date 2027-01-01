#nullable enable
using System.Linq;
using SentinelPath.Core.Security;

namespace SentinelPath.Core;

internal sealed class TestProfileKeys : IProfileKeys
{
    private byte[]? _value;
    public byte[]? Read() => _value?.ToArray();
    public void Create(byte[] value) => _value = value.ToArray();
}
