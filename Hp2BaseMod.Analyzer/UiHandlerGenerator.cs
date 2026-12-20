using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Hp2BaseMod.Analyzer;

internal static class UiHandlerGenerator
{
    private readonly struct RegisteredHandlerInfo
    {
        public RegisteredHandlerInfo(INamedTypeSymbol handlerSymbol, string poolPropertyName)
        {
            HandlerSymbol = handlerSymbol;
            PoolPropertyName = poolPropertyName;
        }

        public INamedTypeSymbol HandlerSymbol { get; }
        public string PoolPropertyName { get; }
    }

    private readonly struct PoolMapping
    {
        public PoolMapping(string propertyName, INamedTypeSymbol handlerBaseType, bool hasSingleCoreClaim)
        {
            PropertyName = propertyName;
            HandlerBaseType = handlerBaseType;
            HasSingleCoreClaim = hasSingleCoreClaim;
        }

        public string PropertyName { get; }
        public INamedTypeSymbol HandlerBaseType { get; }
        public bool HasSingleCoreClaim { get; }
    }

    public static void GenerateWithCaching(
        SourceProductionContext context,
        Compilation compilation,
        ImmutableDictionary<SyntaxTree, ImmutableArray<MemberDeclarationSyntax>> membersBySyntaxTree)
    {
        compilation = ExpansionGenerator.EnsureFullMetadataImport(compilation);

        var expansionCoreInterfaceType = compilation.GetTypeByMetadataName("Hp2BaseMod.IExpansionCore`1");
        var registryType = compilation.GetTypeByMetadataName("Hp2BaseMod.UiHandlerRegistry");
        var objectType = compilation.GetSpecialType(SpecialType.System_Object);
        var poolMappings = BuildPoolMappings(registryType);

        var semanticModelCache = new Dictionary<SyntaxTree, SemanticModel>(membersBySyntaxTree.Count);
        var processed = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        var registeredHandlers = new List<RegisteredHandlerInfo>();
        var pluginClasses = new List<(INamedTypeSymbol Symbol, ClassDeclarationSyntax Syntax)>();

        foreach (var entry in membersBySyntaxTree)
        {
            if (!semanticModelCache.TryGetValue(entry.Key, out var semanticModel))
            {
                semanticModel = compilation.GetSemanticModel(entry.Key);
                semanticModelCache[entry.Key] = semanticModel;
            }

            foreach (var memberSyntax in entry.Value)
            {
                if (memberSyntax is not ClassDeclarationSyntax classSyntax)
                {
                    continue;
                }

                var classSymbol = semanticModel.GetDeclaredSymbol(classSyntax, context.CancellationToken) as INamedTypeSymbol;
                if (classSymbol == null)
                {
                    continue;
                }

                if (InheritsFromTypeName(classSymbol, "Hp2BaseModPlugin"))
                {
                    pluginClasses.Add((classSymbol, classSyntax));
                }

                if (!processed.Add(classSymbol))
                {
                    continue;
                }

                var uiHandlerAttribute = ExpansionAttributeReader.FindUiHandlerAttribute(classSymbol);
                if (uiHandlerAttribute == null)
                {
                    continue;
                }

                var baseType = ExpansionAttributeReader.GetUiHandlerBaseType(classSymbol);
                if (baseType == null)
                {
                    continue;
                }

                if (!ExpansionGenerator.IsPartialClass(classSyntax))
                {
                    ExpansionGenerator.ReportDiagnostic(
                        context,
                        DiagnosticStrings.ID_UI_HANDLER_CLASS_NOT_PARTIAL,
                        "UiHandler class must be partial",
                        DiagnosticStrings.MESSAGE_UI_HANDLER_CLASS_NOT_PARTIAL,
                        DiagnosticSeverity.Error,
                        classSyntax.Identifier.GetLocation(),
                        classSymbol.Name);
                    continue;
                }

                var attributeLocation = uiHandlerAttribute.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken).GetLocation()
                    ?? classSyntax.Identifier.GetLocation();

                if (!TryFindPoolMapping(classSymbol, poolMappings, out var poolMapping))
                {
                    ExpansionGenerator.ReportDiagnostic(
                        context,
                        DiagnosticStrings.ID_UI_HANDLER_INVALID_BASE,
                        "UiHandler class does not inherit a registered UI handler base class",
                        DiagnosticStrings.MESSAGE_UI_HANDLER_INVALID_BASE,
                        DiagnosticSeverity.Error,
                        attributeLocation,
                        classSymbol.Name);
                    continue;
                }

                var hasOnInit = ExpansionGenerator.HasParameterlessInstanceMethod(classSymbol, "OnInit");
                var hasCoreInterface = ExpansionGenerator.ImplementsExpansionCoreInterface(classSymbol, baseType, expansionCoreInterfaceType);
                var baseCoreConstructor = ExpansionGenerator.FindSingleCoreParamBaseConstructor(classSymbol.BaseType, baseType);
                var chainToBaseConstructor = baseCoreConstructor != null;

                var generatingAssembly = compilation.Assembly;
                var extraDiagnostics = new List<Diagnostic>();
                var fieldPlans = ExpansionGenerator.BuildFieldPlans(baseType, generatingAssembly, attributeLocation, extraDiagnostics);
                var propertyPlans = ExpansionGenerator.BuildPropertyPlans(baseType, generatingAssembly, attributeLocation, extraDiagnostics);
                var methodPlans = ExpansionGenerator.BuildMethodPlans(baseType, generatingAssembly, attributeLocation, extraDiagnostics);
                var takenNames = new HashSet<string>(
                    fieldPlans.Select(p => p.OriginalName)
                        .Concat(propertyPlans.Select(p => p.OriginalName))
                        .Concat(methodPlans.Select(p => p.OriginalName)));
                var eventPlans = ExpansionGenerator.BuildEventPlans(baseType, generatingAssembly, attributeLocation, extraDiagnostics, takenNames);

                foreach (var diagnostic in extraDiagnostics)
                {
                    context.ReportDiagnostic(diagnostic);
                }

                var conflicts = FindConflicts(
                    classSymbol,
                    baseType,
                    objectType,
                    fieldPlans,
                    propertyPlans,
                    methodPlans,
                    eventPlans,
                    hasCoreInterface);

                foreach (var conflict in conflicts)
                {
                    if (conflict.Key == "paramless_ctor")
                    {
                        // Author provided an explicit parameterless constructor; keep theirs cleanly.
                        continue;
                    }

                    ExpansionGenerator.ReportDiagnostic(
                        context,
                        DiagnosticStrings.ID_EXPANSION_MEMBER_CONFLICTS_WITH_GENERATED,
                        "Member conflicts with generated UiHandler code",
                        DiagnosticStrings.MESSAGE_EXPANSION_MEMBER_CONFLICTS_WITH_GENERATED,
                        DiagnosticSeverity.Error,
                        conflict.Location,
                        conflict.MemberName,
                        classSymbol.Name);
                }

                var skip = new HashSet<string>(conflicts.Select(c => c.Key));

                var source = GenerateHandlerSource(
                    classSymbol,
                    baseType,
                    poolMapping,
                    fieldPlans,
                    propertyPlans,
                    methodPlans,
                    eventPlans,
                    hasOnInit,
                    hasCoreInterface,
                    chainToBaseConstructor,
                    skip);

                var fileName = BuildFileName(classSymbol, ".UiHandler.g.cs");
                context.AddSource(fileName, source);

                if (!classSymbol.IsAbstract)
                {
                    registeredHandlers.Add(new RegisteredHandlerInfo(classSymbol, poolMapping.PropertyName));
                }
            }
        }

