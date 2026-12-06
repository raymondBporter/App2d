using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using System.Collections.Immutable;

namespace App2d.Analyzers;

/// <summary>Keep geometry validation at the factory or explicit validation boundary.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ShapeConstructionAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "APP2D001";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        "Construct geometry through its validated factory",
        "Use {0}.Create (or .Validated()) to construct and validate this geometry",
        "Usage",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Raw constructors bypass validation. Use the type's Create factory or .Validated() for finite inputs.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeCreation, OperationKind.ObjectCreation);
    }

    private static void AnalyzeCreation(OperationAnalysisContext context)
    {
        var creation = (IObjectCreationOperation)context.Operation;
        if (creation.Type is not INamedTypeSymbol shape || !GeometrySymbols.IsBuiltInGeometry(shape, context.Compilation))
        {
            return;
        }

        IOperation parent = creation;
        while (parent.Parent is IConversionOperation or IArgumentOperation)
        {
            parent = parent.Parent;
        }
        if (parent.Parent is IInvocationOperation validation &&
            validation.TargetMethod.Name == "Validated" &&
            validation.TargetMethod.ContainingType.ToDisplayString() == GeometrySymbols.ValidationTypeName)
        {
            return;
        }

        // Only the geometry implementation itself may invoke its raw constructor unchecked.
        for (var owner = context.ContainingSymbol.ContainingType; owner is not null; owner = owner.ContainingType)
        {
            if (SymbolEqualityComparer.Default.Equals(owner.OriginalDefinition, shape.OriginalDefinition))
            {
                return;
            }
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, creation.Syntax.GetLocation(), shape.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
    }
}

internal static class GeometrySymbols
{
    public const string ValidationTypeName = "App2d.Core.Geometry.GeometryValidation2D";
    public const string ValidatableTypeName = "App2d.Core.Validation.IValidatable";

    public static bool IsBuiltInGeometry(INamedTypeSymbol type, Compilation compilation)
    {
        var ns = type.ContainingNamespace.ToDisplayString();
        var supported = ns switch
        {
            "App2d.Core.Geometry.Shapes" => type.Name is "Circle2D" or "Ellipse2D" or "Capsule2" or "Rectangle2D" or
                "AxisAlignedRectangle2D" or "RoundedRectangle2D" or "Triangle2D" or "ConvexPolygon2D" or
                "SimplePolygon2D" or "HalfSpace2D" or "CompositeShape2D",
            "App2d.Core.Geometry.Curves" => type.Name is "LineSegmentCurve2D" or "PolylineCurve2D" or
                "RoundedPolylineCurve2D" or "Arc2D" or "QuadraticBezier2D" or "CubicBezier2D" or "BSpline2D" or
                "NormalOffsetCurve2D",
            "App2d.Core.Geometry.Primitives" => type.MetadataName is "Rect2f" or "Rect2`2" or "Size2D" or
                "Line2D" or "Ray2D" or "Ray3D",
            "App2d.Core.Geometry.Meshes" => type.Name is "Triangle3D" or "TriangleMesh2D" or "IndexedMesh3D",
            "App2d.Core.Mathematics" => type.MetadataName == "Interval`1",
            _ => false
        };
        return supported && type.ContainingType is null && SymbolEqualityComparer.Default.Equals(
            type.OriginalDefinition, compilation.GetTypeByMetadataName(ns + "." + type.MetadataName));
    }
}
