using Guna.UI2.WinForms;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Data;

namespace CodeGenerator
{
    public partial class frmMain : Form
    {
        List<clsTable> AddedTables = new List<clsTable>();
        class clsTable
        {
            public string DBName;
            public string TableName;
            public IEnumerable<DataRow> DataMembers;
        }
        public frmMain()
        {
            InitializeComponent();
        }
        private string _GetDatabaseName()
        {
            return ((DataRowView)ComboBoxDatabases.SelectedItem)["name"].ToString();
        }
        private string _GetTableName()
        {
            return ((DataRowView)listBoxTables.SelectedItem)["name"].ToString();
        }
        Type _GetClrType(string sqlType)
        {
            switch (sqlType.ToLower())
            {
                case "int":
                case "integer":
                    return typeof(int);
                case "bigint":
                    return typeof(long);
                case "smallint":
                    return typeof(short);
                case "tinyint":
                    return typeof(byte);
                case "bit":
                    return typeof(bool);
                case "float":
                    return typeof(double);
                case "real":
                    return typeof(float);
                case "decimal":
                case "numeric":
                case "money":
                case "smallmoney":
                    return typeof(decimal);
                case "char":
                case "varchar":
                case "text":
                case "nchar":
                case "nvarchar":
                case "ntext":
                    return typeof(string);
                case "datetime":
                case "smalldatetime":
                case "date":
                case "time":
                case "datetime2":
                    return typeof(DateTime);
                case "uniqueidentifier":
                    return typeof(Guid);
                case "varbinary":
                case "binary":
                case "image":
                    return typeof(byte[]);
                default:
                    return typeof(string);
            }
        }
        private void frmMain_Load(object sender, EventArgs e)
        {
            MessageDialog.Parent = (Form)this.Parent;
            MessageDialog.Style = MessageDialogStyle.Light;

            ComboBoxDatabases.DataSource = clsDatabaseInteraction.GetAllDatabases();
            ComboBoxDatabases.DisplayMember = "Name";
            ComboBoxDatabases.SelectedIndex = 0;

            listBoxTables.DataSource = clsDatabaseInteraction.GetAllTablesInDatabase(ComboBoxDatabases.SelectedText);
            listBoxTables.DisplayMember = "Name";

            rbLayerAll.Checked = true;
        }
        private void ComboBoxDatabases_SelectedIndexChanged(object sender, EventArgs e)
        {
            DataRowView row = (DataRowView)ComboBoxDatabases.SelectedItem;
            listBoxTables.DataSource = clsDatabaseInteraction.
                GetAllTablesInDatabase((string)row["name"]);
            listBoxTables.Refresh();
        }
        private void listBoxTables_SelectedIndexChanged(object sender, EventArgs e)
        {
            btnSaveChanges.Visible = false;
            chkBoxTables.CheckedChanged -= chkBoxTables_CheckedChanged;
            if (!chkBoxTables.Checked && listBoxTables.SelectedItems.Count == listBoxTables.Items.Count)
            {
                chkBoxTables.Checked = true;
            }
            else if (chkBoxTables.Checked && listBoxTables.SelectedItems.Count != listBoxTables.Items.Count)
            {
                chkBoxTables.Checked = false;
            }

            else if (listBoxTables.SelectedItems.Count != 0)
            {
                string DatabaseName = _GetDatabaseName();

                string TableName = ((DataRowView)listBoxTables.SelectedItem)["name"].ToString();
                DataTable table = clsDatabaseInteraction.GetAllColumnTable(DatabaseName, TableName);

                var EditableColumns = new[] { "FindBy", "DeleteBy", "IsExists" };
                foreach (DataColumn col in table.Columns)
                {
                    if (EditableColumns.Contains(col.ColumnName)) col.ReadOnly = false;
                    else col.ReadOnly = true;
                }

                dgvTable.DataSource = table;
            }
            chkBoxTables.CheckedChanged += chkBoxTables_CheckedChanged;
        }
        private void _AddTable(string DBName, string TableName, IEnumerable<DataRow> Columns)
        {

            string Statement = DBName + '.' + TableName;

            clsTable table = new clsTable
            {

                TableName = TableName,
                DBName = DBName,
                DataMembers = Columns,

            };

            listBoxAddedTables.Items.Add(Statement);
            AddedTables.Add(table);

        }
        private void _GenerateDataAccessClass(clsTable table, string path)
        {

            clsDataAccessClassGenerator cls = new clsDataAccessClassGenerator(
                table.DBName, table.TableName, SyntaxKind.PublicKeyword, table.DataMembers, "", "DataAccess");

            cls.GenerateAll();

            clsNamespaceGenerator Namespace = new clsNamespaceGenerator(table.DBName + "DataAccessLayer");

            Namespace.AddClass(cls.ClassDeclaration);

            clsCompilationUnit CompilationUnit = new clsCompilationUnit();
            CompilationUnit.AddBasicUsingDirective();
            CompilationUnit.AddUingDirective("Microsoft.Data.SqlClient");
            CompilationUnit.AddMember(Namespace.namespaceDeclaration);
            File.WriteAllText(Path.Combine(path, $"{table.TableName}DataAccess.cs"), CompilationUnit.GetFullString());
        }
        private void _GenerateBusinessClass(clsTable table, string path)
        {

            clsBusinessClassGenerator cls = new clsBusinessClassGenerator(table.DBName,
                table.TableName, SyntaxKind.PublicKeyword, table.DataMembers);

            cls.GenerateAll();

            clsNamespaceGenerator Namespace = new clsNamespaceGenerator(table.DBName + "BusinessLayer");

            Namespace.AddClass(cls.ClassDeclaration);

            clsCompilationUnit CompilationUnit = new clsCompilationUnit();
            CompilationUnit.AddBasicUsingDirective();
            CompilationUnit.AddUingDirective(table.DBName + "DataAccessLayer");
            CompilationUnit.AddMember(Namespace.namespaceDeclaration);
            File.WriteAllText(Path.Combine(path, $"{table.TableName}.cs"), CompilationUnit.GetFullString());
        }
        private void _GenerateBusinessLayer(string Path)
        {
            foreach (clsTable table in AddedTables)
            {
                _GenerateBusinessClass(table, Path);
            }
        }
        private void _GenerateDataAccessLayer(string path)
        {
            List<string> GeneratedConnection = new List<string>();

            foreach (clsTable table in AddedTables)
            {
                if (!GeneratedConnection.Contains(table.DBName))
                {
                    clsNamespaceGenerator Namespace = new clsNamespaceGenerator(table.DBName + "DataAccessLayer");

                    Namespace.AddClass(clsDataAccessClassGenerator.GenerateDataAccessSettings(table.DBName).ClassDeclaration);

                    clsGenerator.Generate(Namespace, Path.Combine(path, $"{table.DBName}DataAccessSettings.cs"));

                    GeneratedConnection.Add(table.DBName);
                }

                _GenerateDataAccessClass(table, path);
            }
        }
        private void btnGenerate_Click(object sender, EventArgs e)
        {

            Action<string> ShowMessageBox = (text) =>
            {
                MessageDialog.Text = $"{text} Generated Successfully";
                MessageDialog.Caption = $"{text}";
                MessageDialog.Show();
            };

            foreach (clsTable table in AddedTables)
            {
                foreach (DataRow row in table.DataMembers)
                {
                    Type type = _GetClrType(row["DataType"].ToString());
                    row["DataType"] = type.ToString();
                }
            }

            if (rbLayerAll.Checked)
            {
                folderBrowserDialog.Description = "Business Layer Folder";
                if (folderBrowserDialog.ShowDialog() != DialogResult.OK) return;
                _GenerateBusinessLayer(folderBrowserDialog.SelectedPath);

                ShowMessageBox("Business Layer");

                folderBrowserDialog.Description = "Data Access Layer Folder";
                if (folderBrowserDialog.ShowDialog() != DialogResult.OK) return;
                _GenerateDataAccessLayer(folderBrowserDialog.SelectedPath);
                ShowMessageBox("Data Access Layer");

            }
            else if (rbLayerBusiness.Checked)
            {
                folderBrowserDialog.Description = "Business Layer Folder";
                if (folderBrowserDialog.ShowDialog() != DialogResult.OK) return;
                _GenerateBusinessLayer(folderBrowserDialog.SelectedPath);
                ShowMessageBox("Business Layer");

            }
            else
            {
                folderBrowserDialog.Description = "Data Access Layer Folder";
                if (folderBrowserDialog.ShowDialog() != DialogResult.OK) return;
                _GenerateDataAccessLayer(folderBrowserDialog.SelectedPath);
                ShowMessageBox("Data Access Layer");

            }
            listBoxAddedTables.Items.Clear();
            AddedTables.Clear();
        }
        private bool isTableFound(string DBName, string TableName)
        {
            if (listBoxAddedTables.Items.Contains(DBName + '.' + TableName))
            {
                MessageDialog.Text = $"{DBName + '.' + TableName} is Found.";
                MessageDialog.Caption = $"Failed Addtion.";
                MessageDialog.Show();
                return true;
            }
            return false;
        }
        private void btnAddTable_Click(object sender, EventArgs e)
        {

            ((DataTable)dgvTable.DataSource).Columns["datatype"].ReadOnly = false;
            if (listBoxTables.SelectedItems.Count == 1)
            {
                if (isTableFound(_GetDatabaseName(), _GetTableName())) return;
                IEnumerable<DataGridViewRow> dataGridViewRows = dgvTable.Rows.Cast<DataGridViewRow>();
                _AddTable(_GetDatabaseName(), _GetTableName(),
                    dataGridViewRows.Select(row => ((DataRowView)row.DataBoundItem)?.Row).CopyToDataTable().Rows.Cast<DataRow>());
                listBoxTables.ClearSelected();

                return;
            }

            string DBName, TableName;
            DBName = _GetDatabaseName();

            foreach (DataRowView item in listBoxTables.SelectedItems)
            {
                TableName = item["Name"].ToString();

                if (isTableFound(DBName, TableName)) continue;

                IEnumerable<DataRow> list = clsDatabaseInteraction.GetAllColumnTable(DBName, TableName).Rows.Cast<DataRow>();
                _AddTable(DBName, TableName, list);
            }
            listBoxTables.ClearSelected();
        }
        private void deleteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            while (listBoxAddedTables.SelectedIndices.Count > 0)
            {
                string SearchedTable = listBoxAddedTables.SelectedItems[0].ToString();
                SearchedTable = SearchedTable.Substring(SearchedTable.IndexOf('.') + 1);

                AddedTables.Remove(AddedTables.Where(obj => obj.TableName == SearchedTable).ElementAt(0));

                listBoxAddedTables.Items.RemoveAt(listBoxAddedTables.SelectedIndices[0]);
            }
        }
        private void updateToolStripMenuItem_Click(object sender, EventArgs e)
        {
            listBoxTables.ClearSelected();
            string SearchedTable = listBoxAddedTables.SelectedItem.ToString();
            SearchedTable = SearchedTable.Substring(SearchedTable.IndexOf('.') + 1);
            listBoxTables.SelectedItem = listBoxTables.Items[listBoxTables.FindString(SearchedTable)];

            clsTable table = AddedTables.Where(obj => obj.TableName == ((DataRowView)listBoxTables.SelectedItem)["Name"].ToString()).ElementAt(0);


            listBoxTables.SelectedIndexChanged -= listBoxTables_SelectedIndexChanged;
            ComboBoxDatabases.SelectedIndex = ComboBoxDatabases.FindString(table.DBName);

            listBoxTables.SelectedIndex = listBoxTables.FindString(table.TableName);
            dgvTable.DataSource = table.DataMembers.CopyToDataTable();
            listBoxTables.SelectedIndexChanged += listBoxTables_SelectedIndexChanged;
            btnSaveChanges.Visible = true;

        }
        private void chkBoxTables_CheckedChanged(object sender, EventArgs e)
        {
            listBoxTables.SelectedIndexChanged -= listBoxTables_SelectedIndexChanged;
            if (chkBoxTables.Checked && listBoxTables.SelectedItems.Count != listBoxTables.Items.Count)
            {
                for (int i = 0; i < listBoxTables.Items.Count; i++)
                {
                    if (!listBoxTables.SelectedIndices.Contains(i)) listBoxTables.SelectedIndex = i;
                }
            }
            else if (listBoxTables.SelectedItems.Count != listBoxTables.Items.Count - 1)
            {
                dgvTable.DataSource = null;
                listBoxTables.ClearSelected();
                dgvTable.ClearSelection();
            }
            listBoxTables.SelectedIndexChanged += listBoxTables_SelectedIndexChanged;
        }
        private void dgvTable_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex != -1)
            {
                MessageDialog.Text = $"{dgvTable.Rows[e.RowIndex].Cells[e.ColumnIndex].Value.ToString()}";
                MessageDialog.Caption = $"Cell Value.";
                MessageDialog.Show();

            }
        }
        private void btnSaveChanges_Click(object sender, EventArgs e)
        {
            btnSaveChanges.Visible = false;

            string TargetTable = ((DataRowView)listBoxTables.SelectedItem)["Name"].ToString();

            foreach (clsTable table in AddedTables)
            {
                if (table.TableName == TargetTable && table.DBName == _GetDatabaseName())
                {
                    table.DataMembers = dgvTable.Rows.Cast<DataGridViewRow>().
                        Select(row => ((DataRowView)row.DataBoundItem).Row).CopyToDataTable().Rows.Cast<DataRow>();

                    break;
                }
            }

            MessageDialog.Text = $"{TargetTable} Updated successfully.";
            MessageDialog.Caption = $"Update Table.";
            MessageDialog.Show();
        }
    }
}
