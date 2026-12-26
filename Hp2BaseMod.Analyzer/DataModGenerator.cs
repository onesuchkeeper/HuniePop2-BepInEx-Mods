using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Hp2BaseMod.Analyzer;

internal static class DataModGenerator
{
    private readonly struct RegisteredDataModInfo
    {
        public RegisteredDataModInfo(INamedTypeSymbol classSymbol, INamedTypeSymbol requiredInterface)
        {
            ClassSymbol = classSymbol;
            RequiredInterface = requiredInterface;
        }

        public INamedTypeSymbol ClassSymbol { get; }
        public INamedTypeSymbol RequiredInterface { get; }
    }

    private readonly struct TargetMapping
    {
        public TargetMapping(ITypeSymbol targetType, INamedTypeSymbol requiredInterface)
        {
            TargetType = targetType;
            RequiredInterface = requiredInterface;
        }

        public ITypeSymbol TargetType { get; }
        public INamedTypeSymbol RequiredInterface { get; }
    }

    public static void GenerateWithCaching(
        SourceProductionContext context,
        Compilation compilation,
        ImmutableDictionary<SyntaxTree, ImmutableArray<MemberDeclarationSyntax>> membersBySyntaxTree)
    {
        var registryType = compilation.GetTypeByMetadataName("Hp2BaseMod.DataModRegistry");
        var gameDataModInterfaceType = compilation.GetTypeByMetadataName("Hp2BaseMod.GameDataInfo.Interface.IGameDataMod`1");
        if (registryType == null || gameDataModInterfaceType == null)
        {
            return;
        }

        var targetMappings = BuildTargetMappings(registryType, gameDataModInterfaceType);
        var semanticModelCache = new Dictionary<SyntaxTree, SemanticModel>(membersBySyntaxTree.Count);
        var processed = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        var processedPlugins = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        var registeredDataMods = new List<RegisteredDataModInfo>();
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

                if (InheritsFromTypeName(classSymbol, "Hp2BaseModPlugin") && processedPlugins.Add(classSymbol))
                {
                    pluginClasses.Add((classSymbol, classSyntax));
                }

                if (!processed.Add(classSymbol))
                {
                    continue;
                }

                var dataModAttribute = ExpansionAttributeReader.FindDataModAttribute(classSymbol);
                if (dataModAttribute == null)
                {
                    continue;
                }

                var targetType = ExpansionAttributeReader.GetDataModTargetType(dataModAttribute);
                var attributeLocation = dataModAttribute.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken).GetLocation()
                    ?? classSyntax.Identifier.GetLocation();

                if (targetType == null || !TryFindTargetMapping(targetType, targetMappings, out var requiredInterface))
                {
                    ExpansionGenerator.ReportDiagnostic(
                        context,
                        DiagnosticStrings.ID_DATA_MOD_INVALID_TARGET,
                        "Invalid DataMod target type",
                        DiagnosticStrings.MESSAGE_DATA_MOD_INVALID_TARGET,
                        DiagnosticSeverity.Error,
                        attributeLocation,
                        classSymbol.Name,
                        targetType?.Name ?? "<null>");
                    continue;
                }

                if (classSymbol.IsAbstract)
                {
                    ExpansionGenerator.ReportDiagnostic(
                        context,
                        DiagnosticStrings.ID_DATA_MOD_ABSTRACT,
                        "DataMod class cannot be abstract",
                        DiagnosticStrings.MESSAGE_DATA_MOD_ABSTRACT,
                        DiagnosticSeverity.Error,
                        classSyntax.Identifier.GetLocation(),
                        classSymbol.Name);
                    continue;
                }

                if (!ImplementsInterface(classSymbol, requiredInterface))
                {
                    ExpansionGenerator.ReportDiagnostic(
                        context,
                        DiagnosticStrings.ID_DATA_MOD_MISSING_INTERFACE,
                        "DataMod class missing required interface",
                        DiagnosticStrings.MESSAGE_DATA_MOD_MISSING_INTERFACE,
                        DiagnosticSeverity.Error,
                        classSyntax.Identifier.GetLocation(),
                        classSymbol.Name,
                        requiredInterface.ToDisplayString(ExpansionGenerator.TypeNameFormat),
                        targetType.Name);
                    continue;
                }

                if (!IsAccessibleFromAssembly(classSymbol))
                {
                    ExpansionGenerator.ReportDiagnostic(
                        context,
                        DiagnosticStrings.ID_DATA_MOD_INACCESSIBLE,
                        "DataMod class is inaccessible",
                        DiagnosticStrings.MESSAGE_DATA_MOD_INACCESSIBLE,
                        DiagnosticSeverity.Error,
                        classSyntax.Identifier.GetLocation(),
                        classSymbol.Name);
                    continue;
                }

                if (!HasAccessibleParameterlessConstructor(classSymbol))
                {
                    ExpansionGenerator.ReportDiagnostic(
                        context,
                        DiagnosticStrings.ID_DATA_MOD_NO_CTOR,
                        "DataMod class requires accessible parameterless constructor",
                        DiagnosticStrings.MESSAGE_DATA_MOD_NO_CTOR,
                        DiagnosticSeverity.Error,
                        classSyntax.Identifier.GetLocation(),
                        classSymbol.Name);
                    continue;
                }

