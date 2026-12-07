[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(OptionsArgumentCodeFixProvider))]
[Shared]
public class OptionsArgumentCodeFixProvider : CodeFixProvider
{
    const string title = "Use named arguments instead of options object";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [DiagnosticDescriptors.VPW001.Id];

    public override FixAllProvider GetFixAllProvider() =>
        WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        if (root == null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var argument = root
            .FindNode(diagnostic.Location.SourceSpan)
            .FirstAncestorOrSelf<ArgumentSyntax>();
        if (argument?.Parent?.Parent is not InvocationExpressionSyntax invocation)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: title,
                createChangedDocument: cancel => UseNamedArguments(context.Document, invocation, cancel),
                equivalenceKey: title),
            diagnostic);
    }

    static async Task<Document> UseNamedArguments(
        Document document,
        InvocationExpressionSyntax invocation,
        Cancel cancel)
    {
        var root = await document.GetSyntaxRootAsync(cancel);
        var model = await document.GetSemanticModelAsync(cancel);
        if (root == null || model == null)
        {
            return document;
        }

        var types = OptionsTypes.Find(model.Compilation);
        if (types == null)
        {
            return document;
        }

        var rewrite = OptionsRewriter.TryRewrite(invocation, model, types, cancel);
        if (rewrite == null)
        {
            return document;
        }

        return document.WithSyntaxRoot(root.ReplaceNode(invocation, rewrite.Invocation));
    }
}
