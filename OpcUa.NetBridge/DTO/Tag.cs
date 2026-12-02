using Opc.Ua;

namespace OpcUa.NetBridge.DTO;


/// <summary>
/// Representation in class of a the tag of OPC UA Server
/// </summary>
public class Tag
{
    /// <summary>
    /// Initializes a new, empty instance of the <see cref="Tag"/> class.
    /// </summary>
    public Tag() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="Tag"/> class from an OPC UA <see cref="DataValue"/>.
    /// </summary>
    /// <param name="address">The node address or full NodeId string.</param>
    /// <param name="dv">The <see cref="DataValue"/> returned by the OPC UA server.</param>
    /// <param name="name">An optional display name for the tag; if omitted, the name is extracted from <paramref name="address"/>.</param>
    internal Tag(string address, DataValue dv, string? name = null)
    {
        Address = address;
        Name = !string.IsNullOrWhiteSpace(name) ? name : Tag.ExtractNameFromAddress(Address);
        Value = UnwrapVariant(dv.WrappedValue);
        Timestamp = !dv.SourceTimestamp.IsNull
            ? (DateTime)dv.SourceTimestamp
            : (!dv.ServerTimestamp.IsNull ? (DateTime)dv.ServerTimestamp : null);
        Code = dv.StatusCode;
    }

    private string? _name;

    /// <summary>
    /// Name of the tag
    /// </summary>
    public string Name
    {
        get => !string.IsNullOrEmpty(_name) ? _name : Tag.ExtractNameFromAddress(Address);
        set => _name = value;
    }

    /// <summary>
    /// Address of the tag
    /// </summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>
    /// Timestamp of the tag (source or server timestamp)
    /// </summary>
    public DateTime? Timestamp { get; set; }

    /// <summary>
    /// Value of the tag
    /// </summary>
    public object? Value { get; set; }

    /// <summary>
    /// Status code of the tag
    /// </summary>
    public StatusCode Code { get; set; }

    /// <summary>
    /// Quality of the tag
    /// </summary>
    public bool Quality => StatusCode.IsGood(Code);

    internal static object? UnwrapVariant(Variant variant)
    {
        if (variant.IsNull)
            return null;

        object? raw = variant.AsBoxedObject();
        if (raw is not null && raw.GetType() is { IsGenericType: true } t && t.GetGenericTypeDefinition() == typeof(ArrayOf<>))
        {
            return t.GetMethod("ToArray", Type.EmptyTypes)?.Invoke(raw, null);
        }

        return raw;
    }

    internal Variant ToVariant() => ToVariant(Value);

    internal static Variant ToVariant(object? value) => value switch
    {
        null => Variant.Null,
        bool v => Variant.From(v),
        sbyte v => Variant.From(v),
        byte v => Variant.From(v),
        short v => Variant.From(v),
        ushort v => Variant.From(v),
        int v => Variant.From(v),
        uint v => Variant.From(v),
        long v => Variant.From(v),
        ulong v => Variant.From(v),
        float v => Variant.From(v),
        double v => Variant.From(v),
        string v => Variant.From(v),
        DateTime v => Variant.From(v),
        DateTimeUtc v => Variant.From(v),
        Guid v => Variant.From((Uuid)v),
        byte[] v => Variant.From(v.ToByteString()),
        NodeId v => Variant.From(v),
        bool[] v => Variant.From(v.ToArrayOf()),
        short[] v => Variant.From(v.ToArrayOf()),
        ushort[] v => Variant.From(v.ToArrayOf()),
        int[] v => Variant.From(v.ToArrayOf()),
        uint[] v => Variant.From(v.ToArrayOf()),
        long[] v => Variant.From(v.ToArrayOf()),
        ulong[] v => Variant.From(v.ToArrayOf()),
        float[] v => Variant.From(v.ToArrayOf()),
        double[] v => Variant.From(v.ToArrayOf()),
        string[] v => Variant.From(v.ToArrayOf()),
        _ => throw new NotSupportedException($"Unsupported tag value type '{value.GetType().FullName}'.")
    };

    internal static string ExtractNameFromAddress(string? address)
    {
        if (string.IsNullOrEmpty(address))
            return string.Empty;

        int dotIndex = address.LastIndexOf('.');
        if (dotIndex >= 0 && dotIndex < address.Length - 1)
            return address[(dotIndex + 1)..].Trim('"');

        // Handle raw NodeIds without dots (e.g., "ns=3;s=Status" -> "Status", "ns=2;i=1001" -> "1001")
        int equalsIndex = address.LastIndexOf('=');
        if (equalsIndex >= 0 && equalsIndex < address.Length - 1)
            return address[(equalsIndex + 1)..].Trim('"');

        return address.Trim('"');
    }
}
