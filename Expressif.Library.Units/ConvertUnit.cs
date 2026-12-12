using Expressif.Functions;
using Expressif.Library.Numeric;
using Fhir.Metrics;

namespace Expressif.Library.Units;

/// <summary>Converts a numeric value between two UCUM units.</summary>
[Function(prefix: "")]
[Scope("units")]
public sealed class ConvertUnit : BaseNumericFunction
{
    private const string Ucum = "http://unitsofmeasure.org";
    private readonly Func<string?> from;
    private readonly Func<string?> to;

    /// <summary>Converts a numeric value between two UCUM units.</summary>
    /// <param name="from">The UCUM code for the unit of the numeric pipeline input.</param>
    /// <param name="to">The UCUM code for the unit of the converted result.</param>
    public ConvertUnit(Func<string?> from, Func<string?> to)
        => (this.from, this.to) = (from, to);

    protected override decimal? EvaluateNumeric(decimal numeric)
    {
        var source = from.Invoke();
        var target = to.Invoke();
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(target))
            return null;

        IMetricService service = FhirMetricService.Instance.Value;
        try
        {
            return service.TryConvertTo((numeric, source, Ucum), target, out var converted)
                ? converted.Value.value
                : null;
        }
        catch (OverflowException)
        {
            return null;
        }
    }
}
