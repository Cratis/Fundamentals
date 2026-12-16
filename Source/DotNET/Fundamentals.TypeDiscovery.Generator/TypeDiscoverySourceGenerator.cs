// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Cratis.Fundamentals.TypeDiscovery.Generator;

/// <summary>
/// Source generator that emits compile-time type discovery metadata for the current assembly.
/// </summary>
[Generator]
public sealed class TypeDiscoverySourceGenerator : IIncrementalGenerator
{
    /// <summary>
    /// Diagnostic reported when convention candidates are omitted because more than one implementation competes.
    /// </summary>
    internal static readonly DiagnosticDescriptor AmbiguousConventionDescriptor = new(
        "CRTTD001",
        "Convention binding omitted as ambiguous",
        "No convention binding was generated for '{0}' because several implementations compete: {1}",
        "Cratis.TypeDiscovery",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var references = context.MetadataReferencesProvider.WithComparer(new MetadataReferenceComparer());
        var metadata = references.Select(static (reference, cancellationToken) => ReferenceMetadata.Create(reference, cancellationToken))
            .WithTrackingName("ReferenceMetadata");
        var referenceTypes = metadata.Collect()
            .SelectMany(static (headers, _) => ReferenceInput.CreateAll(headers))
            .Select(static (input, cancellationToken) => ReferenceDiscovery.Create(input.Metadata, input.References, cancellationToken))
            .WithTrackingName("ReferenceDiscovery");
        var currentTypes = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax,
                static (syntaxContext, cancellationToken) => DiscoverCurrentType(syntaxContext, cancellationToken))
            .Where(static type => type is not null)
            .WithTrackingName("CurrentAssemblyDiscovery");
        var excludeObsolete = context.AnalyzerConfigOptionsProvider.Select(static (options, _) =>
            options.GlobalOptions.TryGetValue("build_property.CratisTypeDiscoveryExcludeObsolete", out var value) &&
            bool.TryParse(value, out var enabled) && enabled);
        var source = currentTypes.Collect().Combine(referenceTypes.Collect()).Combine(excludeObsolete)
            .Select(static (input, _) =>
            {
                var ((current, referenced), exclude) = input;
                return DiscoveryOutput.BuildWithAmbiguities(current.Select(static type => type!), referenced, exclude);
            })
            .WithTrackingName("TypeDiscoverySource");
        context.RegisterSourceOutput(source, static (productionContext, result) =>
        {
            productionContext.AddSource("GeneratedTypeDiscoveryProvider.g.cs", result.Source);
            foreach (var ambiguity in result.Ambiguities)
            {
                productionContext.ReportDiagnostic(Diagnostic.Create(AmbiguousConventionDescriptor, Location.None, ambiguity.Service, string.Join(", ", ambiguity.Implementations)));
            }
        });
    }

    static DiscoveredType? DiscoverCurrentType(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        if (context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken) is not INamedTypeSymbol symbol)
        {
            return null;
        }

        if (!symbol.CanBeReferencedFromGeneratedCode() || symbol.IsFromSourceGenerator())
        {
            return null;
        }

        var entryPoint = context.SemanticModel.Compilation.GetEntryPoint(cancellationToken)?.ContainingType;
        if (SymbolEqualityComparer.Default.Equals(symbol, entryPoint))
        {
            return null;
        }

        // Partial declarations contribute exactly once, including when another part is generated.
        var declaration = symbol.DeclaringSyntaxReferences[0];
        if (declaration.SyntaxTree != context.Node.SyntaxTree || declaration.Span != context.Node.Span)
        {
            return null;
        }

        return new DiscoveredType(symbol, context.SemanticModel.Compilation.Assembly);
    }
}
