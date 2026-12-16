public sealed class OptionsRewrite(ArgumentSyntax optionsArgument, string optionsTypeName, InvocationExpressionSyntax invocation)
{
    // The `new() {...}` argument being replaced
    public ArgumentSyntax OptionsArgument { get; } = optionsArgument;

    public string OptionsTypeName { get; } = optionsTypeName;

    // The invocation with the options argument replaced by named arguments
    public InvocationExpressionSyntax Invocation { get; } = invocation;
}

// The types that hold the overloads taking options as parameters. Both ship in Verify.Playwright.
public sealed class OptionsTypes(INamedTypeSymbol playwrightExtensions, INamedTypeSymbol? verifyPlaywright)
{
    // Extension methods for Playwright methods whose last parameter is an options object
    public INamedTypeSymbol PlaywrightExtensions { get; } = playwrightExtensions;

    // Overloads of the Verify.Playwright settings methods, such as PageScreenshotOptions
    public INamedTypeSymbol? VerifyPlaywright { get; } = verifyPlaywright;

    // The names of the overloads in both types. A call by any other name has nowhere to move to.
    readonly HashSet<string> overloadNames = OverloadNames(playwrightExtensions, verifyPlaywright);

    public bool HasOverloadsNamed(string name) =>
        overloadNames.Contains(name);

    static HashSet<string> OverloadNames(INamedTypeSymbol playwrightExtensions, INamedTypeSymbol? verifyPlaywright)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        Add(playwrightExtensions);
        if (verifyPlaywright != null)
        {
            Add(verifyPlaywright);
        }

        return names;

        void Add(INamedTypeSymbol type)
        {
            foreach (var member in type.GetMembers())
            {
                if (member is IMethodSymbol {IsExtensionMethod: true})
                {
                    names.Add(member.Name);
                }
            }
        }
    }

    // Null when the compilation does not reference Verify.Playwright
    public static OptionsTypes? Find(Compilation compilation)
    {
        var playwrightExtensions = compilation.GetTypeByMetadataName("Microsoft.Playwright.PlaywrightOptionsExtensions");
        if (playwrightExtensions == null)
        {
            return null;
        }

        return new(playwrightExtensions, compilation.GetTypeByMetadataName("VerifyTests.VerifyPlaywright"));
    }
}

// Shared by the analyzer (to decide whether to report) and the code fix (to apply the change),
// so a diagnostic is only reported when the fixed call binds to an overload that takes the options
// as parameters.
public static class OptionsRewriter
{
    public static OptionsRewrite? TryRewrite(
        InvocationExpressionSyntax invocation,
        SemanticModel model,
        OptionsTypes types,
        Cancel cancel)
    {
        // Cheap syntax checks before any semantic work: a method with an overload to move to, which
        // is only a few hundred names, and a `new() {...}` argument to replace. The second alone let
        // through every list.Add(new Item {...}).
        if (!types.HasOverloadsNamed(MethodName(invocation.Expression)) ||
            !HasInitializerArgument(invocation.ArgumentList))
        {
            return null;
        }

        if (model.GetOperation(invocation, cancel) is not IInvocationOperation operation)
        {
            return null;
        }

        var method = operation.TargetMethod;
        if (method.MethodKind != MethodKind.Ordinary)
        {
            return null;
        }

        var originalDefinition = (method.ReducedFrom ?? method).OriginalDefinition;
        INamedTypeSymbol candidateType;
        IParameterSymbol? optionsParameter;
        if (!method.IsStatic &&
            IsPlaywright(method.ContainingType))
        {
            // A Playwright method: the options object is the last parameter
            candidateType = types.PlaywrightExtensions;
            optionsParameter = method.Parameters.LastOrDefault();
        }
        else if (method.IsExtensionMethod &&
                 types.VerifyPlaywright != null &&
                 SymbolEqualityComparer.Default.Equals(originalDefinition.ContainingType, types.VerifyPlaywright))
        {
            // A Verify.Playwright settings method: the options object can be followed by other parameters
            candidateType = types.VerifyPlaywright;
            optionsParameter = method.Parameters.FirstOrDefault(_ => IsOptionsType(_.Type));
        }
        else
        {
            return null;
        }

        if (optionsParameter?.Type is not INamedTypeSymbol optionsType ||
            !IsOptionsType(optionsType))
        {
            return null;
        }

        var optionsArgument = FindArgument(operation, optionsParameter.Ordinal);
        if (optionsArgument == null)
        {
            return null;
        }

        var initializer = GetInitializer(optionsArgument.Expression);
        if (initializer == null)
        {
            return null;
        }

        // Excludes a derived type, which may have options the overload does not know about
        var createdType = model.GetTypeInfo(optionsArgument.Expression, cancel).Type;
        if (!SymbolEqualityComparer.Default.Equals(createdType, optionsType))
        {
            return null;
        }

        var candidates = candidateType
            .GetMembers(method.Name)
            .OfType<IMethodSymbol>()
            .Where(_ => _.IsExtensionMethod &&
                        !SymbolEqualityComparer.Default.Equals(_, originalDefinition))
            .ToList();
        if (candidates.Count == 0)
        {
            return null;
        }

        var text = invocation.SyntaxTree.GetText(cancel);
        var newIndentation = Indentation(text, optionsArgument.SpanStart);
        var namedArguments = new List<ArgumentSyntax>();
        foreach (var expression in initializer.Expressions)
        {
            // Only `Property = value`. Not a nested initializer such as `Position = { X = 1 }`
            if (expression is not AssignmentExpressionSyntax {Left: IdentifierNameSyntax property} assignment ||
                !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) ||
                assignment.Right is InitializerExpressionSyntax)
            {
                return null;
            }

            // Obsolete options (and Path for Verify.Playwright) have no matching parameter,
            // so they block the rewrite
            var parameterName = FindParameterName(candidates, property.Identifier.ValueText);
            if (parameterName == null)
            {
                return null;
            }

            var value = assignment.Right;
            var delta = newIndentation - Indentation(text, value.SpanStart);
            namedArguments.Add(NamedArgument(parameterName, Reindent(value, delta).WithoutTrivia()));
        }

