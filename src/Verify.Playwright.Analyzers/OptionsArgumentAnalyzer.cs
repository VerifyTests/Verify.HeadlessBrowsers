[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class OptionsArgumentAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DiagnosticDescriptors.VPW001];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            // The overloads ship in Verify.Playwright. Without them there is nothing to suggest.
            var types = OptionsTypes.Find(start.Compilation);
            if (types == null)
            {
                return;
            }

            start.RegisterSyntaxNodeAction(
                _ => AnalyzeInvocation(_, types),
                SyntaxKind.InvocationExpression);
        });
    }

    static void AnalyzeInvocation(SyntaxNodeAnalysisContext context, OptionsTypes types)
    {
        var invocation = (InvocationExpressionSyntax) context.Node;
        var rewrite = OptionsRewriter.TryRewrite(invocation, context.SemanticModel, types, context.CancellationToken);
        if (rewrite == null)
        {
            return;
        }

        context.ReportDiagnostic(
            Diagnostic.Create(
                DiagnosticDescriptors.VPW001,
                rewrite.OptionsArgument.GetLocation(),
                rewrite.OptionsTypeName));
    }
}
