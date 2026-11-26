using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CodeGenerator
{
    internal class clsEnumGenerator
    {
        public EnumDeclarationSyntax EnumDeclaration { get; set; }
        public clsEnumGenerator(string Name, SyntaxKind Kind)
        {
            EnumDeclaration = SyntaxFactory.EnumDeclaration(SyntaxFactory.Identifier(Name)).
                AddModifiers(SyntaxFactory.Token(Kind));
        }
        public void AddMember(EnumMemberDeclarationSyntax EnumMember)
        {
            EnumDeclaration = EnumDeclaration.AddMembers(EnumMember);
        }

    }
}
