// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Text;
using Cratis.Fundamentals.TypeDiscovery.Generator.Specs;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Cratis.Fundamentals.TypeDiscovery.Generator.for_TypeDiscoverySourceGenerator;

public class when_excluding_obsolete_referenced_types : Specification
{
    static readonly string[] _obsoleteReferences =
    [
        "global::Dependency.ILegacy",
        "global::Package.IAdapter",
        "global::Package.Retired"
    ];

    CSharpCompilation _compilation;
    SyntaxTree _unset;
    SyntaxTree _disabled;
    SyntaxNode _enabled;

    void Establish()
    {
        const string dependencySource = "namespace Dependency; [System.Obsolete] public interface ILegacy { } public interface ICurrent { }";
        const string packageSource = "namespace Package; public interface IRetired { } [System.Obsolete] public class Retired : IRetired { } " +
            "[System.Obsolete] public interface IAdapter { } public class Adapter : IAdapter { } " +
            "public interface IActive { } public class Active : IActive { }";
        var empty = CompatibilityInputs.Create(CompatibilityScenario.Empty);
        var dependency = CompatibilityInputs.Reference(empty, "Dependency", dependencySource);
        var package = CompatibilityInputs.Reference(empty, "Cratis.Package", packageSource);
        _compilation = empty.AddReferences(dependency, package).AddSyntaxTrees(CSharpSyntaxTree.ParseText(
            "namespace App; [System.Obsolete] public interface IOwn { } " +
            "[System.Obsolete] public class Own : IOwn, Dependency.ILegacy, Dependency.ICurrent, Package.IAdapter { }"));
    }

    void Because()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var driver = CSharpGeneratorDriver.Create(new TypeDiscoverySourceGenerator()).RunGenerators(_compilation, cancellationToken);
        _unset = GetSource(driver);
        driver = driver.WithUpdatedAnalyzerConfigOptions(new BuildOptionsProvider("false")).RunGenerators(_compilation, cancellationToken);
        _disabled = GetSource(driver);
        driver = driver.WithUpdatedAnalyzerConfigOptions(new BuildOptionsProvider("true")).RunGenerators(_compilation, cancellationToken);
        _enabled = GetSource(driver).GetRoot(cancellationToken);
    }

    [Fact] void should_generate_identical_bytes_when_unset_or_disabled() =>
        SourceBytes(_unset).ShouldEqual(SourceBytes(_disabled));

    [Fact] void should_reference_obsolete_types_by_default() =>
        TypesReferencedBy(_unset.GetRoot(TestContext.Current.CancellationToken)).Intersect(_obsoleteReferences).Order(StringComparer.Ordinal).ShouldEqual(_obsoleteReferences);

    [Fact] void should_omit_obsolete_external_types_from_all_generated_type_references_when_enabled() =>
        TypesReferencedBy(_enabled).Intersect(_obsoleteReferences).ShouldBeEmpty();

    [Fact] void should_list_the_projects_own_obsolete_types_when_enabled() =>
        TypesReferencedBy(Property("DefinedTypes")).ShouldEqual(["global::App.IOwn", "global::App.Own"]);

    [Fact] void should_keep_current_external_and_obsolete_local_contracts_when_enabled() =>
        TypesReferencedBy(Property("ContractsAndImplementors")).ShouldEqual(["global::App.IOwn", "global::App.Own", "global::Dependency.ICurrent", "global::App.Own"]);

    [Fact] void should_keep_conventions_for_non_obsolete_package_types_and_obsolete_local_types_when_enabled() =>
        TypesReferencedBy(Property("ConventionServiceBindings")).ShouldEqual(["global::App.IOwn", "global::App.Own", "global::Package.IActive", "global::Package.Active"]);

    static SyntaxTree GetSource(GeneratorDriver driver)
    {
        var result = driver.GetRunResult();
        result.Diagnostics.ShouldBeEmpty();
        return result.GeneratedTrees.Single();
    }

    static byte[] SourceBytes(SyntaxTree tree) => Encoding.UTF8.GetBytes(tree.GetText(TestContext.Current.CancellationToken).ToString());

    static IEnumerable<string> TypesReferencedBy(SyntaxNode node) =>
        node.DescendantNodes().OfType<TypeOfExpressionSyntax>().Select(static expression => expression.Type.ToString());

    PropertyDeclarationSyntax Property(string name) =>
        _enabled.DescendantNodes().OfType<PropertyDeclarationSyntax>().Single(property => property.Identifier.ValueText == name);

    sealed class BuildOptionsProvider(string value) : AnalyzerConfigOptionsProvider
    {
        static readonly AnalyzerConfigOptions _empty = new BuildOptions(null);

        public override AnalyzerConfigOptions GlobalOptions { get; } = new BuildOptions(value);

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => _empty;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => _empty;
    }

    sealed class BuildOptions(string? setting) : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
        {
            value = key == "build_property.CratisTypeDiscoveryExcludeObsolete" ? setting : null;
            return value is not null;
        }
    }
}
