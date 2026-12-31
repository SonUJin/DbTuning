using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DbTuning
{
    public class cls_PostGreSql
    {
        private NpgsqlConnection pgCon;
        private NpgsqlCommand pgCmd;
        private NpgsqlTransaction pgTran;
        private String SQL;

        public enum pgTransType
        {
            Auto = 0,
            Manual = 1
        }

        public string pgSql
        {
            set { SQL = value; }
            get { return SQL; }
        }


        public cls_PostGreSql()
        {
            pgCmd = new NpgsqlCommand();
            pgCon = new NpgsqlConnection();
        }
        public void Pg_Close()
        {
            NpgsqlConnection.ClearAllPools();
            pgTran?.Dispose();
            pgTran = null;
            pgCmd?.Dispose();
            pgCmd = null;
            pgCon?.Close();
            pgCon = null;

        }
        public bool pgConnect(string ip, string port, string id, string pw, string dbName)
        {
            bool rtn = false;
            try
            {
                var connString = $"Host={ip};Port={port};Username={id};Password={pw};Database={dbName}";
                pgCon = new NpgsqlConnection(connString);
                pgCon.Open();
                pgCon.Close();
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
        public DataSet pgSelect(string prmSQL, pgTransType prmTransType = pgTransType.Auto)
        {
            DataSet rtnDs = new DataSet();
            NpgsqlDataAdapter pgAdt = new NpgsqlDataAdapter();

            try
            {
                pgSql = prmSQL;

                if (pgCon.State != ConnectionState.Open)
                    pgCon.Open();

                pgAdt = new NpgsqlDataAdapter(pgCommand());

                rtnDs = new DataSet();
                pgAdt.Fill(rtnDs);

                if (prmTransType == pgTransType.Auto)
                    pgCon.Close();
            }
            catch (NpgsqlException ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return rtnDs;

        }
        #endregion

        #region insert,delete,update

        public Object pgExecute(string prmSql, pgTransType prmTransType = pgTransType.Auto)
        {
            Object rtnObj = null;
            try
            {
                pgSql = prmSql;
                if (pgCon.State != ConnectionState.Open)
                   pgCon.Open();

                rtnObj = pgCommand().ExecuteNonQuery();

                if (prmTransType == pgTransType.Auto)
                {
                    pgCon.Close();
                }
            }
            catch (NpgsqlException ex)
            {
                rtnObj = false;
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return rtnObj;
        }

        private NpgsqlCommand pgCommand(CommandType ExeType = CommandType.Text)
        {
            string strPrm = string.Empty;
            try
            {
                if (pgCon.State != ConnectionState.Open)
                    pgCon.Open();

                pgCmd.CommandType = ExeType;
                pgCmd.CommandText = pgSql;
                pgCmd.Connection = pgCon;
            }
            catch (NpgsqlException ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            
            return pgCmd;

        }
        #endregion

        #region 트랜잭션
        public void BeginTrans()
        {
            try
            {
                if (pgCon.State != System.Data.ConnectionState.Open)
                {
                    pgCon.Open();
                }
                pgTran = pgCon.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);
            }
            catch (NpgsqlException ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void RollBack()
        {
            try
            {
                pgTran.Rollback();
                pgCon.Close();
            }
            catch (NpgsqlException ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }

        public void Commit()
        {
            try
            {
                pgTran.Commit();
            }
            catch (NpgsqlException ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }

        public void EndTrans()
        {
            try
            {
                pgCon.Close();
            }
            catch (NpgsqlException ex)
            {
                MessageBox.Show(ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Bulk Insert

        public string Pg_BulkInsert_txt(string sTblName,DataTable dt)
        {
            try
            {
                BeginTrans();
              
                using (var writer = pgCon.BeginTextImport($"COPY {sTblName} FROM STDIN WITH(FORMAT TEXT);"))
                {
                    int i = 0;
                    while (i < dt.Rows.Count)
                        writer.WriteLine(string.Join("\t", dt.Rows[i++].ItemArray));
                }
                Commit();
                EndTrans();

                return "" ;
            }
            catch (NpgsqlException ex)
            {
                RollBack();
                EndTrans();
                return ex.Message;
            }
        }

        public string Pg_CSVBulkInsert(string sTblName,String sFilePath)
        {
            try
            {
                bool bFirst = true;
                BeginTrans();
           
                using (var writer = pgCon.BeginTextImport($"COPY {sTblName} FROM STDIN WITH(FORMAT TEXT);"))
                {
                    using (StreamReader CsvReader = new StreamReader(sFilePath, Encoding.UTF8))
                    {
                        while (!CsvReader.EndOfStream)
                        {
                            string str = CsvReader.ReadLine();

                            if (bFirst)
                            {
                                bFirst = false;
                                continue;
                            }

                            writer.WriteLine(string.Join("\t", str.Split(',')));
                        }
                    }
                }
                Commit();
                EndTrans();

                return "";
            }
            catch (NpgsqlException ex)
            {
                RollBack();
                EndTrans();
                return ex.Message;
            }
        }


        #endregion
    }

}
