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
    internal class clsMethodGenerator
    {
        public MethodDeclarationSyntax Method;
        public clsMethodGenerator(string Name, string ReturnType, SyntaxKind[] Kinds)
        {
            Method = SyntaxFactory.MethodDeclaration(SyntaxFactory.ParseTypeName(ReturnType), Name);

            foreach(SyntaxKind Kind in Kinds)
            {
                Method = Method.AddModifiers(SyntaxFactory.Token(Kind));
            }
        }
        public void Body(string Body)
        {
            Method = Method.WithBody(SyntaxFactory.Block(SyntaxFactory.
                ParseStatement(Body).NormalizeWhitespace()));
        }
        public void AddBlock(string Block)
        {
            Method = Method.AddBodyStatements(SyntaxFactory.Block(SyntaxFactory.
                ParseStatement(Block).NormalizeWhitespace()));
        }
        public void AddStatement(string Statement)
        {
            Method = Method.AddBodyStatements(SyntaxFactory.
                ParseStatement(Statement).NormalizeWhitespace());
        }
        public void AddParameter(ParameterSyntax Parameter)
        {
            Method = Method.WithParameterList(Method.ParameterList.AddParameters(Parameter).NormalizeWhitespace());
        }
    }
}
