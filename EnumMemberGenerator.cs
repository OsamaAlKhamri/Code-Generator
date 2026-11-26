using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeGenerator
{
    internal class clsEnumMemberGenerator
    { 
        public EnumMemberDeclarationSyntax EnumMemberDeclaration { get; }
        public clsEnumMemberGenerator(string Identifier, dynamic value = null)
        {
            EnumMemberDeclaration = SyntaxFactory.EnumMemberDeclaration(Identifier);
            if(value != null)
            {
                EnumMemberDeclaration = EnumMemberDeclaration.WithEqualsValue(SyntaxFactory.Literal(value));
            }
        }
    }
}
