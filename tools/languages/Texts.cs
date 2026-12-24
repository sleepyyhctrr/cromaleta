#:package Microsoft.CodeAnalysis.CSharp@4.14.0
#:property PublishAot=false
// Lists every English text of the app, one on each line, as the files of src/Studio.App/Languages need them.
//
//     dotnet run tools/languages/Texts.cs -- src/Studio.App src/Studio.Art tools/languages/texts.txt
//
// It reads the code: the English one of L(), Tr() and F(), the lists that go to Labels(), and the texts that the Chinese file translates.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

var found = new SortedSet<string>(StringComparer.Ordinal);
void Add(ExpressionSyntax? e)
{
    switch (e)
    {
        case LiteralExpressionSyntax { Token.Value: string text }: Keep(text); break;
        case InterpolatedStringExpressionSyntax whole:
            int n = 0;
            Keep(string.Concat(whole.Contents.Select(c => c is InterpolatedStringTextSyntax t ? t.TextToken.ValueText.Replace("{", "{{").Replace("}", "}}") : "{" + n++ + "}")));
            break;
        case ConditionalExpressionSyntax either: Add(either.WhenTrue); Add(either.WhenFalse); break;
        case ParenthesizedExpressionSyntax inside: Add(inside.Expression); break;
        case CollectionExpressionSyntax list: foreach (var x in list.Elements.OfType<ExpressionElementSyntax>()) Add(x.Expression); break;
        case SwitchExpressionSyntax several: foreach (var arm in several.Arms) Add(arm.Expression); break;
        case BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression } sum when Joined(sum) is { } joined: Keep(joined); break;
        case ImplicitArrayCreationExpressionSyntax array: foreach (var x in array.Initializer.Expressions) Add(x); break;
    }
}
static string? Joined(ExpressionSyntax e) => e switch
{
    LiteralExpressionSyntax { Token.Value: string t } => t,
    BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression } s when Joined(s.Left) is { } a && Joined(s.Right) is { } b => a + b,
    _ => null
};
void Keep(string text) { if (text.Any(char.IsLetter) && text.Trim().Length > 0) found.Add(text.Replace("\n", "\\n")); }

foreach (var file in args[..^1].SelectMany(d => Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories)).Where(f => !f.Replace('\\', '/').Contains("/obj/") && !f.Replace('\\', '/').Contains("/bin/")))
{
    var root = CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetRoot();
    foreach (var call in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
    {
        string name = call.Expression switch { IdentifierNameSyntax i => i.Identifier.Text, MemberAccessExpressionSyntax m => m.Name.Identifier.Text, _ => "" };
        var given = call.ArgumentList.Arguments;
        if (name is "L" or "Tr" or "Labels" && given.Count >= 2) Add(given[1].Expression);
        else if (name is "F" && given.Count >= 4) Add(given[2].Expression);
        else if (name is "Text" && call.Expression is MemberAccessExpressionSyntax && given.Count == 1) Add(given[0].Expression);
    }
    // new("es", "en", "zh") and the lists of names.
    if (Path.GetFileName(file) == "Localization.cs")
    {
        foreach (var made in root.DescendantNodes().OfType<BaseObjectCreationExpressionSyntax>()) if (made.ArgumentList?.Arguments is { Count: 3 } three) Add(three[1].Expression);
        foreach (var list in root.DescendantNodes().OfType<VariableDeclaratorSyntax>().Where(v => v.Identifier.Text is "Textures" or "Shapes")) Add(list.Initializer?.Value);
    }
    if (Path.GetFileName(file) == "Chinese.cs")
        foreach (var key in root.DescendantNodes().OfType<ImplicitElementAccessSyntax>()) Add(key.ArgumentList.Arguments[0].Expression);
}
File.WriteAllText(args[^1], string.Join('\n', found) + "\n");
Console.WriteLine($"{found.Count} texts");