        var newInvocation = invocation.WithArgumentList(
            ReplaceArgument(invocation.ArgumentList, optionsArgument, namedArguments));

        // Bind the rewritten call in place, so a rewrite that is ambiguous, does not compile,
        // or binds back to the original method is not offered
        if (Standalone(invocation, newInvocation) is not { } speculative)
        {
            return null;
        }

        var bound = model.GetSpeculativeSymbolInfo(
            invocation.SpanStart,
            speculative,
            SpeculativeBindingOption.BindAsExpression);
        if (bound.Symbol is not IMethodSymbol boundMethod)
        {
            return null;
        }

        var boundDefinition = (boundMethod.ReducedFrom ?? boundMethod).OriginalDefinition;
        if (!SymbolEqualityComparer.Default.Equals(boundDefinition.ContainingType, candidateType) ||
            SymbolEqualityComparer.Default.Equals(boundDefinition, originalDefinition))
        {
            return null;
        }

        return new(optionsArgument, optionsType.Name, newInvocation);
    }

    static bool IsOptionsType(ITypeSymbol type) =>
        type is INamedTypeSymbol {TypeKind: TypeKind.Class} namedType &&
        namedType.Name.EndsWith("Options", StringComparison.Ordinal) &&
        IsPlaywright(namedType);

    // Microsoft.Playwright, compared name by name rather than through ToDisplayString, which allocates
    static bool IsPlaywright(INamedTypeSymbol? type) =>
        type?.ContainingNamespace is
        {
            Name: "Playwright",
            ContainingNamespace:
            {
                Name: "Microsoft",
                ContainingNamespace.IsGlobalNamespace: true
            }
        };

    // The name the call is made by: page.ClickAsync, page?.ClickAsync, or ClickAsync on its own
    static string MethodName(ExpressionSyntax expression) =>
        expression switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
            MemberBindingExpressionSyntax memberBinding => memberBinding.Name.Identifier.ValueText,
            SimpleNameSyntax simpleName => simpleName.Identifier.ValueText,
            _ => ""
        };

    // The rewritten call as it reads without ?. so it can be bound on its own: page?.GotoAsync(...) as
    // page.GotoAsync(...). After ?. the call starts with a binding, .GotoAsync, which only binds inside
    // its conditional access, and Roslyn throws when asked to bind one anywhere else. The call itself
    // keeps its ?. in the fix: only the bind sees it without.
    static InvocationExpressionSyntax? Standalone(InvocationExpressionSyntax original, InvocationExpressionSyntax rewritten)
    {
        if (LeftmostBinding(original.Expression) is not { } binding)
        {
            return rewritten;
        }

        if (Unbound(binding) is not { } replacement ||
            LeftmostBinding(rewritten.Expression) is not { } rewrittenBinding)
        {
            return null;
        }

        return rewritten.ReplaceNode(rewrittenBinding, replacement);
    }

    // The binding a chain starts with: .Page in .Page.GotoAsync, or [0] in [0].GotoAsync
    static ExpressionSyntax? LeftmostBinding(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case MemberBindingExpressionSyntax or ElementBindingExpressionSyntax:
                    return expression;
                case MemberAccessExpressionSyntax memberAccess:
                    expression = memberAccess.Expression;
                    continue;
                case InvocationExpressionSyntax invocation:
                    expression = invocation.Expression;
                    continue;
                case ElementAccessExpressionSyntax elementAccess:
                    expression = elementAccess.Expression;
                    continue;
                case PostfixUnaryExpressionSyntax suppressed when suppressed.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    expression = suppressed.Operand;
                    continue;
                default:
                    return null;
            }
        }
    }

    // A binding written against what its conditional access tests: .Page as holder.Page, [0] as
    // pages[0]. That receiver can start with a binding of its own, as in holder?.Page?.GotoAsync,
    // which is resolved the same way.
    static ExpressionSyntax? Unbound(ExpressionSyntax binding)
    {
        var conditional = binding
            .Ancestors()
            .OfType<ConditionalAccessExpressionSyntax>()
            .FirstOrDefault(_ => _.OperatorToken.GetNextToken() == binding.GetFirstToken());
        if (conditional == null)
        {
            return null;
        }

        var receiver = conditional.Expression;
        if (LeftmostBinding(receiver) is { } inner)
        {
            if (Unbound(inner) is not { } innerReplacement)
            {
                return null;
            }

            receiver = inner == receiver ? innerReplacement : receiver.ReplaceNode(inner, innerReplacement);
        }

        receiver = receiver.WithoutTrivia();
        return binding switch
        {
            MemberBindingExpressionSyntax member => SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                receiver,
                member.Name),
            ElementBindingExpressionSyntax element => SyntaxFactory.ElementAccessExpression(
                receiver,
                element.ArgumentList),
            _ => null
        };
    }

    // Indexed rather than Any(), which would box the list for every call in every file
    static bool HasInitializerArgument(ArgumentListSyntax list)
    {
        var arguments = list.Arguments;
        for (var index = 0; index < arguments.Count; index++)
        {
            if (GetInitializer(arguments[index].Expression) != null)
            {
                return true;
            }
        }

        return false;
    }

    // `new() {...}` or `new XOptions {...}` with at least one member and no constructor arguments
    static InitializerExpressionSyntax? GetInitializer(ExpressionSyntax expression)
    {
        if (expression is not BaseObjectCreationExpressionSyntax creation ||
            creation.ArgumentList is {Arguments.Count: > 0} ||
            creation.Initializer is not { } initializer ||
            !initializer.IsKind(SyntaxKind.ObjectInitializerExpression) ||
            initializer.Expressions.Count == 0)
        {
            return null;
        }

        return initializer;
    }

    static ArgumentSyntax? FindArgument(IInvocationOperation operation, int ordinal)
    {
        foreach (var argument in operation.Arguments)
        {
            if (argument.ArgumentKind == ArgumentKind.Explicit &&
                argument.Parameter?.Ordinal == ordinal &&
                argument.Syntax is ArgumentSyntax syntax)
            {
                return syntax;
            }
        }

        return null;
    }

    // The generator names each parameter after its property (Timeout -> timeout), so match ignoring case
    static string? FindParameterName(List<IMethodSymbol> candidates, string propertyName)
    {
        foreach (var candidate in candidates)
        {
            // Skip the `this` parameter
            foreach (var parameter in candidate.Parameters.Skip(1))
            {
                if (string.Equals(parameter.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                {
                    return parameter.Name;
                }
            }
        }

        return null;
    }

    // Width of the leading whitespace on the line holding position
    static int Indentation(SourceText text, int position)
    {
        var line = text.Lines.GetLineFromPosition(position);
        var count = 0;
        while (line.Start + count < line.End &&
               char.IsWhiteSpace(text[line.Start + count]))
        {
            count++;
        }

        return count;
    }

    // A value that spans lines, such as a lambda with a block body, moves from the initializer
    // to the argument list. Shift its continuation lines by the same amount as its first line moved.
    static ExpressionSyntax Reindent(ExpressionSyntax value, int delta)
    {
        if (delta == 0)
        {
            return value;
        }

        var firstToken = value.GetFirstToken();
        var lineStarts = value
            .DescendantTokens()
            .Where(_ => _ != firstToken &&
                        _.GetPreviousToken().TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia))
            .ToList();
        if (lineStarts.Count == 0)
        {
            return value;
        }

        return value.ReplaceTokens(
            lineStarts,
            (_, token) => token.WithLeadingTrivia(Shift(token.LeadingTrivia, delta)));
    }

    static SyntaxTriviaList Shift(SyntaxTriviaList trivia, int delta)
    {
        var result = new List<SyntaxTrivia>();
        var atLineStart = true;
        foreach (var item in trivia)
        {
            if (atLineStart &&
                item.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                var width = Math.Max(0, item.Span.Length + delta);
                if (width > 0)
                {
                    result.Add(SyntaxFactory.Whitespace(new(' ', width)));
                }
            }
            else
            {
                // A comment in column 0. Blank lines are left without trailing whitespace
                if (atLineStart &&
                    delta > 0 &&
                    !item.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    result.Add(SyntaxFactory.Whitespace(new(' ', delta)));
                }

                result.Add(item);
            }

            atLineStart = item.IsKind(SyntaxKind.EndOfLineTrivia);
        }

        // The token itself is in column 0
        if (atLineStart && delta > 0)
        {
            result.Add(SyntaxFactory.Whitespace(new(' ', delta)));
        }

        return SyntaxFactory.TriviaList(result);
    }

    static ArgumentSyntax NamedArgument(string name, ExpressionSyntax value)
    {
        var text = name;
        if (SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None)
        {
            text = "@" + name;
        }

        var identifier = SyntaxFactory.Identifier(
            SyntaxTriviaList.Empty,
            SyntaxKind.IdentifierToken,
            text,
            name,
            SyntaxTriviaList.Empty);
        var colon = SyntaxFactory.Token(
            SyntaxTriviaList.Empty,
            SyntaxKind.ColonToken,
            SyntaxFactory.TriviaList(SyntaxFactory.Space));
        return SyntaxFactory.Argument(
            SyntaxFactory.NameColon(SyntaxFactory.IdentifierName(identifier), colon),
            default,
            value);
    }

    // Puts the named arguments where the options argument was. When the options argument
    // starts its own line, each named argument gets its own line at the same indentation.
    static ArgumentListSyntax ReplaceArgument(
        ArgumentListSyntax list,
        ArgumentSyntax optionsArgument,
        List<ArgumentSyntax> namedArguments)
    {
        var previousToken = optionsArgument.GetFirstToken().GetPreviousToken();
        var endOfLine = previousToken.TrailingTrivia.FirstOrDefault(_ => _.IsKind(SyntaxKind.EndOfLineTrivia));
        var multiline = endOfLine.IsKind(SyntaxKind.EndOfLineTrivia);

        var leading = optionsArgument.GetLeadingTrivia();
        var indentation = SyntaxTriviaList.Empty;
        var whitespace = leading.LastOrDefault(_ => _.IsKind(SyntaxKind.WhitespaceTrivia));
        if (whitespace.IsKind(SyntaxKind.WhitespaceTrivia))
        {
            indentation = SyntaxFactory.TriviaList(whitespace);
        }

        var separatorTrivia = SyntaxFactory.TriviaList(SyntaxFactory.Space);
        if (multiline)
        {
            separatorTrivia = SyntaxFactory.TriviaList(endOfLine);
        }

        var items = new List<SyntaxNodeOrToken>();
        var arguments = list.Arguments;
        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];
            if (argument == optionsArgument)
            {
                for (var namedIndex = 0; namedIndex < namedArguments.Count; namedIndex++)
                {
                    var namedArgument = namedArguments[namedIndex];
                    if (namedIndex == 0)
                    {
                        namedArgument = namedArgument.WithLeadingTrivia(leading);
                    }
                    else if (multiline)
                    {
                        namedArgument = namedArgument.WithLeadingTrivia(indentation);
                    }

                    var isLast = namedIndex == namedArguments.Count - 1;
                    if (isLast)
                    {
                        namedArgument = namedArgument.WithTrailingTrivia(optionsArgument.GetTrailingTrivia());
                    }

                    items.Add(namedArgument);
                    if (!isLast)
                    {
                        items.Add(
                            SyntaxFactory.Token(
                                SyntaxTriviaList.Empty,
                                SyntaxKind.CommaToken,
                                separatorTrivia));
                    }
                }
            }
            else
            {
                items.Add(argument);
            }

            if (index < arguments.SeparatorCount)
            {
                items.Add(arguments.GetSeparator(index));
            }
        }

        return list.WithArguments(SyntaxFactory.SeparatedList<ArgumentSyntax>(items));
    }
}
