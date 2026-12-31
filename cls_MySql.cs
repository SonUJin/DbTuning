using MySqlConnector;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace DbTuning
{
    public class cls_MySql
    {
        private MySqlConnection MyCon;
        private MySqlCommand MyCmd;
        private MySqlTransaction MyTran;
        private String SQL;
        private String ConStr;

        public enum MyTransType
        {
            Auto = 0,
            Manual = 1
        }

        public string MySql
        {
            set { SQL = value; }
            get { return SQL; }
        }


        public cls_MySql()
        {
            MyCmd = new MySqlCommand();
            MyCon = new MySqlConnection();
        }
        public void My_Close()
        {
            MySqlConnection.ClearAllPools();
            MyTran?.Dispose();
            MyTran = null;
            MyCmd?.Dispose();
            MyCmd = null;
            MyCon?.Close();
            MyCon = null;

        }
        public bool MyConnect(string ip, string port, string id, string pw, string dbName)
        {
            bool rtn = false;
            try
            {
                ConStr = $"Server={ip};Port={port};User ID={id};Password={pw};Database={dbName};";
                MyCon = new MySqlConnection(ConStr);
                MyCon.Open();
                MyCon.Close();
                rtn = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("DB 접속에 실패했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
                rtn = false;
            }
            return rtn;
        }

        #region select
        public DataSet MySelect(string prmSQL, MyTransType prmTransType = MyTransType.Auto)
        {
            DataSet rtnDs = new DataSet();
            MySqlDataAdapter MyAdt = new MySqlDataAdapter();

            try
            {
                MySql = prmSQL;

                if (MyCon.State != ConnectionState.Open)
                    MyCon.Open();

                MyAdt = new MySqlDataAdapter(MyCommand());

                rtnDs = new DataSet();
                MyAdt.Fill(rtnDs);

                if (prmTransType == MyTransType.Auto)
                    MyCon.Close();
            }
            catch (MySqlException ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return rtnDs;

        }
        #endregion

        #region insert,delete,update

        public Object MyExecute(string prmSql, MyTransType prmTransType = MyTransType.Auto)
        {
            Object rtnObj = null;
            try
            {
                MySql = prmSql;
                if (MyCon.State != ConnectionState.Open)
                   MyCon.Open();

                rtnObj = MyCommand().ExecuteNonQuery();

                if (prmTransType == MyTransType.Auto)
                {
                    MyCon.Close();
                }
            }
            catch (MySqlException ex)
            {
                rtnObj = false;
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return rtnObj;
        }

        private MySqlCommand MyCommand(CommandType ExeType = CommandType.Text)
        {
            string strPrm = string.Empty;
            try
            {
                if (MyCon.State != ConnectionState.Open)
                    MyCon.Open();

                MyCmd.CommandType = ExeType;
                MyCmd.CommandText = MySql;
                MyCmd.Connection = MyCon;
            }
            catch (MySqlException ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            
            return MyCmd;

        }
        #endregion

        #region 트랜잭션
        public void BeginTrans()
        {
            try
            {
                if (MyCon.State != System.Data.ConnectionState.Open)
                {
                    MyCon.Open();
                }
                MyTran = MyCon.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);
            }
            catch (MySqlException ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void RollBack()
        {
            try
            {
                MyTran.Rollback();
                MyCon.Close();
            }
            catch (MySqlException ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }

        public void Commit()
        {
            try
            {
                MyTran.Commit();
            }
            catch (MySqlException ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }

        public void EndTrans()
        {
            try
            {
                MyCon.Close();
            }
            catch (MySqlException ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Bulk Insert

        public string My_BulkCopy(String Stbl, DataTable dt)
        {
            try
            {
                if (MyCon.State == ConnectionState.Closed)
                {
                    MyCon = new MySqlConnection($"{ConStr}AllowLoadLocalInfile = true;");
                    MyCon.Open();
                }

                MyTran = MyCon.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);

                MySqlBulkCopy bulkCopy = new MySqlConnector.MySqlBulkCopy(MyCon,MyTran);

                bulkCopy.DestinationTableName = Stbl;

                bulkCopy.WriteToServer(dt);
                
                Commit();
                EndTrans();

                if (MyCon.State == ConnectionState.Open)
                    MyCon.Close();


                return "";
            }
            catch (Exception ex)
            {
                RollBack();
                EndTrans();
                return ex.ToString();
            }
        }

        public string My_CsvBulkLoader(string sTblName, string CsvFile) //csv 파일 경로.
        {

            try
            {
                if (MyCon.State == ConnectionState.Closed)
                {
                    MyCon = new MySqlConnection($"{ConStr}AllowLoadLocalInfile = true;");
                    MyCon.Open();
                }

                MyTran = MyCon.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);

                var bulk = new MySqlBulkLoader(MyCon)
                {
                    TableName = sTblName,
                    FileName = CsvFile,
                    FieldTerminator = ",", //구분자
                    LineTerminator = "\n", //종료문자
                    CharacterSet = "utf8mb4", // 한글 깨짐 방지
                    NumberOfLinesToSkip = 1 //csv 첫 줄(헤더) 패스.
                };
                bulk.Load();


                Commit();
                EndTrans();

                if (MyCon.State == ConnectionState.Open)
                    MyCon.Close();
                return "";
            }
            catch (Exception ex)
            {
                RollBack();
                EndTrans();
                return ex.ToString();
            }

        }
        #endregion
    }

}

