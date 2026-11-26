using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace CodeGenerator
{
    internal abstract class clsClassGenerator
    {
        public ClassDeclarationSyntax ClassDeclaration { get; set; }
        public clsClassGenerator(string ClassName, SyntaxKind Kind = SyntaxKind.PublicKeyword)
        {
            ClassDeclaration = SyntaxFactory.ClassDeclaration(ClassName)
            .AddModifiers(SyntaxFactory.Token(Kind));
        }
        public void SetStatic()
        {
            ClassDeclaration = ClassDeclaration.AddModifiers(SyntaxFactory.Token(SyntaxKind.StaticKeyword));
        }
        public void AddEnum(EnumDeclarationSyntax Enum)
        {
            ClassDeclaration = ClassDeclaration.AddMembers(Enum.NormalizeWhitespace());
        }
        public void AddMember(MemberDeclarationSyntax Member)
        {
            ClassDeclaration = ClassDeclaration.AddMembers(Member);
        }
        public void AddPrperty(PropertyDeclarationSyntax Property)
        {
            ClassDeclaration = ClassDeclaration.AddMembers(Property.NormalizeWhitespace());
        }
        public void AddMethod(MethodDeclarationSyntax Method)
        {
            ClassDeclaration = ClassDeclaration.AddMembers(Method.NormalizeWhitespace());
        }
    }
}
