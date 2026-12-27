using System.Reflection;
using Expressif.Types;

namespace Expressif.Testing.Values.Types;

public class TypeDocumentationTest
{
    [Test]
    public void TypeRegistry_WithoutXmlDocumentation_StillResolvesNumericTypes()
    {
        // Load the vocabulary without a location so no adjacent documentation file is available.
        var library = Assembly.Load(File.ReadAllBytes(typeof(ExpressifTypeRegistry).Assembly.Location));
        var registry = new TypeRegistry(library);

        Assert.That(registry.Resolve("numeric").Summary, Is.Empty);
        Assert.That(registry.ResolveRuntimeType("numeric"), Is.EqualTo(typeof(decimal)));
    }
}
