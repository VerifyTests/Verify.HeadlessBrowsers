using Microsoft.Playwright;

// For each method that takes a Playwright *Options object, generates an overload that takes each
// option as an optional parameter instead:
//  * PlaywrightOptionsExtensions: extension methods for each Playwright method whose last
//    parameter is an options object.
//  * VerifyPlaywright: overloads of the Verify.Playwright settings methods that take an options
//    object, such as PageScreenshotOptions and PageLoadState.
public static class OptionsExtensionsGenerator
{
    const string playwrightNamespace = "Microsoft.Playwright";

    static HashSet<string> keywords =
    [
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class",
        "const", "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event",
        "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto", "if",
        "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace", "new", "null",
        "object", "operator", "out", "override", "params", "private", "protected", "public", "readonly",
        "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string", "struct",
        "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe",
        "ushort", "using", "virtual", "void", "volatile", "while"
    ];

    static Dictionary<Type, string> aliases = new()
    {
        [typeof(bool)] = "bool",
        [typeof(byte)] = "byte",
        [typeof(char)] = "char",
        [typeof(decimal)] = "decimal",
        [typeof(double)] = "double",
        [typeof(float)] = "float",
        [typeof(int)] = "int",
        [typeof(long)] = "long",
        [typeof(object)] = "object",
        [typeof(short)] = "short",
        [typeof(string)] = "string",
        [typeof(void)] = "void"
    };

    // Verify.Playwright captures the screenshot itself, and throws when Path is set
    static HashSet<string> verifyExcludedProperties = ["Path"];

    // The method to overload, split around its options parameter
    record Shape(
        MethodInfo Method,
        Type ReceiverType,
        string ReceiverName,
        ParameterInfo[] Leading,
        ParameterInfo Options,
        ParameterInfo[] Trailing,
        HashSet<string> ExcludedProperties);

    // File name (relative to the output directory) to file content
    public static Dictionary<string, string> Generate()
    {
        var files = new Dictionary<string, string>();
        var interfaces = typeof(IPage)
            .Assembly
            .GetExportedTypes()
            .Where(_ => _ is
            {
                IsInterface: true,
                Namespace: playwrightNamespace
            })
            .OrderBy(_ => _.Name, StringComparer.Ordinal);
        foreach (var type in interfaces)
        {
            var shapes = type
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(IsPlaywrightCandidate)
                .OrderBy(_ => _.MetadataToken)
                .Select(_ => PlaywrightShape(type, _))
                .ToList();
            if (shapes.Count == 0)
            {
                continue;
            }

            files.Add(
                $"PlaywrightOptionsExtensions_{type.Name[1..]}.cs",
                GenerateFile(playwrightNamespace, "PlaywrightOptionsExtensions", shapes));
        }

        var verifyShapes = typeof(VerifyPlaywright)
            .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(_ => _.IsDefined(typeof(ExtensionAttribute)) &&
                        !_.IsDefined(typeof(ObsoleteAttribute)))
            .Select(VerifyShape)
            .OfType<Shape>()
            .OrderBy(_ => _.Method.Name, StringComparer.Ordinal)
            .ThenBy(_ => _.ReceiverType.Name, StringComparer.Ordinal)
            .ToList();
        files.Add(
            "VerifyPlaywright_NamedOptions.cs",
            GenerateFile("VerifyTests", "VerifyPlaywright", verifyShapes));

        return files;
    }

    static bool IsPlaywrightCandidate(MethodInfo method)
    {
        if (method.IsSpecialName ||
            method.IsDefined(typeof(ObsoleteAttribute)))
        {
            return false;
        }

        var parameters = method.GetParameters();
        return parameters.Length > 0 &&
               IsOptionsType(parameters[^1].ParameterType);
    }

    static Shape PlaywrightShape(Type type, MethodInfo method)
    {
        var parameters = method.GetParameters();
        return new(
            method,
            type,
            ReceiverName(type.Name[1..]),
            parameters[..^1],
            parameters[^1],
            [],
            []);
    }

