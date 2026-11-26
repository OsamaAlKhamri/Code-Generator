using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeGenerator
{
    internal static class clsDatabaseInteraction
    {
        static private SqlConnection _CreateConnection()
        {
            SqlConnection conn =
                    new SqlConnection(clsDatabaseConfiguration.ConnectionString);
            try
            {
                conn.Open();
                return conn;
            }
            catch { }
            return null;
        }
        static public bool TryConnection()
        {
            return _CreateConnection() is null ? false : true;
        }
        static public DataTable GetAllDatabases()
        {
            SqlConnection conn = _CreateConnection();
            DataTable DataBasesTable = new DataTable();

            string query = 
                "SELECT NAME FROM sys.databases WHERE NAME NOT IN('master', 'tempdb', 'model', 'msdb')";

            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = query;

            try
            {
                SqlDataReader reader = cmd.ExecuteReader();

                DataBasesTable.Load(reader);
            }
            catch { }
            return DataBasesTable;
        }
        static public DataTable GetAllTablesInDatabase(string Database)
        {
            SqlConnection conn = _CreateConnection();
            DataTable DataBasesTable = new DataTable();

            string query =
                $"SELECT name FROM {Database}.sys.tables";

            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = query;

            try
            {
                SqlDataReader reader = cmd.ExecuteReader();

                DataBasesTable.Load(reader);
            }
            catch { }
            return DataBasesTable;
        }
        static public DataTable GetAllColumnTable(string Database, string Table)
        {
            SqlConnection conn = _CreateConnection();
            DataTable TableColumns = new DataTable();

            string query = 
                $@"SELECT col.name , typ.name DataType , 
                    col.is_nullable as IsNullable, IsPrimary = 
                    CASE 
		                WHEN pk.is_primary_key = '1' THEN GET_BIT(1, 0) ELSE GET_BIT(0, 0)
		            END, IsIdentity = 
					CASE 
		                WHEN idc.column_id is not null THEN GET_BIT(1, 0) ELSE GET_BIT(0, 0)
		            END ,FindBy = 
                    CASE
		                WHEN pk.is_primary_key = '1' THEN GET_BIT(1, 0) ELSE GET_BIT(0, 0)
		            END, DeleteBy = CASE 
		                WHEN pk.is_primary_key = '1' THEN GET_BIT(1, 0) ELSE GET_BIT(0, 0)
		            END, IsExists = CASE 
		                WHEN pk.is_primary_key = '1' THEN GET_BIT(1, 0) ELSE GET_BIT(0, 0)
		            END
                    FROM {Database}.sys.columns as col
                    JOIN {Database}.sys.tables as tab
                    ON col.object_id = tab.object_id
                    JOIN sys.types as typ
                    ON col.user_type_id = typ.user_type_id
                    LEFT JOIN
	                (
		                SELECT ic.object_id , ic.column_id, c.is_primary_key FROM {Database}.sys.indexes as c
		                JOIN {Database}.sys.index_columns  as ic
		                ON ic.object_id = c.object_id AND c.index_id = ic.index_id
		                WHERE c.is_primary_key = '1'
	                ) pk 
                    ON pk.object_id = col.object_id AND col.column_id = pk.column_id
					Left JOIN {Database}.sys.identity_columns  as idc
		            ON idc.column_id = col.column_id AND idc.object_id = col.object_id
                    WHERE tab.name = '{Table}'";

            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = query;

            try
            {
                SqlDataReader reader = cmd.ExecuteReader();

                TableColumns.Load(reader);
            }
            catch(Exception ex) 
            {
                MessageBox.Show(ex.Message);
            
            }
            return TableColumns;
        }

    }
}
