using Expressif.Library.Special;

namespace Expressif.Library.Coercions;

internal sealed class CoerceDateTimeOffsetDescriptor : CoercionDescriptor
{
    public CoerceDateTimeOffsetDescriptor()
        : base("coerce-datetimeoffset", typeof(DateTimeOffset?),
            [typeof(DateTimeOffset), typeof(string)], _ => typeof(CoerceDateTimeOffset), _ => new CoerceDateTimeOffset()) { }

    public override bool SupportsImplicit(Type sourceType, Type targetType)
        => sourceType == typeof(DateTimeOffset) && base.SupportsImplicit(sourceType, targetType);
}