        if (registeredHandlers.Count > 0)
        {
            registeredHandlers.Sort((a, b) => string.CompareOrdinal(
                a.HandlerSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                b.HandlerSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));

            foreach (var (pluginSymbol, pluginSyntax) in pluginClasses)
            {
                if (!ExpansionGenerator.IsPartialClass(pluginSyntax))
                {
                    ExpansionGenerator.ReportDiagnostic(
                        context,
                        DiagnosticStrings.ID_CLASS_NOT_PARTIAL_UI_HANDLER,
                        "Plugin class must be partial",
                        DiagnosticStrings.MESSAGE_CLASS_NOT_PARTIAL_UI_HANDLER,
                        DiagnosticSeverity.Error,
                        pluginSyntax.Identifier.GetLocation(),
                        pluginSymbol.Name);
                    continue;
                }

                var regSource = GeneratePluginRegistrationSource(pluginSymbol, registeredHandlers);
                var fileName = BuildFileName(pluginSymbol, ".UiHandlers.g.cs");
                context.AddSource(fileName, regSource);
            }
        }
    }

    private static List<PoolMapping> BuildPoolMappings(INamedTypeSymbol registryType)
    {
        var mappings = new List<PoolMapping>();
        if (registryType == null)
        {
            return mappings;
        }

        foreach (var member in registryType.GetMembers())
        {
            if (member is not IPropertySymbol property || property.IsStatic)
            {
                continue;
            }

            if (property.Type is not INamedTypeSymbol poolType || poolType.TypeArguments.Length != 1)
            {
                continue;
            }

            if (poolType.TypeArguments[0] is not INamedTypeSymbol handlerBaseType)
            {
                continue;
            }

            var hasSingleCoreClaim = false;
            foreach (var handlerMember in handlerBaseType.GetMembers())
            {
                if (handlerMember is IMethodSymbol method
                    && method.Name == "Claim"
                    && method.Parameters.Length == 1)
                {
                    hasSingleCoreClaim = true;
                    break;
                }
            }

            mappings.Add(new PoolMapping(property.Name, handlerBaseType, hasSingleCoreClaim));
        }

        return mappings;
    }

    private static bool TryFindPoolMapping(
        INamedTypeSymbol classSymbol,
        List<PoolMapping> mappings,
        out PoolMapping matched)
    {
        var current = classSymbol.BaseType;
        while (current != null)
        {
            foreach (var mapping in mappings)
            {
                if (SymbolEqualityComparer.Default.Equals(current, mapping.HandlerBaseType))
                {
                    matched = mapping;
                    return true;
                }
            }

            current = current.BaseType;
        }

        matched = default;
        return false;
    }

    private static bool InheritsFromTypeName(INamedTypeSymbol symbol, string baseTypeName)
    {
        var current = symbol.BaseType;
        while (current != null)
        {
            if (current.Name == baseTypeName)
            {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }

    private static List<ExpansionGenerator.MemberConflict> FindConflicts(
        INamedTypeSymbol classSymbol,
        INamedTypeSymbol baseType,
        INamedTypeSymbol objectType,
        List<ExpansionGenerator.FieldPlan> fieldPlans,
        List<ExpansionGenerator.PropertyPlan> propertyPlans,
        List<ExpansionGenerator.MethodPlan> methodPlans,
        List<ExpansionGenerator.EventPlan> eventPlans,
        bool hasCoreInterface)
    {
        var conflicts = new List<ExpansionGenerator.MemberConflict>();

        if (!hasCoreInterface)
        {
            ExpansionGenerator.AddUniqueMemberConflict(classSymbol, "_core", "_core", conflicts);
            ExpansionGenerator.AddUniqueMemberConflict(classSymbol, "Core", "prop_core", conflicts);
        }

        foreach (var ctor in classSymbol.Constructors)
        {
            if (!ctor.IsStatic && !ctor.IsImplicitlyDeclared && ctor.Parameters.Length == 0)
            {
                conflicts.Add(new ExpansionGenerator.MemberConflict("paramless_ctor", classSymbol.Name + "()", ctor.Locations.FirstOrDefault() ?? Location.None));
            }
            else if (!ctor.IsStatic && ctor.Parameters.Length == 1 && SymbolEqualityComparer.Default.Equals(ctor.Parameters[0].Type, baseType))
            {
                conflicts.Add(new ExpansionGenerator.MemberConflict("session_ctor", classSymbol.Name + "(" + baseType.Name + ")", ctor.Locations.FirstOrDefault() ?? Location.None));
            }
        }

        ExpansionGenerator.AddMethodConflict(classSymbol, "Get", new[] { baseType }, "get_base", conflicts);

        if (objectType != null)
        {
            foreach (var member in classSymbol.GetMembers("CreateSessionCore"))
            {
                if (member is IMethodSymbol method && method.Parameters.Length == 1 && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, objectType))
                {
                    conflicts.Add(new ExpansionGenerator.MemberConflict("create_session", "CreateSessionCore", method.Locations.FirstOrDefault() ?? Location.None));
                }
            }
        }

        ExpansionGenerator.AddWrapperConflicts(classSymbol, fieldPlans, propertyPlans, methodPlans, eventPlans, conflicts);

        return conflicts;
    }

    private static string GenerateHandlerSource(
        INamedTypeSymbol classSymbol,
        INamedTypeSymbol baseType,
        PoolMapping poolMapping,
        List<ExpansionGenerator.FieldPlan> fieldPlans,
        List<ExpansionGenerator.PropertyPlan> propertyPlans,
        List<ExpansionGenerator.MethodPlan> methodPlans,
        List<ExpansionGenerator.EventPlan> eventPlans,
        bool hasOnInit,
        bool hasCoreInterface,
        bool chainToBaseConstructor,
        HashSet<string> skip)
    {
        var baseTypeName = baseType.ToDisplayString(ExpansionGenerator.TypeNameFormat);
        var handlerTypeName = classSymbol.Name;
        var accessibility = ExpansionGenerator.GetAccessibilityKeyword(classSymbol.DeclaredAccessibility);
        var sealedModifier = classSymbol.IsSealed ? "sealed " : "";
        var namespaceName = classSymbol.ContainingNamespace?.ToDisplayString();
        var hasNamespace = !string.IsNullOrEmpty(namespaceName) && namespaceName != "<global namespace>";
        var indent = hasNamespace ? "    " : "";
        var coreExpr = hasCoreInterface ? "Core" : "_core";

        var sb = new StringBuilder(4096);
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine("using System;");
        sb.AppendLine("using System.Reflection;");
        sb.AppendLine("using HarmonyLib;");
        sb.AppendLine();

        if (hasNamespace)
        {
            sb.Append("namespace ").AppendLine(namespaceName);
            sb.AppendLine("{");
        }

        sb.Append(indent).Append(accessibility).Append(' ').Append(sealedModifier).Append("partial class ").AppendLine(handlerTypeName);
        sb.Append(indent).AppendLine("{");

        if (!hasCoreInterface)
        {
            if (!skip.Contains("prop_core"))
            {
                sb.Append(indent).Append("    public ").Append(baseTypeName).AppendLine(" Core => _core!;");
            }

            if (!skip.Contains("_core"))
            {
                sb.Append(indent).Append("    private readonly ").Append(baseTypeName).AppendLine("? _core;");
            }
        }

        foreach (var fieldPlan in fieldPlans)
        {
            ExpansionGenerator.AppendFieldAccessor(sb, indent, baseTypeName, fieldPlan, coreExpr, skip);
        }

        foreach (var propertyPlan in propertyPlans)
        {
            ExpansionGenerator.AppendPropertyAccessor(sb, indent, baseTypeName, propertyPlan, coreExpr, skip);
        }

        foreach (var methodPlan in methodPlans)
        {
            ExpansionGenerator.AppendMethodAccessor(sb, indent, baseTypeName, methodPlan, coreExpr, skip);
        }

        foreach (var eventPlan in eventPlans)
        {
            ExpansionGenerator.AppendEventRaiser(sb, indent, baseTypeName, eventPlan, coreExpr, skip);
        }

        if (!skip.Contains("paramless_ctor") && !classSymbol.IsAbstract)
        {
            sb.AppendLine();
            sb.Append(indent).Append("    public ").Append(handlerTypeName).AppendLine("()");
            sb.Append(indent).AppendLine("    {");
            sb.Append(indent).AppendLine("    }");
        }

        if (!skip.Contains("session_ctor") && !classSymbol.IsAbstract)
        {
            var baseChain = chainToBaseConstructor ? " : base(core)" : "";
            sb.AppendLine();
            sb.Append(indent).Append("    private ").Append(handlerTypeName).Append("(").Append(baseTypeName).Append(" core)").AppendLine(baseChain);
            sb.Append(indent).AppendLine("    {");

            if (!hasCoreInterface)
            {
                sb.Append(indent).AppendLine("        _core = core ?? throw new ArgumentNullException(nameof(core));");
            }

            if (hasOnInit)
            {
                sb.Append(indent).AppendLine("        OnInit();");
            }

            sb.Append(indent).AppendLine("    }");
        }

        if (!skip.Contains("create_session") && !classSymbol.IsAbstract)
        {
            sb.AppendLine();
            sb.Append(indent).AppendLine("    protected override global::Hp2BaseMod.UiHandler CreateSessionCore(object core)");
            sb.Append(indent).Append("        => new ").Append(handlerTypeName).Append("((").Append(baseTypeName).AppendLine(")core);");
        }

        if (!skip.Contains("get_base"))
        {
            sb.AppendLine();
            sb.Append(indent).Append("    public static ").Append(handlerTypeName).Append("? Get(").Append(baseTypeName).AppendLine(" core)");
            if (poolMapping.HasSingleCoreClaim)
            {
                sb.Append(indent).Append("        => global::Hp2BaseMod.ModInterface.Ui.").Append(poolMapping.PropertyName).Append(".GetOrClaimSession(core, h => h.Claim(core)) as ").Append(handlerTypeName).AppendLine(";");
            }
            else
            {
                sb.Append(indent).Append("        => global::Hp2BaseMod.ModInterface.Ui.").Append(poolMapping.PropertyName).Append(".GetSession(core) as ").Append(handlerTypeName).AppendLine(";");
            }
        }

        sb.Append(indent).AppendLine("}");

        if (hasNamespace)
        {
            sb.AppendLine("}");
        }

        return sb.ToString();
    }

    private static string GeneratePluginRegistrationSource(
        INamedTypeSymbol pluginSymbol,
        List<RegisteredHandlerInfo> handlers)
    {
        var accessibility = ExpansionGenerator.GetAccessibilityKeyword(pluginSymbol.DeclaredAccessibility);
        var namespaceName = pluginSymbol.ContainingNamespace?.ToDisplayString();
        var hasNamespace = !string.IsNullOrEmpty(namespaceName) && namespaceName != "<global namespace>";
        var indent = hasNamespace ? "    " : "";

        var sb = new StringBuilder(2048);
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();

        if (hasNamespace)
        {
            sb.Append("namespace ").AppendLine(namespaceName);
            sb.AppendLine("{");
        }

        sb.Append(indent).Append(accessibility).Append(" partial class ").AppendLine(pluginSymbol.Name);
        sb.Append(indent).AppendLine("{");
        sb.Append(indent).AppendLine("    /// <summary>");
        sb.Append(indent).AppendLine("    /// Registers all [UiHandler]-decorated handlers with ModInterface.Ui.");
        sb.Append(indent).AppendLine("    /// Called automatically by Hp2BaseModPlugin.Awake().");
        sb.Append(indent).AppendLine("    /// </summary>");
        sb.Append(indent).AppendLine("    protected override void RegisterUiHandlers()");
        sb.Append(indent).AppendLine("    {");

        foreach (var info in handlers)
        {
            var handlerFqn = info.HandlerSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            sb.Append(indent).Append("        global::Hp2BaseMod.ModInterface.Ui.").Append(info.PoolPropertyName).Append(".Register(new ").Append(handlerFqn).AppendLine("());");
        }

        sb.Append(indent).AppendLine("    }");
        sb.Append(indent).AppendLine("}");

        if (hasNamespace)
        {
            sb.AppendLine("}");
        }

        return sb.ToString();
    }

    private static string BuildFileName(INamedTypeSymbol classSymbol, string suffix)
    {
        var fullyQualifiedName = classSymbol.ToDisplayString(ExpansionGenerator.TypeNameFormat);
        var fileName = fullyQualifiedName + suffix;
        return fileName.Replace('<', '_').Replace('>', '_');
    }
}
