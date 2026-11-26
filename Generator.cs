using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CodeGenerator
{
    internal class clsCompilationUnit
    {
        private CompilationUnitSyntax _compilation;
        public clsCompilationUnit() 
        {
            _compilation = SyntaxFactory.CompilationUnit();
        }
        public void AddBasicUsingDirective()
        {
            string[] arrNamespacesRequired = { "System" , "System.Data",
                "System.Linq" , "System.Threading.Tasks"
            };

            foreach (string str in arrNamespacesRequired)
            {
                _compilation = _compilation.WithUsings(
                    _compilation.Usings.Add(SyntaxFactory.UsingDirective(SyntaxFactory.ParseName(str))));
            }
        }
        public string GetFullString()
        {
            return _compilation.NormalizeWhitespace(elasticTrivia: true).ToFullString();
        }
        public void AddMember(MemberDeclarationSyntax Member)
        {
            _compilation = _compilation.AddMembers(Member);
        }
        public void AddUingDirective(UsingDirectiveSyntax Using)
        {
            _compilation = _compilation.WithUsings(_compilation.Usings.Add(Using));
        }
        public void AddUingDirective(string UsingClause)
        {
            UsingDirectiveSyntax Using = SyntaxFactory.UsingDirective(SyntaxFactory.ParseTypeName(UsingClause));
            _compilation = _compilation.WithUsings(_compilation.Usings.Add(Using));
        }
    }
    internal class clsNamespaceGenerator
    {
        public NamespaceDeclarationSyntax namespaceDeclaration { get; set; }
        public clsNamespaceGenerator(string namespaceName)
        {
            this.namespaceDeclaration = SyntaxFactory.
                NamespaceDeclaration(SyntaxFactory.ParseName(namespaceName));
        }
        public void AddClass(MemberDeclarationSyntax cls)
        {
            namespaceDeclaration = namespaceDeclaration.AddMembers(cls);
        }
    }
    internal static class clsGenerator
    {
        public static void Generate(clsNamespaceGenerator Namespace, string Path)
        {
            clsCompilationUnit CompilationUnit = new clsCompilationUnit();
            CompilationUnit.AddBasicUsingDirective();
            CompilationUnit.AddMember(Namespace.namespaceDeclaration);
            File.WriteAllText(Path, CompilationUnit.GetFullString());
        }
    }
}
