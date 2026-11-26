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
    internal class clsParameter
    {
        public ParameterSyntax Parameter;
        public clsParameter(string Type, string Name, bool isRef = false, bool isNul = false)  
        {
            Parameter = SyntaxFactory.Parameter(SyntaxFactory.Identifier(Name));
            if (isNul && System.Type.GetType(Type).IsValueType)
            {
                Parameter = Parameter.WithType(SyntaxFactory.NullableType(SyntaxFactory.ParseTypeName(Type)));
            }
            else
            {
                Parameter = Parameter.WithType(SyntaxFactory.ParseTypeName(Type));
            }
            if (isRef)
            {
                SetReference();
            }
        }
        public clsParameter(TypeSyntax Type, SyntaxToken Name, bool isRef = false)
        {
            Parameter = SyntaxFactory.Parameter(Name).WithType(Type);
            if(isRef)
            {
                SetReference();
            }
        }
        public void DefaultValue(dynamic Value)
        {
            Parameter = Parameter.WithDefault(SyntaxFactory.
                EqualsValueClause(SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(Value))));
        }
        public void SetReference()
        {
            Parameter = Parameter.AddModifiers(SyntaxFactory.Token(SyntaxKind.RefKeyword));
        }
    }
}