    // A VerifyPlaywright extension method with an options parameter, which can be in any position
    static Shape? VerifyShape(MethodInfo method)
    {
        var parameters = method.GetParameters();
        var index = Array.FindIndex(parameters, _ => IsOptionsType(_.ParameterType));
        if (index < 1)
        {
            return null;
        }

        // Without a priority, calls that bind to the original today, such as `.PageLoadState(null)`
        // or `.PageScreenshotOptions(new() {...})`, would be ambiguous with the generated overload
        var priority = method.GetCustomAttribute<OverloadResolutionPriorityAttribute>();
        if (priority is not {Priority: > 0})
        {
            throw new($"VerifyPlaywright.{method.Name}({parameters[0].ParameterType.Name}) needs [OverloadResolutionPriority(1)]");
        }

        return new(
            method,
            parameters[0].ParameterType,
            parameters[0].Name!,
            parameters[1..index],
            parameters[index],
            parameters[(index + 1)..],
            verifyExcludedProperties);
    }

    static bool IsOptionsType(Type type) =>
        type is
        {
            IsClass: true,
            Namespace: playwrightNamespace
        } &&
        type.Name.EndsWith("Options", StringComparison.Ordinal) &&
        GetOptionProperties(type, []).Count > 0;

    static List<PropertyInfo> GetOptionProperties(Type optionsType, HashSet<string> excluded) =>
        optionsType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(_ => _.CanWrite &&
                        _.SetMethod!.IsPublic &&
                        !_.IsDefined(typeof(ObsoleteAttribute)) &&
                        !excluded.Contains(_.Name))
            .OrderBy(_ => _.MetadataToken)
            .ToList();

    static string GenerateFile(string ns, string className, List<Shape> shapes)
    {
        var namespaces = new SortedSet<string>(StringComparer.Ordinal);
        var builder = new StringBuilder();
        var first = true;
        foreach (var shape in shapes)
        {
            if (!first)
            {
                builder.Append('\n');
            }

            first = false;
            AppendMethod(builder, shape, namespaces);
        }

        // Explicit \n rather than raw string literals, so the output does not depend on the
        // line endings of this file
        var file = new StringBuilder();
        file.Append("// <auto-generated/>\n");
        file.Append("// Generated by OptionsExtensionsGenerator in the Tests project. Do not edit by hand:\n");
        file.Append("// run OptionsExtensionsGeneratorTests to regenerate after a Playwright update.\n");
        file.Append("#nullable enable\n");
        file.Append('\n');
        foreach (var import in namespaces)
        {
            if (import != ns)
            {
                file.Append($"using {import};\n");
            }
        }

        file.Append('\n');
        file.Append($"namespace {ns};\n");
        file.Append('\n');
        file.Append($"public static partial class {className}\n");
        file.Append("{\n");
        file.Append(builder);
        file.Append("}\n");
        return file.ToString();
    }

    static void AppendMethod(StringBuilder builder, Shape shape, SortedSet<string> namespaces)
    {
        var context = new NullabilityInfoContext();
        var method = shape.Method;
        var optionsType = shape.Options.ParameterType;
        var properties = GetOptionProperties(optionsType, shape.ExcludedProperties);
        var parameters = shape.Leading.Concat(shape.Trailing).ToList();

        var propertyNames = properties
            .Select(_ => ParameterName(_.Name))
            .ToList();
        var usedNames = parameters
            .Select(_ => _.Name!)
            .Concat(propertyNames)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (usedNames.Count != parameters.Count + propertyNames.Count)
        {
            throw new($"Parameter name collision in {method.DeclaringType!.Name}.{method.Name}");
        }

        var receiver = shape.ReceiverName;
        if (usedNames.Contains(receiver))
        {
            receiver = "target";
        }

        var returnType = FormatType(method.ReturnType, context.Create(method.ReturnParameter), namespaces);
        var typeParameters = "";
        if (method.IsGenericMethodDefinition)
        {
            var arguments = method.GetGenericArguments();
            if (arguments.Any(_ => _.GenericParameterAttributes != GenericParameterAttributes.None ||
                                   _.GetGenericParameterConstraints().Length > 0))
            {
                throw new($"Generic constraints not supported: {method.DeclaringType!.Name}.{method.Name}");
            }

            typeParameters = $"<{string.Join(", ", arguments.Select(_ => _.Name))}>";
        }

        builder.Append($"    public static {returnType} {method.Name}{typeParameters}(\n");
        builder.Append($"        this {FormatType(shape.ReceiverType, null, namespaces)} {receiver}");
        foreach (var parameter in shape.Leading)
        {
            AppendParameter(builder, parameter, context, namespaces);
        }

        for (var index = 0; index < properties.Count; index++)
        {
            var property = properties[index];
            var propertyType = FormatType(property.PropertyType, context.Create(property), namespaces);
            if (!propertyType.EndsWith('?'))
            {
                propertyType += "?";
            }

            builder.Append(",\n        ");
            builder.Append($"{propertyType} {propertyNames[index]} = null");
        }

        foreach (var parameter in shape.Trailing)
        {
            AppendParameter(builder, parameter, context, namespaces);
        }

        builder.Append(") =>\n");
        builder.Append($"        {receiver}.{method.Name}{typeParameters}(\n");
        foreach (var parameter in shape.Leading)
        {
            builder.Append($"            {Escape(parameter.Name!)},\n");
        }

        builder.Append($"            new {FormatType(optionsType, null, namespaces)}\n");
        builder.Append("            {\n");
        for (var index = 0; index < properties.Count; index++)
        {
            var property = properties[index];
            var suffix = "";
            if (index < properties.Count - 1)
            {
                suffix = ",";
            }

            var value = propertyNames[index];
            if (!property.PropertyType.IsValueType &&
                context.Create(property).WriteState != NullabilityState.Nullable)
            {
                value += "!";
            }

            builder.Append($"                {property.Name} = {value}{suffix}\n");
        }

        builder.Append("            }");
        foreach (var parameter in shape.Trailing)
        {
            builder.Append($",\n            {Escape(parameter.Name!)}");
        }

        builder.Append(");\n");
    }

