using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections;
using System.Data.Common;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis;

namespace CodeGenerator
{
    internal class clsDataAccessClassGenerator : clsClassGenerator
    {
        private string TableName, DBName;
        IEnumerable<DataRow> Columns;
        public clsDataAccessClassGenerator(string DBName, string ClassName,
            SyntaxKind Kind, IEnumerable<DataRow> Columns, string prefix = "", string suffix = "") :
                base(prefix + ClassName + suffix, Kind)
        {
            this.TableName = ClassName;
            this.DBName = DBName;
            this.Columns = Columns;
        }
        static public clsDataAccessClassGenerator GenerateDataAccessSettings(string DBName, string ClassName = "Settings")
        {
            string ParameterName = "ConnectionString";
            string ParameterValue = $"Server=.;Database={DBName};User Id=sa;Password=123456;";

            clsDataAccessClassGenerator cls = new clsDataAccessClassGenerator(DBName, ClassName,
                SyntaxKind.InternalKeyword, null, "DataAccess");

            clsPropertyGenerator prop = new clsPropertyGenerator("string", ParameterName,
                new[] { SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword }, false, false, ParameterValue);

            cls.AddMember(prop.Property);
            return cls;
        }
        public void GenerateAll()
        {
            AddNew();
            AddGetAll();
            AddFindBy(Columns.Where(row => (bool)row["isPrimary"]));
            AddDeleteBy(Columns.Where(row => (bool)row["isPrimary"]));
            AddExists(Columns.Where(row => (bool)row["isPrimary"]));
            AddUpdate();

            foreach (DataRow row in Columns.Where(row => (bool)row["FindBy"] && !(bool)row["IsPrimary"]))
            {
                AddFindBy((IEnumerable<DataRow>)new[] { row });
            }

            foreach (DataRow row in Columns.Where(row => (bool)row["DeleteBy"] && !(bool)row["IsPrimary"]))
            {
                AddDeleteBy((IEnumerable<DataRow>)new[] { row });
            }
            foreach (DataRow row in Columns.Where(row => (bool)row["IsExists"] && !(bool)row["IsPrimary"]))
            {
                AddExists((IEnumerable<DataRow>)new[] { row });
            }

        }
        public void AddGetAll()
        {
            clsMethodGenerator Method = new clsMethodGenerator($"GetAll",
                "DataTable", new[] { SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword });

            Method.AddStatement($@"DataTable table = new DataTable();
            SqlConnection conn = new SqlConnection(DataAccessSettings.ConnectionString);");

            Method.AddStatement($"string query = \"SELECT * FROM {TableName}\";");
            Method.AddStatement("SqlCommand cmd = new SqlCommand(query, conn);");
            Method.AddStatement(
                @"try
                {
                    conn.Open();
                    SqlDataReader reader = cmd.ExecuteReader();

                    if (reader.HasRows)
                    {
                        table.Load(reader);

                    }

                    reader.Close();
                }
                finally
                {
                    conn.Close();
                }
                return table;");

            AddMember(Method.Method);

        }
        public void AddFindBy(IEnumerable<DataRow> PrimaryColumns)
        {
            clsMethodGenerator Method = new
                clsMethodGenerator($"FindBy{string.Join("And", PrimaryColumns.Select(row => row["name"]))}",
                "bool", new[] { SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword });

            foreach (DataRow row in PrimaryColumns)
            {
                clsParameter parameter = new clsParameter(row["datatype"].ToString(),
                    row["name"].ToString(), true, (bool)row["isNullable"]);
                Method.AddParameter(parameter.Parameter);
            }

            foreach (DataRow row in Columns)
            {
                if (PrimaryColumns.Where(column => column["name"] == row["name"]).Any()) continue;
                clsParameter parameter = new clsParameter(row["datatype"].ToString(),
                    row["name"].ToString(), true, isNul: (bool)row["isNullable"]);
                Method.AddParameter(parameter.Parameter);
            }

            Method.AddStatement("bool isFound;");
            Method.AddStatement("SqlConnection conn = new SqlConnection(DataAccessSettings.ConnectionString);");
            Method.AddStatement($"string query = \"SELECT * FROM {TableName} WHERE " +
                $"{String.Join(" AND ", PrimaryColumns.Select(row => row["name"] + " = @" + row["name"]))}\";");
            Method.AddStatement("SqlCommand cmd = new SqlCommand(query, conn);");

            foreach (DataRow row in PrimaryColumns)
            {
                if ((bool)row["IsNullable"])
                {
                    Method.AddStatement($"cmd.Parameters.AddWithValue(\"@{row["name"]}\", {row["name"]}??Convert.DBNull);");
                }
                else
                {
                    Method.AddStatement($"cmd.Parameters.AddWithValue(\"@{row["name"]}\", {row["name"]});");
                }
            }

            Method.AddStatement(@"
            try
            {
                conn.Open();
                SqlDataReader reader = cmd.ExecuteReader();

                if(reader.Read())
                {
                    isFound = true;
");

            foreach (DataRow row in Columns)
            {
                if ((bool)row["IsNullable"])
                    Method.AddStatement($"{row["Name"]} = Convert.IsDBNull(reader[\"{row["name"]}\"])? null : ({row["DataType"]})reader[\"{row["name"]}\"];");

                else Method.AddStatement($"{row["Name"]} = ({row["DataType"]})reader[\"{row["name"]}\"];");
            }

            Method.AddStatement(
                  @"}
                else isFound = false;
                    reader.Close();
            }
                catch
                {
                    isFound = false;
                }
                finally
                { 
                    conn.Close();
                }
                return isFound;
                ");

            AddMember(Method.Method);

        }
        public void AddNew()
        {
            clsMethodGenerator Method = new clsMethodGenerator($"AddNew", "int",
                new[] { SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword });

            foreach (DataRow row in Columns.Where(row => !(bool)row["isIdentity"]))
            {
                clsParameter parameter = new clsParameter(row["datatype"].ToString(),
                    row["name"].ToString(), isNul: (bool)row["isNullable"]);
                Method.AddParameter(parameter.Parameter);
            }

            IEnumerable<string> IdentityCols = Columns.Where(row => (bool)row["isIdentity"] && (bool)row["isPrimary"]).Select(row => row["name"].ToString());
            bool isIdentity = IdentityCols.Count() == 1;
            string GuardName;

            if (isIdentity)
            {
                GuardName = "_" + IdentityCols.ElementAt(0);
            }
            else
            {
                GuardName = "_EffectedRows";
            }

            Method.AddStatement($"int {GuardName} = -1;");

            Method.AddStatement(@"
            
            SqlConnection conn = new SqlConnection(DataAccessSettings.ConnectionString);");
            string query = $@"INSERT INTO {TableName}
            (
                {String.Join(", ", Method.Method.ParameterList.Parameters.Select(param => param.Identifier.ToString()))}
            )
            Values
            (
                {String.Join(", ", Method.Method.ParameterList.Parameters.
                    Select(param => "@" + param.Identifier.ToString()))}
            );";

            if (isIdentity)
            {
                query += "SELECT SCOPE_IDENTITY();";
            }

            Method.AddStatement("string query = " +
                $"\"{query}\";");
            Method.AddStatement("SqlCommand cmd = new SqlCommand(query, conn);");

            foreach (DataRow row in Columns.Where(row => !(bool)row["isIdentity"]))
            {
                if ((bool)row["IsNullable"])
                {
                    Method.AddStatement($"cmd.Parameters.AddWithValue(\"@{row["name"]}\", {row["name"]}??Convert.DBNull);");
                }
                else
                {
                    Method.AddStatement($"cmd.Parameters.AddWithValue(\"@{row["name"]}\", {row["name"]});");
                }
            }

            Method.AddStatement(@"try
            {
                conn.Open();
                object _result = cmd.");
            if (isIdentity)
            {
                Method.AddStatement("ExecuteScalar();");
            }
            else
            {
                Method.AddStatement("ExecuteNonQuery();");
            }
            Method.AddStatement($@"if (_result != null && int.TryParse(_result.ToString(), out int _ParsedResult)) {GuardName} = _ParsedResult;");
            Method.AddStatement(@"
            }
            finally
            {
                conn.Close();
            }");
            Method.AddStatement($"return {GuardName};");
            AddMember(Method.Method);

        }
        public void AddDeleteBy(IEnumerable<DataRow> PrimaryColumns)
        {
            clsMethodGenerator Method = new clsMethodGenerator(
                $@"DeleteBy{string.Join("And", PrimaryColumns.Select(row => row["name"]))}",
                "int", new[] { SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword });

            foreach (DataRow row in PrimaryColumns)
            {
                clsParameter parameter = new clsParameter(row["datatype"].ToString(),
                    row["name"].ToString(), isNul: (bool)row["isNullable"]);
                Method.AddParameter(parameter.Parameter);
            }

            Method.AddStatement($@"int RowsEffected;
                SqlConnection conn = new SqlConnection(DataAccessSettings.ConnectionString);");
            Method.AddStatement($"string query = \"DELETE FROM {TableName} WHERE " +
                $"{String.Join(" AND ", PrimaryColumns.Select(row => row["name"] + " = @" + row["name"]))}\";");
            Method.AddStatement("SqlCommand cmd = new SqlCommand(query, conn);");

            foreach (DataRow row in PrimaryColumns)
            {
                Method.AddStatement($"cmd.Parameters.AddWithValue(\"@{row["name"]}\", {row["name"]});");
            }

            Method.AddStatement(@"
                try
                {
                    conn.Open();
                    RowsEffected = cmd.ExecuteNonQuery();
                }
                catch
                {
                    RowsEffected = 0;
                }
                finally
                {
                    conn.Close();
                }

                return RowsEffected;");

            AddMember(Method.Method);
        }
        public void AddUpdate()
        {
            clsMethodGenerator Method = new
                clsMethodGenerator($"Update", "int",
                new[] { SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword });
            IEnumerable<DataRow> PrimaryColumns = Columns.Where(row => (bool)row["IsPrimary"]);

            foreach (DataRow row in PrimaryColumns)
            {
                clsParameter parameter = new clsParameter(row["datatype"].ToString(),
                row["name"].ToString());
                Method.AddParameter(parameter.Parameter);
            }

            foreach (DataRow row in Columns.Where(row => !(bool)row["isIdentity"]))
            {
                if (PrimaryColumns.Where(column => column["name"] == row["name"]).Any()) continue;
                clsParameter parameter = new clsParameter(row["datatype"].ToString(),
                    row["name"].ToString(), isNul: (bool)row["isNullable"]);
                Method.AddParameter(parameter.Parameter);
            }

            Method.AddStatement(@"int RowsEffected;
                SqlConnection conn = new SqlConnection(DataAccessSettings.ConnectionString);");
            Method.AddStatement($"string query = \"UPDATE {TableName} SET " +
                $@"{String.Join(", ", PrimaryColumns.Where(row => !(bool)row["IsIdentity"]).Union(Columns.Where(row => !(bool)row["IsIdentity"])).
                Select(row => row["name"].ToString() + " = @" + row["name"].ToString()))}" +
                $" WHERE {String.Join(" AND ", PrimaryColumns.Select(row => row["name"] + " = @" + row["name"]))}\";");
            Method.AddStatement("SqlCommand cmd = new SqlCommand(query, conn);");

            foreach (DataRow row in PrimaryColumns.Union(Columns.Where(row => !(bool)row["IsIdentity"])))
            {
                if ((bool)row["IsNullable"])
                {
                    Method.AddStatement($"cmd.Parameters.AddWithValue(\"@{row["name"]}\", {row["name"]}??Convert.DBNull);");
                }
                else
                {
                    Method.AddStatement($"cmd.Parameters.AddWithValue(\"@{row["name"]}\", {row["name"]});");
                }
            }
            Method.AddStatement(@"
                try
                {
                    conn.Open();
                    RowsEffected = cmd.ExecuteNonQuery();
                }
                catch
                {
                    RowsEffected = 0;
                }
                finally
                {
                    conn.Close();
                }

                return RowsEffected;");

            AddMember(Method.Method);

        }
        public void AddExists(IEnumerable<DataRow> PrimaryColumns)
        {
            clsMethodGenerator Method = new
                clsMethodGenerator($"IsExists{string.Join("And", PrimaryColumns.Select(row => row["name"]))}",
                "bool", new[] { SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword });


            foreach (DataRow row in PrimaryColumns)
            {
                clsParameter parameter = new clsParameter((string)row["datatype"], (string)row["name"]);
                Method.AddParameter(parameter.Parameter);
            }

            Method.AddStatement("bool isFound;");
            Method.AddStatement("SqlConnection conn = new SqlConnection(DataAccessSettings.ConnectionString);");
            Method.AddStatement($"string query = \"SELECT * FROM {TableName} WHERE " +
                $"{String.Join(" AND ", PrimaryColumns.Select(row => row["name"] + " = @" + row["name"]))}\";");
            Method.AddStatement("SqlCommand cmd = new SqlCommand(query, conn);");

            foreach (DataRow row in PrimaryColumns)
            {
                Method.AddStatement($"cmd.Parameters.AddWithValue(\"@{row["name"]}\", {row["name"]});");
            }
            Method.AddStatement(@"
            try
            {
                conn.Open();
                isFound = cmd.ExecuteScalar() != null;
            }
            catch
            {
                isFound = false;
            }
            finally
            { 
                conn.Close();
            }
            return isFound;
                ");

            AddMember(Method.Method);
        }
    }
}
