using System.Globalization;
using Expressif.Bindings;
using Expressif.Library.Temporal;
using Expressif.Values.Casters;

namespace Expressif.Library.Composition;

internal sealed class SetTimeFunctionConstructor : IFunctionConstructor<SetTime>
{
    public IFunction Construct(Bindings.Function function, IContext context, IFunctionConstructionContext constructionContext)
    {
        var parameter = ParameterArgumentBinder.Bind(typeof(SetTime), function.Arguments).Parameters[0];
        var instant = (Func<object?>)constructionContext.CreateParameter(parameter, typeof(object), context);
        return new SetTime(() => instant.Invoke() switch
        {
            TimeOnly time => time.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            var value => new Caster().Cast<string>(value)!,
        });
    }
}
