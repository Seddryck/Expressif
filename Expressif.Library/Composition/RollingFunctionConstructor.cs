using Expressif.Bindings;
using Expressif.Library.Array.Aggregation;

namespace Expressif.Library.Composition;

internal sealed class RollingFunctionConstructor : IFunctionConstructor<Rolling>
{
    public IFunction Construct(Bindings.Function function, IContext context, IFunctionConstructionContext constructionContext)
    {
        var parameters = ParameterArgumentBinder.Bind(typeof(Rolling), function.Arguments).Parameters;
        var size = (Func<int>)constructionContext.CreateParameter(parameters[0], typeof(int), context);
        return new Rolling(size, constructionContext.CreateAccumulatorProvider(parameters[1], context));
    }
}
