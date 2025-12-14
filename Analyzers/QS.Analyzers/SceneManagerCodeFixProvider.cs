using System;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace QS.Analyzers
{
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(SceneManagerCodeFixProvider)), Shared]
    public class SceneManagerCodeFixProvider : CodeFixProvider
    {
        public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(SceneManagerAnalyzer.DiagnosticId);

        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            if (root == null)
            {
                return;
            }

            foreach (var diagnostic in context.Diagnostics)
            {
                var node = root.FindNode(diagnostic.Location.SourceSpan);
                var invocation = node.FirstAncestorOrSelf<InvocationExpressionSyntax>();
                if (invocation == null)
                {
                    continue;
                }

                context.RegisterCodeFix(
                    CodeAction.Create(
                        "Add TODO about SceneManager usage",
                        ct => AddTodoCommentAsync(context.Document, invocation, ct),
                        nameof(SceneManagerCodeFixProvider)),
                    diagnostic);
            }
        }

        private static async Task<Document> AddTodoCommentAsync(Document document, InvocationExpressionSyntax invocation, CancellationToken cancellationToken)
        {
            var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            if (root == null)
            {
                return document;
            }

            var todoComment = SyntaxFactory.Comment("// TODO: SceneManager calls are restricted; use QS_SceneLoader or update the whitelist.");
            var trivia = invocation.GetLeadingTrivia();
            trivia = trivia.Insert(0, todoComment);
            trivia = trivia.Insert(1, SyntaxFactory.ElasticCarriageReturnLineFeed);

            var newInvocation = invocation.WithLeadingTrivia(trivia);
            var newRoot = root.ReplaceNode(invocation, newInvocation);
            return document.WithSyntaxRoot(newRoot);
        }
    }
}
