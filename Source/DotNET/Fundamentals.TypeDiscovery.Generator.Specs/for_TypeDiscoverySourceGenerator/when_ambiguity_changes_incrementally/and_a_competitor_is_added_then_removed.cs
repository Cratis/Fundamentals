// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Fundamentals.TypeDiscovery.Generator.Specs;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Cratis.Fundamentals.TypeDiscovery.Generator.for_TypeDiscoverySourceGenerator.when_ambiguity_changes_incrementally;

public class and_a_competitor_is_added_then_removed : Specification
{
    const string Base = "namespace App { public interface IFoo { } public class Foo : IFoo { } }";
    const string WithCompetitor = Base + "\nnamespace App { public class Rival : IFoo { } }";

    GeneratorDriver _driver;
    CSharpCompilation _compilation;
    GeneratorDriverRunResult _afterAdd;
    GeneratorDriverRunResult _afterRemove;
    GeneratorDriverRunResult _afterUnrelatedEdit;

    void Establish()
    {
        _compilation = CompilationFactory.CreateCompilation(Base);
        _driver = CSharpGeneratorDriver.Create(new TypeDiscoverySourceGenerator());
        _driver = _driver.RunGenerators(_compilation);
    }

    void Because()
    {
        var tree = _compilation.SyntaxTrees.Single();
        var added = _compilation.ReplaceSyntaxTree(tree, CSharpSyntaxTree.ParseText(WithCompetitor, path: tree.FilePath));
        _driver = _driver.RunGenerators(added);
        _afterAdd = _driver.GetRunResult();
        var unrelated = added.ReplaceSyntaxTree(added.SyntaxTrees.Single(), CSharpSyntaxTree.ParseText(WithCompetitor + "\nnamespace App { public class Unrelated { } }", path: tree.FilePath));
        _driver = _driver.RunGenerators(unrelated);
        _afterUnrelatedEdit = _driver.GetRunResult();
        _driver = _driver.RunGenerators(_compilation);
        _afterRemove = _driver.GetRunResult();
    }

    [Fact] void should_report_one_diagnostic_after_adding_a_competitor() => _afterAdd.Diagnostics.Select(_ => _.Id).ShouldEqual(["CRTTD001"]);
    [Fact] void should_not_duplicate_the_diagnostic_after_an_unrelated_edit() => _afterUnrelatedEdit.Diagnostics.Select(_ => _.Id).ShouldEqual(["CRTTD001"]);
    [Fact] void should_report_nothing_after_removing_the_competitor() => _afterRemove.Diagnostics.ShouldBeEmpty();
}
