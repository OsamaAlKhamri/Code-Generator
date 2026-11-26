using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeGenerator
{
    internal static class clsDatabaseConfiguration
    {
        static public string ConnectionString;
        static public void SetConnectionString(string Server, string User, string Password)
        {
            ConnectionString = $"Server={Server};User Id={User};Password={Password};TrustServerCertificate=True";
        }
    }
}
