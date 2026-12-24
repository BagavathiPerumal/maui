namespace Microsoft.Maui.Controls.BindingSourceGen;

using static Microsoft.Maui.Controls.BindingSourceGen.UnsafeAccessorsMethodName;


public static class AccessExpressionBuilder
{
	/// <summary>
	/// Extends an expression by accessing the next part of a binding path.
	/// This is used for getter paths (reading values), not for setter assignments.
	/// </summary>
	public static string ExtendExpression(string previousExpression, IPathPart nextPart)
		=> nextPart switch
		{
			Cast { TargetType: var targetType } => $"({previousExpression} as {CastTargetName(targetType)})",
			ConditionalAccess conditionalAccess => ExtendExpression(previousExpression: $"{previousExpression}?", conditionalAccess.Part),
			IndexAccess indexAccess => $"{previousExpression}[{FormatIndex(indexAccess.Index)}]",
			MemberAccess { Kind: AccessorKind.Field, IsGetterAccessible: false } memberAccess => $"{CreateUnsafeFieldAccessorMethodName(memberAccess.MemberName)}({previousExpression})",
			MemberAccess { Kind: AccessorKind.Property, IsGetterAccessible: false } memberAccess => $"{CreateUnsafePropertyAccessorGetMethodName(memberAccess.MemberName)}({previousExpression})",
			MemberAccess memberAccess => $"{previousExpression}.{memberAccess.MemberName}",
			_ => throw new NotSupportedException($"Unsupported path part type: {nextPart.GetType()}"),
		};

	internal static string FormatIndex(object index) =>
		index switch
		{
			EnumIndex enumIndex => enumIndex.FullyQualifiedEnumValue,
			string stringIndex => Microsoft.CodeAnalysis.CSharp.SyntaxFactory.Literal(stringIndex).Text,
			char charIndex => Microsoft.CodeAnalysis.CSharp.SyntaxFactory.Literal(charIndex).Text,
			bool boolIndex => boolIndex ? "true" : "false",
			int numericIndex => Microsoft.CodeAnalysis.CSharp.SyntaxFactory.Literal(numericIndex).Text,
			uint numericIndex => Microsoft.CodeAnalysis.CSharp.SyntaxFactory.Literal(numericIndex).Text,
			long numericIndex => Microsoft.CodeAnalysis.CSharp.SyntaxFactory.Literal(numericIndex).Text,
			ulong numericIndex => Microsoft.CodeAnalysis.CSharp.SyntaxFactory.Literal(numericIndex).Text,
			float numericIndex => Microsoft.CodeAnalysis.CSharp.SyntaxFactory.Literal(numericIndex).Text,
			double numericIndex => Microsoft.CodeAnalysis.CSharp.SyntaxFactory.Literal(numericIndex).Text,
			decimal numericIndex => Microsoft.CodeAnalysis.CSharp.SyntaxFactory.Literal(numericIndex).Text,
			_ => throw new NotSupportedException($"Unsupported index type: {index.GetType()}"),
		};

	private static string CastTargetName(TypeDescription targetType)
		=> targetType.IsValueType ? $"{targetType.GlobalName}?" : targetType.GlobalName;
}
