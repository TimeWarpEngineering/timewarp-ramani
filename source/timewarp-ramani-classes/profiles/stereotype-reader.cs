#region Purpose
// Reads a profile class and an applied stereotype record into the UML model types.
#endregion
#region Design
// Reflection over the type argument only. The type parameters carry DynamicallyAccessedMembers, so the
// trimmer keeps the nested stereotypes, the primary constructor, the tag properties and the constraint
// methods the reads need. Custom attributes are read from Type, which needs no annotation.
// The applied record's runtime type must be the type argument. Apply(new X(...)) always is; a value typed
// as a general stereotype is refused, because the generator reads only `new X(...)` as well.
// The primary constructor is the public constructor whose parameters all match a public property by name,
// the longest one if several do. A record's copy constructor is protected, so it never matches. An enum
// default arrives as the underlying integer on some runtimes, so it is converted back to the enum.
//
// Profile:
// Reads a profile class: its name and the extensions its nested stereotypes declare.
//
// Apply:
// Reads an applied stereotype record: its profile, metaclasses, tagged values and constraints.
#endregion

namespace TimeWarp.Ramani.Classes;

internal static class StereotypeReader
{
  internal const DynamicallyAccessedMemberTypes StereotypeDynamicallyAccessedMemberTypes =
    DynamicallyAccessedMemberTypes.PublicConstructors
    | DynamicallyAccessedMemberTypes.PublicProperties
    | DynamicallyAccessedMemberTypes.PublicMethods;

  public static ProfileApplication Profile<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicNestedTypes)] TProfile>()
    where TProfile : Profile
  {
    Type profileType = typeof(TProfile);
    string profileName = profileType.GetCustomAttribute<ProfileAttribute>(inherit: false)?.Name ?? profileType.Name;
    List<Extension> extensions = [];
    foreach (Type nestedType in profileType.GetNestedTypes(BindingFlags.Public))
    {
      if (!nestedType.IsAssignableTo(typeof(Stereotype)))
      {
        continue;
      }

      foreach (ExtendsAttribute extendsAttribute in nestedType.GetCustomAttributes<ExtendsAttribute>(inherit: false))
      {
        extensions.Add(new Extension(nestedType.Name, nestedType, extendsAttribute.Metaclass, extendsAttribute.IsRequired));
      }
    }

    return new ProfileApplication(profileName, profileType, extensions.ToArray());
  }

  public static AppliedStereotype Apply<[DynamicallyAccessedMembers(StereotypeDynamicallyAccessedMemberTypes)] TStereotype>(TStereotype stereotype, string owner)
    where TStereotype : Stereotype
  {
    ArgumentNullException.ThrowIfNull(stereotype);
    Type stereotypeType = typeof(TStereotype);
    if (stereotype.GetType() != stereotypeType)
    {
      throw new InvalidOperationException
      (
        $"{owner}: apply «{stereotype.GetType().Name}» as new {stereotype.GetType().Name}(...), not through a value typed {stereotypeType.Name}."
      );
    }

    Type? profileType = stereotypeType.DeclaringType is Type declaringType && declaringType.IsAssignableTo(typeof(Profile)) ? declaringType : null;
    List<Metaclass> metaclasses = [];
    foreach (ExtendsAttribute extendsAttribute in stereotypeType.GetCustomAttributes<ExtendsAttribute>(inherit: true))
    {
      if (!metaclasses.Contains(extendsAttribute.Metaclass))
      {
        metaclasses.Add(extendsAttribute.Metaclass);
      }
    }

    return new AppliedStereotype(stereotype, profileType, metaclasses.ToArray(), TaggedValues(stereotype), Constraints<TStereotype>(owner));
  }

  private static TaggedValue[] TaggedValues<[DynamicallyAccessedMembers(StereotypeDynamicallyAccessedMemberTypes)] TStereotype>(TStereotype stereotype)
    where TStereotype : Stereotype
  {
    Type stereotypeType = typeof(TStereotype);
    ParameterInfo[]? primaryParameterInfos = null;
    foreach (ConstructorInfo constructorInfo in stereotypeType.GetConstructors())
    {
      ParameterInfo[] parameterInfos = constructorInfo.GetParameters();
      bool matches = Array.TrueForAll(parameterInfos, parameterInfo => TagProperty(stereotypeType, parameterInfo) is not null);
      if (matches && (primaryParameterInfos is null || parameterInfos.Length > primaryParameterInfos.Length))
      {
        primaryParameterInfos = parameterInfos;
      }
    }

    if (primaryParameterInfos is null)
    {
      return [];
    }

    TaggedValue[] taggedValues = new TaggedValue[primaryParameterInfos.Length];
    for (int index = 0; index < primaryParameterInfos.Length; index++)
    {
      ParameterInfo parameterInfo = primaryParameterInfos[index];
      object? value = TagProperty(stereotypeType, parameterInfo)!.GetValue(stereotype);
      bool isDefault = parameterInfo.HasDefaultValue && Equals(value, Default(parameterInfo));
      taggedValues[index] = new TaggedValue(parameterInfo.Name!, value, isDefault);
    }

    return taggedValues;
  }

  private static PropertyInfo? TagProperty
  (
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type stereotypeType,
    ParameterInfo parameterInfo
  )
  {
    if (parameterInfo.Name is not string name)
    {
      return null;
    }

    PropertyInfo? propertyInfo = stereotypeType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
    return propertyInfo is { CanRead: true } ? propertyInfo : null;
  }

  private static object? Default(ParameterInfo parameterInfo)
  {
    object? defaultValue = parameterInfo.DefaultValue;
    Type parameterType = Nullable.GetUnderlyingType(parameterInfo.ParameterType) ?? parameterInfo.ParameterType;
    if (defaultValue is not null && parameterType.IsEnum && defaultValue.GetType() != parameterType)
    {
      return Enum.ToObject(parameterType, defaultValue);
    }

    return defaultValue;
  }

  private static StereotypeConstraint[] Constraints<[DynamicallyAccessedMembers(StereotypeDynamicallyAccessedMemberTypes)] TStereotype>(string owner)
    where TStereotype : Stereotype
  {
    List<StereotypeConstraint> constraints = [];
    foreach (MethodInfo methodInfo in typeof(TStereotype).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
    {
      if (methodInfo.GetCustomAttribute<StereotypeConstraintAttribute>(inherit: false) is not StereotypeConstraintAttribute stereotypeConstraintAttribute)
      {
        continue;
      }

      ParameterInfo[] parameterInfos = methodInfo.GetParameters();
      if (methodInfo.ReturnType != typeof(bool)
        || parameterInfos.Length != 1
        || !parameterInfos[0].ParameterType.IsAssignableTo(typeof(IStereotypedElement)))
      {
        throw new InvalidOperationException
        (
          $"{owner}: constraint '{stereotypeConstraintAttribute.Name}' on «{typeof(TStereotype).Name}» must be public static bool {methodInfo.Name}(element), where element is ModelClass, ModelAttribute, ModelEnumeration, Association, AssociationEnd, Generalization or IStereotypedElement."
        );
      }

      constraints.Add(new StereotypeConstraint(stereotypeConstraintAttribute.Name, methodInfo));
    }

    return constraints.ToArray();
  }
}