                registeredDataMods.Add(new RegisteredDataModInfo(classSymbol, requiredInterface));
            }
        }

        if (registeredDataMods.Count == 0)
        {
            return;
        }

        registeredDataMods.Sort((a, b) => string.CompareOrdinal(
            a.ClassSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            b.ClassSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));

        foreach (var (pluginSymbol, pluginSyntax) in pluginClasses)
        {
            if (!ExpansionGenerator.IsPartialClass(pluginSyntax))
            {
                ExpansionGenerator.ReportDiagnostic(
                    context,
                    DiagnosticStrings.ID_CLASS_NOT_PARTIAL_DATA_MOD,
                    "Plugin class must be partial",
                    DiagnosticStrings.MESSAGE_CLASS_NOT_PARTIAL_DATA_MOD,
                    DiagnosticSeverity.Error,
                    pluginSyntax.Identifier.GetLocation(),
                    pluginSymbol.Name);
                continue;
            }

            var regSource = GeneratePluginRegistrationSource(pluginSymbol, registeredDataMods);
            var fileName = BuildFileName(pluginSymbol, ".DataMods.g.cs");
            context.AddSource(fileName, regSource);
        }
    }

    private static List<TargetMapping> BuildTargetMappings(
        INamedTypeSymbol registryType,
        INamedTypeSymbol gameDataModInterfaceType)
    {
        var mappings = new List<TargetMapping>();

        foreach (var member in registryType.GetMembers("AddDataMod"))
        {
            if (member is not IMethodSymbol method
                || method.IsStatic
                || method.DeclaredAccessibility != Accessibility.Public
                || method.Parameters.Length != 1)
            {
                continue;
            }

            if (method.Parameters[0].Type is not INamedTypeSymbol paramType)
            {
                continue;
            }

            ITypeSymbol targetType = null;
            if (SymbolEqualityComparer.Default.Equals(paramType.OriginalDefinition, gameDataModInterfaceType))
            {
                targetType = paramType.TypeArguments[0];
            }
            else
            {
                foreach (var iface in paramType.AllInterfaces)
                {
                    if (SymbolEqualityComparer.Default.Equals(iface.OriginalDefinition, gameDataModInterfaceType))
                    {
                        targetType = iface.TypeArguments[0];
                        break;
                    }
                }
            }

            if (targetType != null)
            {
                mappings.Add(new TargetMapping(targetType, paramType));
            }
        }

        return mappings;
    }

    private static bool TryFindTargetMapping(
        ITypeSymbol targetType,
        List<TargetMapping> mappings,
        out INamedTypeSymbol requiredInterface)
    {
        foreach (var mapping in mappings)
        {
            if (SymbolEqualityComparer.Default.Equals(targetType, mapping.TargetType))
            {
                requiredInterface = mapping.RequiredInterface;
                return true;
            }
        }

        requiredInterface = null;
        return false;
    }

    private static bool ImplementsInterface(INamedTypeSymbol classSymbol, INamedTypeSymbol requiredInterface)
    {
        return classSymbol.AllInterfaces.Any(i => SymbolEqualityComparer.Default.Equals(i, requiredInterface));
    }

    private static bool IsAccessibleFromAssembly(INamedTypeSymbol classSymbol)
    {
        var current = classSymbol;
        while (current != null)
        {
            if (current.DeclaredAccessibility != Accessibility.Public
                && current.DeclaredAccessibility != Accessibility.Internal
                && current.DeclaredAccessibility != Accessibility.ProtectedOrInternal)
            {
                return false;
            }

            current = current.ContainingType;
        }

        return true;
    }

    private static bool HasAccessibleParameterlessConstructor(INamedTypeSymbol classSymbol)
    {
        foreach (var ctor in classSymbol.InstanceConstructors)
        {
            if (ctor.Parameters.Length != 0)
            {
                continue;
            }

            if (ctor.DeclaredAccessibility == Accessibility.Public
                || ctor.DeclaredAccessibility == Accessibility.Internal
                || ctor.DeclaredAccessibility == Accessibility.ProtectedOrInternal)
            {
                return true;
            }
        }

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

    private static string GeneratePluginRegistrationSource(
        INamedTypeSymbol pluginSymbol,
        List<RegisteredDataModInfo> dataMods)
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
        sb.Append(indent).AppendLine("    /// Registers all [DataMod]-decorated data mods with ModInterface.DataMod.");
        sb.Append(indent).AppendLine("    /// Called automatically by Hp2BaseModPlugin during PreDataMods.");
        sb.Append(indent).AppendLine("    /// </summary>");
        sb.Append(indent).AppendLine("    protected override void RegisterDataMods()");
        sb.Append(indent).AppendLine("    {");

        foreach (var info in dataMods)
        {
            var classFqn = info.ClassSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var ifaceFqn = info.RequiredInterface.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            sb.Append(indent).Append("        global::Hp2BaseMod.ModInterface.DataMod.AddDataMod((").Append(ifaceFqn).Append(")new ").Append(classFqn).AppendLine("());");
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
