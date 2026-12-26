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

var player = new CSharpParseOptions(documentationMode: DocumentationMode.Diagnose);
var profiles = new[]
{
    player, player.WithPreprocessorSymbols("UNITY_EDITOR"),
    player.WithPreprocessorSymbols("UNITY_STANDALONE", "UNITY_STANDALONE_OSX", "DEBUG"),
    player.WithPreprocessorSymbols("UNITY_IOS"), player.WithPreprocessorSymbols("UNITY_ANDROID"),
    player.WithPreprocessorSymbols("UNITY_EDITOR", "UNITY_EDITOR_OSX", "UNITY_STANDALONE"),
    player.WithPreprocessorSymbols("UNITY_EDITOR", "UNITY_IOS"),
    player.WithPreprocessorSymbols("UNITY_EDITOR", "UNITY_ANDROID")
};
int total = 0, missing = 0;
foreach (string path in Directory.EnumerateFiles("Assets", "*.cs", SearchOption.AllDirectories).OrderBy(p => p))
{
    if (path.StartsWith(Path.Combine("Assets", "Plugins", "Easy Save 3") + Path.DirectorySeparatorChar, StringComparison.Ordinal)) continue;
    string source = File.ReadAllText(path);
    var methods = profiles.SelectMany(profile => CSharpSyntaxTree.ParseText(source, profile)
        .GetRoot().DescendantNodes().Where(node => node is BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax))
        .DistinctBy(node => node.SpanStart);
    foreach (var node in methods)
    {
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
        summary.DescendantNodes().Any(HasContent));
}

/// <summary>Ignores empty markup and comments, including inside nested paragraphs.</summary>
static bool HasContent(SyntaxNode node)
{
    return node switch
    {
        XmlTextSyntax text => text.TextTokens.Any(token => !string.IsNullOrWhiteSpace(token.ValueText)),
        XmlCDataSectionSyntax data => data.TextTokens.Any(token => !string.IsNullOrWhiteSpace(token.ValueText)),
        XmlEmptyElementSyntax tag when tag.Name.LocalName.ValueText is "see" or "paramref" or "typeparamref" =>
            tag.Attributes.Any(a => a.Name.LocalName.ValueText is "cref" or "langword" or "name" or "href" &&
                a.DescendantTokens().Any(t => t.SpanStart > a.StartQuoteToken.SpanStart &&
                    t.SpanStart < a.EndQuoteToken.SpanStart && !string.IsNullOrWhiteSpace(t.ValueText))),
        _ => false
    };
}
