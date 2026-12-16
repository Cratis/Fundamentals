// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Fundamentals.TypeDiscovery.Generator.Specs;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Cratis.Fundamentals.TypeDiscovery.Generator.for_TypeDiscoverySourceGenerator.when_convention_candidates_are_ambiguous;

public class and_generating : Specification
{
    CSharpCompilation _compilation;
    GeneratorDriverRunResult _result;
    string _generatedSource;
    Diagnostic _diagnostic;

    void Establish() =>
        _compilation = CompilationFactory.CreateCompilation(
            "namespace App {\n" +
            "public interface IFoo { }\n" +
            "public class Foo : IFoo { }\n" +
            "public class AnotherFoo : IFoo { }\n" +
            "}");

    void Because()
    {
        _result = CSharpGeneratorDriver.Create(new TypeDiscoverySourceGenerator()).RunGenerators(_compilation).GetRunResult();
        _generatedSource = _result.GeneratedTrees.Single().GetText().ToString();
        _diagnostic = _result.Diagnostics.Single();
    }

    [Fact] void should_report_info_diagnostic_naming_service_and_candidates() =>
        (_diagnostic.Id, _diagnostic.Severity, _diagnostic.GetMessage().Contains("global::App.IFoo") || _diagnostic.GetMessage().Contains("IFoo"), _diagnostic.GetMessage().Contains("AnotherFoo") && _diagnostic.GetMessage().Contains("Foo"))
            .ShouldEqual(("CRTTD001", DiagnosticSeverity.Info, true, true));
    [Fact] void should_not_emit_a_binding_for_the_service() => _generatedSource.ShouldNotContain("ConventionServiceBinding(typeof(global::App.IFoo)");
}