    static void AppendParameter(StringBuilder builder, ParameterInfo parameter, NullabilityInfoContext context, SortedSet<string> namespaces)
    {
        builder.Append(",\n        ");
        builder.Append(FormatType(parameter.ParameterType, context.Create(parameter), namespaces));
        builder.Append(' ');
        builder.Append(Escape(parameter.Name!));
        if (parameter.HasDefaultValue)
        {
            builder.Append($" = {FormatDefault(parameter)}");
        }
    }

    static string FormatDefault(ParameterInfo parameter)
    {
        var value = parameter.DefaultValue;
        if (value == null)
        {
            return "null";
        }

        if (value is bool boolValue)
        {
            if (boolValue)
            {
                return "true";
            }

            return "false";
        }

        throw new($"Unsupported default value for {parameter.Member.Name}({parameter.Name}): {value}");
    }

    // Timeout -> timeout, Checked -> @checked
    static string ParameterName(string propertyName) =>
        Escape(char.ToLowerInvariant(propertyName[0]) + propertyName[1..]);

    static string Escape(string name)
    {
        if (keywords.Contains(name))
        {
            return "@" + name;
        }

        return name;
    }

    // Page -> page, APIRequestContext -> apiRequestContext, WebMCP -> webMCP
    static string ReceiverName(string typeName)
    {
        var upper = 0;
        while (upper < typeName.Length && char.IsUpper(typeName[upper]))
        {
            upper++;
        }

        if (upper > 1 && upper < typeName.Length)
        {
            upper--;
        }

        return typeName[..upper].ToLowerInvariant() + typeName[upper..];
    }

    static string FormatType(Type type, NullabilityInfo? info, SortedSet<string> namespaces)
    {
        var underlying = Nullable.GetUnderlyingType(type);
        if (underlying != null)
        {
            return FormatType(underlying, null, namespaces) + "?";
        }

        var suffix = "";
        if (!type.IsValueType &&
            info?.ReadState == NullabilityState.Nullable)
        {
            suffix = "?";
        }

        if (type.IsArray)
        {
            return FormatType(type.GetElementType()!, info?.ElementType, namespaces) + "[]" + suffix;
        }

        // NullabilityInfo reports unconstrained type parameters as nullable even when they are
        // declared as plain T, so they are written as declared
        if (type.IsGenericParameter)
        {
            return type.Name;
        }

        if (aliases.TryGetValue(type, out var alias))
        {
            return alias + suffix;
        }

        if (type.IsNested)
        {
            throw new($"Nested types not supported: {type}");
        }

        namespaces.Add(type.Namespace!);
        if (!type.IsGenericType)
        {
            return type.Name + suffix;
        }

        var arguments = type.GetGenericArguments();
        var formatted = new List<string>();
        for (var index = 0; index < arguments.Length; index++)
        {
            NullabilityInfo? argumentInfo = null;
            if (info != null &&
                info.GenericTypeArguments.Length == arguments.Length)
            {
                argumentInfo = info.GenericTypeArguments[index];
            }

            formatted.Add(FormatType(arguments[index], argumentInfo, namespaces));
        }

        var name = type.Name[..type.Name.IndexOf('`')];
        return $"{name}<{string.Join(", ", formatted)}>{suffix}";
    }
}
