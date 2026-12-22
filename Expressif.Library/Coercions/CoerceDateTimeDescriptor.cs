using Expressif.Library.Special;
using Expressif.Values;

namespace Expressif.Library.Coercions;

internal sealed class CoerceDateTimeDescriptor : CoercionDescriptor
{
    public CoerceDateTimeDescriptor()
        : base(
            "coerce-datetime",
            typeof(DateTime?),
            [typeof(DateTime), typeof(DateTimeOffset), typeof(DateOnly), typeof(YearMonth), typeof(string)],
            _ => typeof(CoerceDateTime),
            _ => new CoerceDateTime()) { }

    public override bool SupportsImplicit(Type sourceType, Type targetType)
        => sourceType != typeof(DateTimeOffset) && base.SupportsImplicit(sourceType, targetType);
}
