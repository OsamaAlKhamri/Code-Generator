using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeGenerator
{
    internal class clsPropertyGenerator
    {
        public PropertyDeclarationSyntax Property;
        public clsPropertyGenerator(string Type, string Name, SyntaxKind Kind, 
            bool isGetter = false, bool isSetter = false, dynamic Value = null)
        {
            Property = SyntaxFactory.
                PropertyDeclaration(SyntaxFactory.ParseTypeName(Type), Name).
                AddModifiers(SyntaxFactory.Token(Kind));

            if(isGetter)
            {
                SetGetter();
            }
            if(isSetter)
            {
                SetSetter();
            }
            if (Value != null)
            {
                SetValue(Value);
            }
        }
        public clsPropertyGenerator(string Type, string Name, SyntaxKind[] Kinds, 
            bool isGetter = false, bool isSetter = false, dynamic Value = null)
        {
            Property = SyntaxFactory.
                PropertyDeclaration(SyntaxFactory.ParseTypeName(Type), Name);

            foreach(SyntaxKind kind in Kinds)
            {
                Property = Property.AddModifiers(SyntaxFactory.Token(kind));
            }

            if(isGetter)
            {
                SetGetter();
            }
            if(isSetter)
            {
                SetSetter();
            }
            if(Value != null)
            {
                SetValue(Value);
            }
        }
        public void SetGetter()
        {
            Property = Property.AddAccessorListAccessors(
                SyntaxFactory.AccessorDeclaration(SyntaxKind.GetAccessorDeclaration).
                WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken)));
        }
        public void SetSetter()
        {
            Property = Property.AddAccessorListAccessors(
                SyntaxFactory.AccessorDeclaration(SyntaxKind.SetAccessorDeclaration).
                WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken)));
        }
        public void SetValue(dynamic Value)
        {
            Property = Property.WithInitializer(SyntaxFactory.
                EqualsValueClause(SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(Value))));
            Property = Property.WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken));
        }
        public void SetStatic()
        {
            Property = Property.AddModifiers(SyntaxFactory.Token(SyntaxKind.StaticKeyword));
        }

    }
}
