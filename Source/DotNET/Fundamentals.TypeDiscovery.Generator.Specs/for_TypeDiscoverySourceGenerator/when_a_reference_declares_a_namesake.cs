// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Fundamentals.TypeDiscovery.Generator.Specs;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Cratis.Fundamentals.TypeDiscovery.Generator.for_TypeDiscoverySourceGenerator;

public class when_a_reference_declares_a_namesake : Specification
{
    CSharpCompilation _dependency;
    CSharpCompilation _application;
    AssemblyIdentity[] _namesakeDeclaringAssemblies;
    Diagnostic[] _nameConflicts;

    void Establish()
    {
        _dependency = CompilationFactory.CreateCompilation(
            "namespace Shared { public class Base; } namespace Feature { public class Derived : Shared.Base; }")
            .WithAssemblyName("Cratis.DiscoveryDependency");

        using var image = new MemoryStream();
        var emitted = _dependency.Emit(image);
        Assert.True(emitted.Success, string.Join(Environment.NewLine, emitted.Diagnostics));

        var application = CompilationFactory.CreateCompilation("namespace Feature; public class Derived : Shared.Base;");
        _application = application.WithAssemblyName("DiscoveryApplication")
            .AddReferences(MetadataReference.CreateFromImage(image.ToArray()))
            .WithOptions(application.Options.WithGeneralDiagnosticOption(ReportDiagnostic.Error));
    }

    void Because()
    {
        var dependencyProvider = GenerateProvider(_dependency);
        var applicationProvider = GenerateProvider(_application);
        _namesakeDeclaringAssemblies = [.. GetDiscoveredNamesakes(dependencyProvider), .. GetDiscoveredNamesakes(applicationProvider)];
        _nameConflicts = [.. applicationProvider.GetDiagnostics().Where(diagnostic => diagnostic.Id == "CS0433" || diagnostic.Id == "CS0436")];
    }

    [Fact]
    void should_discover_each_namesake_in_its_declaring_provider() =>
        Assert.Equal<AssemblyIdentity>([_dependency.Assembly.Identity, _application.Assembly.Identity], _namesakeDeclaringAssemblies);

    [Fact] void should_not_report_conflicts_from_generated_code() => _nameConflicts.ShouldBeEmpty();

    static Compilation GenerateProvider(CSharpCompilation compilation)
    {
        CSharpGeneratorDriver.Create(new TypeDiscoverySourceGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var withGenerated, out _);
        return withGenerated;
    }

    static IEnumerable<AssemblyIdentity> GetDiscoveredNamesakes(Compilation withGenerated)
    {
        var generated = withGenerated.SyntaxTrees.Last();
        var model = withGenerated.GetSemanticModel(generated);
        return generated.GetRoot().DescendantNodes().OfType<PropertyDeclarationSyntax>()
            .Single(property => property.Identifier.ValueText == "DefinedTypes")
            .DescendantNodes().OfType<TypeOfExpressionSyntax>()
            .Select(expression => model.GetTypeInfo(expression.Type).Type)
            .Where(type => type?.ToDisplayString() == "Feature.Derived")
            .Select(type => type!.ContainingAssembly.Identity);
    }
}
