// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

// System
global using System;
global using System.Collections.Generic;
global using System.Collections.Immutable;
global using System.Composition;
global using System.Text;
global using System.Threading;
global using System.Threading.Tasks;

// Microsoft
global using Microsoft.CodeAnalysis;
global using Microsoft.CodeAnalysis.CodeActions;
global using Microsoft.CodeAnalysis.CodeFixes;
global using Microsoft.CodeAnalysis.CSharp;
global using Microsoft.CodeAnalysis.CSharp.Syntax;
global using Microsoft.CodeAnalysis.Diagnostics;
global using Microsoft.CodeAnalysis.Text;

// Internal
global using CSharpStyleChecker.CodeFixes.Helpers;
