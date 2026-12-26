#region Purpose
// Reads `ApplyProfile<T>()` and `.Apply(new X(...))` into the equatable profile model.
#endregion
#region Design
// ApplyProfile and each Apply can reach the same constraint, so CM019 is reported once per declaration.
// The generator cannot run the stereotype record, so it reads the expression. The argument of Apply must
// be an object creation, `new X(...)`, with no initializer. Its arguments come from the bound
// IObjectCreationOperation, which resolves positional and named arguments to parameters and marks an
// omitted one ArgumentKind.DefaultValue. It lists the given arguments before the omitted ones, so the tags
// are sorted back into parameter order. That default is IParameterSymbol.ExplicitDefaultValue, which is
// metadata, so a stereotype from a referenced assembly reads the same as one in this compilation.
// An explicit argument must have a constant value after conversion to the parameter type. A conversion to
// a nullable value type (`int? Size`, `Persistence? Mode`) has no constant of its own, so the operand's
// constant is read and converted to the underlying type, as the compiler stores an omitted default.
// An enum constant arrives as the underlying integer. It is mapped back to the member whose constant
// equals it; a value with no member stays a number.
// The type argument of ApplyProfile and the type of `new X(...)` are bound on their own, so they still
// resolve when an earlier call in the chain fails overload resolution (an operation condition names a
// record this generator has not emitted yet).
// CM015 covers every way a tag cannot be read: Apply's argument is not `new X(...)`, the record does not
// derive Stereotype or is abstract, a required tag is missing, an argument does not convert, a value is
// not constant, or a tag's type cannot hold a constant. A constructor that does not bind is reported by
// the missing required tags it can name, or else as a mistyped tag.
// Metaclasses come from [Extends] on the record and its base records; a profile's extensions come only
// from the attribute each nested stereotype declares itself (an inherited isRequired is not doubled).
//
// ReadProfile:
// Reads `ApplyProfile<T>()`, or reports CM010 when the type argument does not bind.
//
// ReadApply:
// Reads `.Apply(new X(...))`, or reports CM015.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static class ProfileInterpreter
{
  private const string RamaniClassesNamespace = "TimeWarp.Ramani.Classes";

  public static ClassModelProfile? ReadProfile
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    List<DiagnosticInfo> diagnostics,
    CancellationToken cancellationToken
  )
  {
    TypeSyntax? profileTypeSyntax = callInvocationExpressionSyntax.Expression is MemberAccessExpressionSyntax { Name: GenericNameSyntax genericNameSyntax }
      && genericNameSyntax.TypeArgumentList.Arguments.Count == 1
        ? genericNameSyntax.TypeArgumentList.Arguments[0]
        : null;
    if (profileTypeSyntax is null
      || semanticModel.GetTypeInfo(profileTypeSyntax, cancellationToken).Type is not INamedTypeSymbol profileNamedTypeSymbol
      || profileNamedTypeSymbol.TypeKind == TypeKind.Error
      || !DerivesFrom(profileNamedTypeSymbol, "Profile"))
    {
      diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor,
          LocationInfo.From((SyntaxNode?)profileTypeSyntax ?? callInvocationExpressionSyntax),
          "ApplyProfile needs one type argument that derives TimeWarp.Ramani.Classes.Profile"
        )
      );
      return null;
    }

    string name = profileNamedTypeSymbol.Name;
    foreach (AttributeData attributeData in profileNamedTypeSymbol.GetAttributes())
    {
      if (IsRamaniType(attributeData.AttributeClass, "ProfileAttribute")
        && attributeData.ConstructorArguments.Length == 1
        && attributeData.ConstructorArguments[0].Value is string profileName
        && profileName.Length > 0)
      {
        name = profileName;
      }
    }

    List<ClassModelExtension> extensions = [];
    foreach (INamedTypeSymbol stereotypeNamedTypeSymbol in profileNamedTypeSymbol.GetTypeMembers())
    {
      if (stereotypeNamedTypeSymbol.DeclaredAccessibility != Accessibility.Public || !DerivesFrom(stereotypeNamedTypeSymbol, "Stereotype"))
      {
        continue;
      }

      CheckConstraints(stereotypeNamedTypeSymbol, diagnostics);
      foreach ((string metaclass, bool isRequired) in Extends(stereotypeNamedTypeSymbol))
      {
        extensions.Add(new ClassModelExtension(stereotypeNamedTypeSymbol.ToDisplayString(), stereotypeNamedTypeSymbol.Name, metaclass, isRequired));
      }
    }

    return new ClassModelProfile(profileNamedTypeSymbol.ToDisplayString(), name, new EquatableArray<ClassModelExtension>(extensions.ToImmutableArray()));
  }

  public static ClassModelStereotype? ReadApply
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    List<DiagnosticInfo> diagnostics,
    CancellationToken cancellationToken
  )
  {
    LocationInfo locationInfo = LocationInfo.From(callInvocationExpressionSyntax);
    LocationInfo argumentLocationInfo = callInvocationExpressionSyntax.ArgumentList.Arguments.Count == 1
      ? LocationInfo.From(callInvocationExpressionSyntax.ArgumentList.Arguments[0])
      : locationInfo;
    if (callInvocationExpressionSyntax.ArgumentList.Arguments.Count != 1
      || Unwrap(callInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression) is not ObjectCreationExpressionSyntax objectCreationExpressionSyntax)
    {
      Report(diagnostics, argumentLocationInfo, "Apply takes one `new X(...)` argument, so the generator can read the tags");
      return null;
    }

    if (objectCreationExpressionSyntax.Initializer is not null)
    {
      Report(diagnostics, argumentLocationInfo, "an object initializer on a stereotype is not read; pass every tag as a constructor argument");
      return null;
    }

    if (semanticModel.GetTypeInfo(objectCreationExpressionSyntax, cancellationToken).Type is not INamedTypeSymbol stereotypeNamedTypeSymbol
      || stereotypeNamedTypeSymbol.TypeKind == TypeKind.Error
      || !DerivesFrom(stereotypeNamedTypeSymbol, "Stereotype"))
    {
      Report(diagnostics, argumentLocationInfo, "'" + objectCreationExpressionSyntax.Type + "' is not a record that derives TimeWarp.Ramani.Classes.Stereotype");
      return null;
    }

    string stereotypeName = stereotypeNamedTypeSymbol.Name;
    if (stereotypeNamedTypeSymbol.IsAbstract)
    {
      Report(diagnostics, argumentLocationInfo, "«" + stereotypeName + "» is abstract; apply one of its specializations");
      return null;
    }

    if (semanticModel.GetOperation(objectCreationExpressionSyntax, cancellationToken) is not IObjectCreationOperation { Constructor: IMethodSymbol } objectCreationOperation)
    {
      Report(diagnostics, argumentLocationInfo, Unbound(stereotypeNamedTypeSymbol, objectCreationExpressionSyntax));
      return null;
    }

    List<ClassModelTag> tags = [];
    bool readable = true;
    foreach (IArgumentOperation argumentOperation in objectCreationOperation.Arguments.OrderBy(static argumentOperation => argumentOperation.Parameter?.Ordinal ?? int.MaxValue))
    {
      if (ReadTag(argumentOperation, stereotypeName, LocationInfo.From(argumentOperation.Syntax.GetLocation()), diagnostics) is ClassModelTag classModelTag)
      {
        tags.Add(classModelTag);
      }
      else
      {
        readable = false;
      }
    }

    if (!readable)
    {
      return null;
    }

    INamedTypeSymbol? containingNamedTypeSymbol = stereotypeNamedTypeSymbol.ContainingType;
    string? profileTypeName = containingNamedTypeSymbol is not null && DerivesFrom(containingNamedTypeSymbol, "Profile")
      ? containingNamedTypeSymbol.ToDisplayString()
      : null;
    List<string> metaclasses = [];
    List<string> generals = [];
    for (INamedTypeSymbol? namedTypeSymbol = stereotypeNamedTypeSymbol; namedTypeSymbol is not null && !IsRamaniType(namedTypeSymbol, "Stereotype"); namedTypeSymbol = namedTypeSymbol.BaseType)
    {
      CheckConstraints(namedTypeSymbol, diagnostics);
      generals.Add(namedTypeSymbol.ToDisplayString());
      foreach ((string metaclass, bool _) in Extends(namedTypeSymbol))
      {
        if (!metaclasses.Contains(metaclass))
        {
          metaclasses.Add(metaclass);
        }
      }
    }

    return new ClassModelStereotype
    (
      stereotypeNamedTypeSymbol.ToDisplayString(),
      stereotypeName,
      profileTypeName,
      new EquatableArray<string>(metaclasses.ToImmutableArray()),
      new EquatableArray<string>(generals.ToImmutableArray()),
      new EquatableArray<ClassModelTag>(tags.ToImmutableArray()),
      locationInfo
    );
  }

  private static ClassModelTag? ReadTag(IArgumentOperation argumentOperation, string stereotypeName, LocationInfo locationInfo, List<DiagnosticInfo> diagnostics)
  {
    if (argumentOperation.Parameter is not IParameterSymbol parameterSymbol)
    {
      Report(diagnostics, locationInfo, "«" + stereotypeName + "» has an argument that matches no tag");
      return null;
    }

    string tag = "tag '" + parameterSymbol.Name + "' of «" + stereotypeName + "»";
    ITypeSymbol tagTypeSymbol = parameterSymbol.Type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullableNamedTypeSymbol
      ? nullableNamedTypeSymbol.TypeArguments[0]
      : parameterSymbol.Type;
    if (!CanHoldConstant(tagTypeSymbol) || argumentOperation.ArgumentKind == ArgumentKind.ParamArray)
    {
      Report(diagnostics, locationInfo, tag + " has type '" + parameterSymbol.Type.ToDisplayString() + "', which cannot hold a compile-time constant");
      return null;
    }

    object? value;
    bool isDefault;
    if (argumentOperation.ArgumentKind == ArgumentKind.DefaultValue)
    {
      value = parameterSymbol.HasExplicitDefaultValue ? parameterSymbol.ExplicitDefaultValue : null;
      isDefault = true;
    }
    else
    {
      Optional<object?> constantOptional = Constant(argumentOperation.Value, tagTypeSymbol);
      if (!constantOptional.HasValue)
      {
        Report(diagnostics, locationInfo, tag + " must be a compile-time constant");
        return null;
      }

      value = constantOptional.Value;
      isDefault = parameterSymbol.HasExplicitDefaultValue && Equals(value, parameterSymbol.ExplicitDefaultValue);
    }

    bool isEnum = tagTypeSymbol.TypeKind == TypeKind.Enum;
    if (isEnum && value is not null)
    {
      value = EnumMember(tagTypeSymbol, value);
    }

    return new ClassModelTag(parameterSymbol.Name, parameterSymbol.Type.ToDisplayString(), isEnum, value, isDefault);
  }

  private static Optional<object?> Constant(IOperation valueOperation, ITypeSymbol tagTypeSymbol)
  {
    if (valueOperation.ConstantValue.HasValue)
    {
      return valueOperation.ConstantValue;
    }

    if (valueOperation is not IConversionOperation { Type: INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } } conversionOperation)
    {
      return default;
    }

    IOperation operandOperation = conversionOperation.Operand;
    Optional<object?> operandOptional = operandOperation.ConstantValue;
    if (!operandOptional.HasValue)
    {
      return default;
    }

    if (operandOptional.Value is null)
    {
      return new Optional<object?>(null);
    }

    ITypeSymbol underlyingTypeSymbol = tagTypeSymbol is INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: INamedTypeSymbol enumUnderlyingNamedTypeSymbol }
      ? enumUnderlyingNamedTypeSymbol
      : tagTypeSymbol;
    return Coerce(operandOptional.Value, underlyingTypeSymbol.SpecialType) is object coerced
      ? new Optional<object?>(coerced)
      : default;
  }

  private static object? Coerce(object value, SpecialType specialType)
  {
    try
    {
      return specialType switch
      {
        SpecialType.System_Boolean => value as bool?,
        SpecialType.System_Char => value as char?,
        SpecialType.System_SByte => Convert.ToSByte(value, System.Globalization.CultureInfo.InvariantCulture),
        SpecialType.System_Byte => Convert.ToByte(value, System.Globalization.CultureInfo.InvariantCulture),
        SpecialType.System_Int16 => Convert.ToInt16(value, System.Globalization.CultureInfo.InvariantCulture),
        SpecialType.System_UInt16 => Convert.ToUInt16(value, System.Globalization.CultureInfo.InvariantCulture),
        SpecialType.System_Int32 => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture),
        SpecialType.System_UInt32 => Convert.ToUInt32(value, System.Globalization.CultureInfo.InvariantCulture),
        SpecialType.System_Int64 => Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture),
        SpecialType.System_UInt64 => Convert.ToUInt64(value, System.Globalization.CultureInfo.InvariantCulture),
        SpecialType.System_Single => Convert.ToSingle(value, System.Globalization.CultureInfo.InvariantCulture),
        SpecialType.System_Double => Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture),
        SpecialType.System_Decimal => Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture),
        _ => null,
      };
    }
    catch (Exception exception) when (exception is InvalidCastException or OverflowException or FormatException)
    {
      return null;
    }
  }

  private static string Unbound(INamedTypeSymbol stereotypeNamedTypeSymbol, ObjectCreationExpressionSyntax objectCreationExpressionSyntax)
  {
    IMethodSymbol? primaryMethodSymbol = null;
    foreach (IMethodSymbol constructorMethodSymbol in stereotypeNamedTypeSymbol.InstanceConstructors)
    {
      if (constructorMethodSymbol.DeclaredAccessibility == Accessibility.Public
        && (primaryMethodSymbol is null || constructorMethodSymbol.Parameters.Length > primaryMethodSymbol.Parameters.Length))
      {
        primaryMethodSymbol = constructorMethodSymbol;
      }
    }

    SeparatedSyntaxList<ArgumentSyntax> argumentSeparatedSyntaxList = objectCreationExpressionSyntax.ArgumentList?.Arguments ?? default;
    List<string> missing = [];
    if (primaryMethodSymbol is not null)
    {
      int positional = 0;
      HashSet<string> named = new(StringComparer.Ordinal);
      foreach (ArgumentSyntax argumentSyntax in argumentSeparatedSyntaxList)
      {
        if (argumentSyntax.NameColon is NameColonSyntax nameColonSyntax)
        {
          named.Add(nameColonSyntax.Name.Identifier.ValueText);
        }
        else
        {
          positional++;
        }
      }

      for (int index = 0; index < primaryMethodSymbol.Parameters.Length; index++)
      {
        IParameterSymbol parameterSymbol = primaryMethodSymbol.Parameters[index];
        if (!parameterSymbol.HasExplicitDefaultValue && index >= positional && !named.Contains(parameterSymbol.Name))
        {
          missing.Add("'" + parameterSymbol.Name + "'");
        }
      }
    }

    return missing.Count > 0
      ? "«" + stereotypeNamedTypeSymbol.Name + "» is missing required tag " + string.Join(", ", missing)
      : "the arguments of «" + stereotypeNamedTypeSymbol.Name + "» do not match its tags (a tag has the wrong type or name)";
  }

  private static object EnumMember(ITypeSymbol enumTypeSymbol, object value)
  {
    foreach (ISymbol memberSymbol in enumTypeSymbol.GetMembers())
    {
      if (memberSymbol is IFieldSymbol { HasConstantValue: true } fieldSymbol && Equals(fieldSymbol.ConstantValue, value))
      {
        return fieldSymbol.Name;
      }
    }

    return value;
  }

  private static bool CanHoldConstant(ITypeSymbol typeSymbol) =>
    typeSymbol.TypeKind == TypeKind.Enum
    || typeSymbol.SpecialType is SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_String
      or SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16
      or SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64
      or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal;

  private static IEnumerable<(string Metaclass, bool IsRequired)> Extends(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes())
    {
      if (!IsRamaniType(attributeData.AttributeClass, "ExtendsAttribute") || attributeData.ConstructorArguments.Length != 1)
      {
        continue;
      }

      TypedConstant metaclassTypedConstant = attributeData.ConstructorArguments[0];
      string metaclass = metaclassTypedConstant.Type is ITypeSymbol metaclassTypeSymbol && metaclassTypedConstant.Value is object raw
        ? EnumMember(metaclassTypeSymbol, raw).ToString() ?? string.Empty
        : string.Empty;
      bool isRequired = false;
      foreach (KeyValuePair<string, TypedConstant> namedArgumentKeyValuePair in attributeData.NamedArguments)
      {
        if (namedArgumentKeyValuePair.Key == "IsRequired" && namedArgumentKeyValuePair.Value.Value is bool required)
        {
          isRequired = required;
        }
      }

      yield return (metaclass, isRequired);
    }
  }

  private static void CheckConstraints(INamedTypeSymbol stereotypeNamedTypeSymbol, List<DiagnosticInfo> diagnostics)
  {
    foreach (IMethodSymbol methodSymbol in stereotypeNamedTypeSymbol.GetMembers().OfType<IMethodSymbol>())
    {
      if ((methodSymbol.IsStatic && methodSymbol.DeclaredAccessibility == Accessibility.Public)
        || !methodSymbol.GetAttributes().Any(static attributeData => IsRamaniType(attributeData.AttributeClass, "StereotypeConstraintAttribute")))
      {
        continue;
      }

      DiagnosticInfo diagnosticInfo = DiagnosticInfo.Create
      (
        ClassModelDiagnostics.ConstraintMethodDiagnosticDescriptor,
        LocationInfo.From(methodSymbol.Locations.FirstOrDefault() ?? Location.None),
        methodSymbol.ToDisplayString()
      );
      if (!diagnostics.Contains(diagnosticInfo))
      {
        diagnostics.Add(diagnosticInfo);
      }
    }
  }

  private static bool DerivesFrom(INamedTypeSymbol namedTypeSymbol, string baseName)
  {
    for (INamedTypeSymbol? baseNamedTypeSymbol = namedTypeSymbol.BaseType; baseNamedTypeSymbol is not null; baseNamedTypeSymbol = baseNamedTypeSymbol.BaseType)
    {
      if (IsRamaniType(baseNamedTypeSymbol, baseName))
      {
        return true;
      }
    }

    return false;
  }

  private static bool IsRamaniType(INamedTypeSymbol? namedTypeSymbol, string name) =>
    namedTypeSymbol is not null
    && namedTypeSymbol.Name == name
    && namedTypeSymbol.ContainingType is null
    && namedTypeSymbol.ContainingNamespace.ToDisplayString() == RamaniClassesNamespace;

  private static ExpressionSyntax Unwrap(ExpressionSyntax expressionSyntax)
  {
    while (expressionSyntax is ParenthesizedExpressionSyntax parenthesizedExpressionSyntax)
    {
      expressionSyntax = parenthesizedExpressionSyntax.Expression;
    }

    return expressionSyntax;
  }

  private static void Report(List<DiagnosticInfo> diagnostics, LocationInfo locationInfo, string detail) =>
    diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.TagDiagnosticDescriptor, locationInfo, detail));
}
