using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

if (!Directory.Exists("Assets/_Game"))
{
    Console.Error.WriteLine("Run the documentation check from the Space Girl project root.");
    return 2;
}

var options = new CSharpParseOptions(documentationMode: DocumentationMode.Diagnose);
int total = 0, missing = 0;
foreach (string path in Directory.EnumerateFiles("Assets", "*.cs", SearchOption.AllDirectories).OrderBy(p => p))
{
    var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(path), options);
    foreach (var node in tree.GetRoot().DescendantNodes())
    {
        if (node is not (BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax)) continue;
        total++;
        if (node.GetLeadingTrivia().Select(t => t.GetStructure())
            .OfType<DocumentationCommentTriviaSyntax>().Any(HasMethodDocs)) continue;

        Console.Error.WriteLine($"{path}({node.GetLocation().GetLineSpan().StartLinePosition.Line + 1}) requires XML method documentation.");
        missing++;
    }
}

Console.WriteLine($"{total - missing}/{total} methods and constructors documented.");
return missing == 0 ? 0 : 1;

/// <summary>Accepts a nonempty XML summary or inherited documentation on a method declaration.</summary>
static bool HasMethodDocs(DocumentationCommentTriviaSyntax comment)
{
    if (comment.ContainsDiagnostics) return false;
    return comment.Content.Any(element =>
        element is XmlEmptyElementSyntax tag && tag.Name.LocalName.ValueText == "inheritdoc" ||
        element is XmlElementSyntax summary && summary.StartTag.Name.LocalName.ValueText == "summary" &&
        summary.Content.Any(content => content is not XmlTextSyntax text ||
            text.TextTokens.Any(token => !string.IsNullOrWhiteSpace(token.ValueText))));
}
