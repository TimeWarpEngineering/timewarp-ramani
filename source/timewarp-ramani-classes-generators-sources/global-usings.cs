#region Purpose
// Global usings for the class-model reader source. TimeWarp.Ramani.Classes.Generators.Sources ships
// this file with the rest of the reader, so the reader compiles in a consumer generator that declares
// none of them, and ClassModelGenerator compiles it too. A consumer that declares the same global usings
// gets no diagnostic for the repeat.
#endregion

global using System;
global using System.Collections;
global using System.Collections.Generic;
global using System.Collections.Immutable;
global using System.Linq;
global using System.Text;
global using System.Threading;
global using Microsoft.CodeAnalysis;
global using Microsoft.CodeAnalysis.CSharp;
global using Microsoft.CodeAnalysis.CSharp.Syntax;
global using Microsoft.CodeAnalysis.Text;
global using Microsoft.CodeAnalysis.Operations;
global using TimeWarp.Ramani.Classes;
