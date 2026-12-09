#region Purpose
// Global usings shared by every file in the analyzers project.
#endregion

#region Design
// - InternalsVisibleTo grants the TimeWarp.Nuru.Build MSBuild task project access to the internal extractors.
#endregion

global using ICSharpCode.Decompiler;
global using ICSharpCode.Decompiler.CSharp;
global using ICSharpCode.Decompiler.Metadata;
global using Microsoft.CodeAnalysis;
global using Microsoft.CodeAnalysis.CSharp;
global using Microsoft.CodeAnalysis.CSharp.Syntax;
global using Microsoft.CodeAnalysis.Diagnostics;
global using Microsoft.CodeAnalysis.Operations;
global using Microsoft.CodeAnalysis.Text;
global using System;
global using System.Collections;
global using System.Collections.Concurrent;
global using System.Collections.Generic;
global using System.Collections.Immutable;
global using System.Globalization;
global using System.Linq;
global using System.Reflection.Metadata;
global using System.Reflection.Metadata.Ecma335;
global using System.Reflection.PortableExecutable;
global using System.Runtime.CompilerServices;
global using System.Text.RegularExpressions;
global using System.Threading;
global using System.Threading.Tasks;
global using TimeWarp.Nuru;
global using TimeWarp.Nuru.Generators;
global using TimeWarp.Nuru.Validation;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("TimeWarp.Nuru.Build")]
