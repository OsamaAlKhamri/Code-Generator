using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;

namespace CodeGenerator
{
    internal class clsBusinessClassGenerator : clsClassGenerator
    {
        private string ClassName, DataAccessClassName, DataAccessLayerName;
        IEnumerable<DataRow> Columns;
        public clsBusinessClassGenerator(string DBName, string ClassName, SyntaxKind Kind, IEnumerable<DataRow> Columns) : base(ClassName, Kind)
        {
            DataAccessClassName = ClassName + "DataAccess";
            this.ClassName = ClassName;
            DataAccessLayerName = DBName + "DataAccessLayer";
            this.Columns = Columns;
        }
        public void GenerateAll()
        {
            GenerateAllProperties();
            GenerateEnumMode();
            GeneratePublicConstruct();
            GeneratePrivateConstruct();
            GenerateGetAll();
            AddNew();
            AddUpdate();
            _GenerateSave();

            AddFindBy(Columns.Where(row => (bool)row["isPrimary"]));
            AddDeleteBy(Columns.Where(row => (bool)row["isPrimary"]));
            AddExistsBy(Columns.Where(row => (bool)row["isPrimary"]));

            foreach (DataRow row in Columns.Where(row => (bool)row["FindBy"] && !(bool)row["IsPrimary"]))
            {
                AddFindBy((IEnumerable<DataRow>)new[] { row });
            }

            foreach (DataRow row in Columns.Where(row => (bool)row["DeleteBy"] && !(bool)row["isPrimary"]))
            {
                AddDeleteBy((IEnumerable<DataRow>)new[] { row });
            }

            foreach (DataRow row in Columns.Where(row => (bool)row["IsExists"] && !(bool)row["isPrimary"]))
            {
                AddExistsBy((IEnumerable<DataRow>)new[] { row });
            }
        }
        public void GenerateAllProperties()
        {
            foreach (DataRow row in Columns)
            {

                clsPropertyGenerator prop =
                    new clsPropertyGenerator(row["datatype"].ToString(),
                    row["name"].ToString(), SyntaxKind.PublicKeyword, true, true);

                AddMember(prop.Property);
            }
        }
        public void GenerateEnumMode()
        {
            clsEnumGenerator Enum = new clsEnumGenerator("_enMode", SyntaxKind.PrivateKeyword);
            clsEnumMemberGenerator Member = new clsEnumMemberGenerator("AddNew");
            Enum.AddMember(Member.EnumMemberDeclaration);
            Member = new clsEnumMemberGenerator("Update");
            Enum.AddMember(Member.EnumMemberDeclaration);

            AddMember(Enum.EnumDeclaration);

            clsPropertyGenerator prop = new clsPropertyGenerator("_enMode", "_Mode", SyntaxKind.PrivateKeyword, true, true);
            AddMember(prop.Property);
        }
        public void GeneratePrivateConstruct()
        {
            clsMethodGenerator Method = new clsMethodGenerator(ClassDeclaration.Identifier.ToString(), "", new[] { SyntaxKind.PrivateKeyword });

            foreach (var member in ClassDeclaration.Members)
            {
                string Statement;
                if (member is PropertyDeclarationSyntax propMember)
                {
                    if (propMember.Identifier.ToString() == "_Mode")
                    {
                        Statement = $"this.{propMember.Identifier.ToString()} = _enMode.Update;";
                    }
                    else
                    {
                        clsParameter parameter = new clsParameter(propMember.Type.ToString(), propMember.Identifier.ToString());
                        Statement = $"this.{propMember.Identifier.ToString()} = {propMember.Identifier.ToString()};";
                        Method.AddParameter(parameter.Parameter);
                    }
                    Method.AddStatement(Statement);
                }
            }
            AddMember(Method.Method);
        }
        public void GeneratePublicConstruct()
        {
            clsMethodGenerator Method = new clsMethodGenerator(ClassDeclaration.Identifier.ToString(), "", new[] { SyntaxKind.PublicKeyword });

            foreach (var member in ClassDeclaration.Members)
            {
                if (member is PropertyDeclarationSyntax propMember)
                {
                    string Statement;
                    if (propMember.Identifier.ToString() == "_Mode")
                    {
                        Statement = $"this.{propMember.Identifier.ToString()} = _enMode.AddNew;";
                    }
                    else
                    {
                        Statement = $"this.{propMember.Identifier.ToString()} = default;";
                    }

                    Method.AddStatement(Statement);
                }
            }
            AddMember(Method.Method);
        }
        private void _GenerateSave()
        {
            clsMethodGenerator Method = new clsMethodGenerator($"Save",
                "bool", new[] { SyntaxKind.PublicKeyword });

            Method.AddStatement(
                @"switch (_Mode)
                {
                    case _enMode.AddNew:
                        if (_AddNew())
                        {
                            _Mode = _enMode.Update;
                            return true;
                        }
                        return false;
                    case _enMode.Update:
                        return _Update();
                }
                return false;");

            AddMember(Method.Method);

        }
        public void AddNew()
        {
            clsMethodGenerator Method = new clsMethodGenerator(
                $"_AddNew", "bool",
                new[] { SyntaxKind.PrivateKeyword });

            IEnumerable<String> primaryIdentityNumericNames = Columns.Where(row => (bool)row["isIdentity"] && (bool)row["isPrimary"])
                .Select(row => (string)(string)row["name"]);


            if (primaryIdentityNumericNames.Count() == 1)
            {
                string Name = primaryIdentityNumericNames.ElementAt(0);
                Method.AddStatement($@"{Name} = {DataAccessClassName}.
                    AddNew({string.Join(", ", Columns.Where(row => !(bool)row["isIdentity"]).Select(row => row["name"]))});");
                Method.AddStatement($"return {Name} != -1;");
            }
            else
            {
                Method.AddStatement($@"return {DataAccessClassName}.
                    AddNew({string.Join(", ", Columns.Where(row => !(bool)row["isIdentity"]).Select(row => row["name"]))}) != -1;");
            }


            AddMember(Method.Method);
        }
        public void AddFindBy(IEnumerable<DataRow> PrimaryColumns)
        {
            clsMethodGenerator Method = new clsMethodGenerator(
                $"FindBy{string.Join("And", PrimaryColumns.Select(row => row["name"]))}", ClassName,
                new[] { SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword });

            foreach (DataRow row in PrimaryColumns)
            {
                clsParameter parameter = new clsParameter(row["datatype"].ToString(), row["name"].ToString());
                Method.AddParameter(parameter.Parameter);
            }

            foreach (DataRow row in Columns.Where(row => !PrimaryColumns.Contains(row)))
            {
                Method.AddStatement($"{row["datatype"].ToString()}");
                if ((bool)row["isNullable"] && Type.GetType(row["datatype"].ToString()).IsValueType) Method.AddStatement($"?");
                Method.AddStatement($" {row["name"].ToString()} = default;");
            }

            Method.AddStatement($@"if (
                    {DataAccessClassName}.{Method.Method.Identifier.ToString()}
                    ({string.Join(", ", PrimaryColumns.Union(Columns).Select(row => "ref " + row["name"].ToString()))}))");
            Method.AddBlock(
                $"return new {ClassName}({string.Join(", ", Columns.Select(row => row["name"].ToString()))});");
            Method.AddStatement("return null;");

            AddMember(Method.Method);
        }
        public void AddUpdate()
        {
            clsMethodGenerator Method = new clsMethodGenerator(
                $"_Update", "bool",
                new[] { SyntaxKind.PrivateKeyword });
            IEnumerable<DataRow> PrimaryColumns = Columns.Where(row => (bool)row["IsPrimary"]);

            Method.AddStatement($@"int RowsEffected = {DataAccessClassName}.Update({string.Join(", ", PrimaryColumns.Union(Columns.Where(row => !(bool)row["IsIdentity"])).
                Select(row => row["name"].ToString()))});");

            Method.AddStatement("return Convert.ToBoolean(RowsEffected);");
            AddMember(Method.Method);
        }
        public void AddDeleteBy(IEnumerable<DataRow> PrimaryColumns)
        {
            clsMethodGenerator Method = new clsMethodGenerator(
                $"DeleteBy{string.Join("And", PrimaryColumns.Select(row => row["name"]))}", "bool",
                new[] { SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword });

            foreach (DataRow row in PrimaryColumns)
            {
                clsParameter parameter = new clsParameter(row["datatype"].ToString(), row["name"].ToString());
                Method.AddParameter(parameter.Parameter);
            }

            Method.AddStatement($"int RowsEffected = {DataAccessClassName}." +
                $"{Method.Method.Identifier.ToString()}({string.Join(", ", PrimaryColumns.Select(row => row["name"]))});");

            Method.AddStatement("return Convert.ToBoolean(RowsEffected);");

            AddMember(Method.Method);
        }
        public void GenerateGetAll()
        {
            clsMethodGenerator Method = new clsMethodGenerator($"GetAll",
                "DataTable", new[] { SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword });

            Method.AddStatement($"return {DataAccessClassName}.{Method.Method.Identifier.ToString()}();");

            AddMember(Method.Method);

        }
        public void AddExistsBy(IEnumerable<DataRow> PrimaryColumns)
        {
            clsMethodGenerator Method = new clsMethodGenerator(
                $"IsExists{string.Join("And", PrimaryColumns.Select(row => row["name"]))}", "bool",
                new[] { SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword });

            foreach (DataRow row in PrimaryColumns)
            {
                clsParameter parameter = new clsParameter(row["datatype"].ToString(), row["name"].ToString());
                Method.AddParameter(parameter.Parameter);
            }
            Method.AddStatement($@"return {DataAccessClassName}.{Method.Method.Identifier.ToString()}(
                {string.Join(", ", PrimaryColumns.Select(row => row["name"]))});");
            AddMember(Method.Method);

        }
    }

}
