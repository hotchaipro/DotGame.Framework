// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace DotGame.Analyzers;

/// <summary>
/// Reports <c>Shader.GetParameter&lt;T&gt;</c> with a type no shader parameter can have (DG0008), which
/// would throw when it runs.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ShaderParameterTypeAnalyzer : DiagnosticAnalyzer
{
    private const string ShaderTypeName = "DotGame.Framework.Graphics.Shader";

    private static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
        id: "DG0008",
        title: "A shader parameter can't have this type",
        messageFormat: "A shader parameter can't be a '{0}': use float, int, Vector2 or Vector4",
        category: "DotGame.Usage",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Shader.GetParameter gives parameters of type float, int, Vector2 and Vector4, for the shader's float, int, float2 and float4. It throws for any other type.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(
        AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(operation =>
        {
            // A method group counts too: it's a call to be made later
            var method = operation.Operation is IInvocationOperation invocation
                ? invocation.TargetMethod
                : ((IMethodReferenceOperation)operation.Operation).Method;

            if ((method.Name == "GetParameter")
                && (method.TypeArguments.Length == 1)
                && (method.ContainingType.ToDisplayString() == ShaderTypeName)
                && !IsSupported(method.TypeArguments[0]))
            {
                operation.ReportDiagnostic(Diagnostic.Create(
                    Rule,
                    operation.Operation.Syntax.GetLocation(),
                    method.TypeArguments[0].ToDisplayString()));
            }
        }, OperationKind.Invocation, OperationKind.MethodReference);
    }

    // A type parameter, as in a game's own generic method, is known only when it runs
    private static bool IsSupported(
        ITypeSymbol type)
    {
        return (type.TypeKind == TypeKind.TypeParameter)
            || (type.SpecialType == SpecialType.System_Single)
            || (type.SpecialType == SpecialType.System_Int32)
            || (type.ToDisplayString() is "System.Numerics.Vector2" or "System.Numerics.Vector4");
    }
}
