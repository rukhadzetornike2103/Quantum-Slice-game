using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace QS.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class SceneManagerAnalyzer : DiagnosticAnalyzer
    {
        public const string DiagnosticId = "QSA001";
        private static readonly string[] AllowedCallers =
        {
            "QuantumSlice.Core.QS_Bootstrap",
            "QuantumSlice.Core.QS_SceneEntry",
            "QuantumSlice.Core.QS_GameManager"
        };

        private static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            DiagnosticId,
            "Restricted SceneManager usage",
            "SceneManager calls are restricted to core entry classes; use QS_SceneLoader or update the whitelist.",
            "Usage",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
        }

        private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
        {
            var invocation = (InvocationExpressionSyntax)context.Node;
            var symbolInfo = context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken);
            if (symbolInfo.Symbol is not IMethodSymbol methodSymbol)
            {
                return;
            }

            var containingType = methodSymbol.ContainingType;
            if (containingType == null || containingType.ToDisplayString() != "UnityEngine.SceneManagement.SceneManager")
            {
                return;
            }

            var callerType = context.ContainingSymbol?.ContainingType?.ToDisplayString() ?? string.Empty;
            foreach (var allowed in AllowedCallers)
            {
                if (callerType == allowed)
                {
                    return;
                }
            }

            var diagnostic = Diagnostic.Create(Rule, invocation.GetLocation());
            context.ReportDiagnostic(diagnostic);
        }
    }
}
