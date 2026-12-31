using Google.Protobuf.WellKnownTypes;
using Org.BouncyCastle.Asn1;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Reflection.Emit;
using System.Runtime.InteropServices.WindowsRuntime;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static DbTuning.cls_Global;

namespace DbTuning
{
    public partial class frm_Main : Form
    {
        public cls_Global _Global = new cls_Global();
        Stopwatch _stopwatch = new Stopwatch();

        public frm_Main()
        {
            InitializeComponent();
        }
        private void frm_Main_Load(object sender, EventArgs e)
        {
            Set_cmb_db();
            Set_RtxtLog();
        }
        private void Set_cmb_db()
        {
            cmb_db.Items.Clear();
            cmb_db.Items.Add("선택");

            foreach (cls_Global.DbType t in System.Enum.GetValues(typeof(cls_Global.DbType)))
                cmb_db.Items.Add(t.ToString());

            cmb_db.SelectedIndex = 0;
            return;
        }

        private void Set_RtxtLog()
        {
            rtxt_Log.AppendText($"===\r\nTest용 Table을 본 프로그램을 통해 새로 만들어주세요.\r\n" +
                $"Test용 Table은 총 3개의 컬럼(col1(pk,varchar(15)),col2(varchar(15)),col3,varchar(15))으로 구성되며" +
                $"\r\n해당 Table 구성에 맞춰 Test용 Data가 만들어집니다." +
                $"\r\n===\r\n");
            return;
        }
        private void btn_Con_Click(object sender, EventArgs e)
        {
            try
            {
                if (cmb_db.SelectedItem == null) return;

                Cursor.Current = Cursors.WaitCursor;

                bool bRslt = false;

                if (ctxt_IP.Text=="" || ctxt_Port.Text=="" || ctxt_DBName.Text=="" || ctxt_ID.Text=="" || ctxt_PW.Text=="")
                {
                    MessageBox.Show($"접속 정보를 정확히 적어주세요.!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if(!int.TryParse(ctxt_Port.Text,out int num))
                {
                    MessageBox.Show($"Port 번호는 숫자만 가능합니다.!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                _Global.str_dbIp = ctxt_IP.Text;
                _Global.str_dbPort = ctxt_Port.Text;
                _Global.str_dbName = ctxt_DBName.Text;
                _Global.str_dbId = ctxt_ID.Text;
                _Global.str_dbPw = ctxt_PW.Text;

                if (cmb_db.SelectedItem.Equals(cls_Global.DbType.PostGreSql.ToString()))
                {
                    if (bRslt = _Global.Db_Open(cls_Global.DbType.PostGreSql))
                        Pg_Select_tblList();
                }
                else if (cmb_db.SelectedItem.Equals(cls_Global.DbType.MySql.ToString()))
                {
                    if (bRslt = _Global.Db_Open(cls_Global.DbType.MySql))
                    {
                        My_Select_tblList();

                        MySqlSetLOCAL_INFILE();

                    }
                }

                if (bRslt)
                {
                    Log($"=====DB 접속 성공.=====");
                    Log($"DB : {cmb_db.Text}");
                    Log($"DB NAME : {ctxt_DBName.Text}");

                }
                else
                    Log($"DB 접속 실패!!!");

                Cursor.Current = Cursors.Default;
            }
            catch (Exception ex)
            {
                MessageBox.Show("DB 접속 실패했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Log($"DB 접속 실패!!!");
            }

            return;
        }

        private void MySqlSetLOCAL_INFILE()
        {
            try
            {
                DataSet ds = _Global.MyDb.MySelect($"show global VARIABLES like 'LOCAL_INFILE';");

                if (ds.Tables[0].Rows[0][1]?.ToString() == "OFF")
                {
                    _Global.MyDb.MyExecute($"set global LOCAL_INFILE=true;");
                }
            }
            catch (Exception ex)
            {
                throw;
            }

        }
        private void btn_TblCreate_Click(object sender, EventArgs e)
        {
            try
            {
                Cursor.Current = Cursors.WaitCursor;

                if (txt_tbl.Text == "")
                {
                    MessageBox.Show($"Table 이름을 적어주세요.!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                string sCreateTbl = $"CREATE TABLE {txt_tbl.Text} (                             " +
                                    $"col1 varchar(15) NOT NULL,                                " +
                                    $"col2 varchar(15) NULL,                                    " +
                                    $"col3 varchar(15) NULL,                                    " +
                                    $"CONSTRAINT {txt_tbl.Text}_pk PRIMARY KEY (col1));   ";

                if (cmb_db.SelectedItem.ToString() == cls_Global.DbType.PostGreSql.ToString())
                {
                    //테이블 생성 로직
                    Int32.TryParse(_Global.PgDb.pgExecute(sCreateTbl).ToString(), out int iRslt);

                    // 결과 검증 로직
                    if (iRslt != -1) // -1이면 성공(pg)
                    {
                        MessageBox.Show($"Table 생성 실패!!!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    Pg_Select_tblList();
                }
                else if (cmb_db.SelectedItem.ToString() == cls_Global.DbType.MySql.ToString())
                {
                    //테이블 생성 로직
                    Int32.TryParse(_Global.MyDb.MyExecute(sCreateTbl).ToString(), out int iRslt);

                    // 결과 검증 로직
                    if (iRslt != 0) // 0이면 성공(my)
                    {
                        MessageBox.Show($"Table 생성 실패!!!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    My_Select_tblList();
                }
                //테이블 선택 완료
                txt_tbl.ReadOnly = true;
                btn_TblCreate.Enabled = false;

                cmb_Table.Text = txt_tbl.Text;

                Log($"===== {txt_tbl.Text} Table 생성 완료. =====");
                Cursor.Current = Cursors.Default;
                return;
            }
            catch (Exception ex)
            {
                Log($"{txt_tbl.Text} Table 생성 실패!!!");
                Cursor.Current = Cursors.Default;
                MessageBox.Show("Table 생성에 실패했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return;
        }

        public void Pg_Select_tblList()
        {
            try
            {
                cmb_Table.Items.Clear();
                cmb_Table.Items.Add("선택");

                DataSet Rds = _Global.PgDb.pgSelect(
                    $"SELECT tablename                        " +
                    $"  FROM pg_catalog.pg_tables             " +
                    $" WHERE 1 = 1 and schemaname = 'public'  ",
                    cls_PostGreSql.pgTransType.Auto);

                if (Rds != null)
                {
                    if (Rds.Tables.Count == 0) return;

                    foreach (DataRow row in Rds.Tables[0].Rows)
                    {
                        string str = row.ItemArray[0].ToString();

                        cmb_Table.Items.Add(str);
                    }
                    cmb_Table.Items.Add("새로 생성");
                }
                cmb_Table.SelectedIndex = 0;

            }
            catch (Exception ex)
            {
                MessageBox.Show("Table 목록을 불러오지 못 했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return;
        }
        public void My_Select_tblList()
        {
            try
            {
                cmb_Table.Items.Clear();
                cmb_Table.Items.Add("선택");

                DataSet Rds = _Global.MyDb.MySelect($"SHOW TABLES FROM {_Global.str_dbName};", cls_MySql.MyTransType.Auto);

                if (Rds != null)
                {
                    if (Rds.Tables.Count == 0) return;

                    foreach (DataRow row in Rds.Tables[0].Rows)
                    {
                        string str = row.ItemArray[0].ToString();

                        cmb_Table.Items.Add(str);
                    }
                    cmb_Table.Items.Add("새로 생성");
                }
                cmb_Table.SelectedIndex = 0;

            }
            catch (Exception ex)
            {
                MessageBox.Show("Table 목록을 불러오지 못 했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return;
        }
        private void ResetWaitCursor(Control control, bool bWait)
        {
            control.UseWaitCursor = bWait;
            control.Cursor = Cursors.Default;

            foreach (Control child in control.Controls)
                ResetWaitCursor(child, bWait);
        }
        private void btn_CreateD_Click(object sender, EventArgs e)
        {
            try
            {
             Cursor.Current = Cursors.WaitCursor;

                Log($"150만건 데이터 생성 중...");

                dgv_Data.DataSource = null;
                dgv_Data.Rows.Clear();

                string tmp = DateTime.Now.ToString("yyMMddHHmmssfff");
                string ms = tmp.Substring(12);
                string tmp2 = "ABCDE" + ms;

                var dt = new DataTable();
                dt.Columns.Add("Col1", typeof(string));
                dt.Columns.Add("Col2", typeof(string));
                dt.Columns.Add("Col3", typeof(string));
                for (int i = 0; i < 1500000; i++)
                {
                    var row = dt.NewRow();
                    row[0] = $"{tmp2}{i:D7}";
                    row[1] = tmp; 
                    row[2] = $"AB0000000{ms}";
                    dt.Rows.Add(row);
                }

                dgv_Data.DataSource = dt;

                Log($"150만건 데이터 생성 완료.");

            }
            catch (Exception ex)
            {
                Log($"150만건 데이터 생성 실패!!!");
                MessageBox.Show("150만건 데이터 생성에 실패했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);

                return;
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }

        private void UpdateElapsedTime()
        {
            lb_DataTime.Text = _stopwatch.Elapsed.ToString(@"hh\:mm\:ss\.fff");
            return;
        }

        private void timer_Tick(object sender, EventArgs e)
        {
            UpdateElapsedTime();
            return;
        }
        private string TblRowCnt(string sDb, string sTbl)
        {
            string sRowCnt = "";
            try
            {
                string sSwl = $"Select Count(*)" +
                              $"FROM {sTbl}";
                DataTable dt = new DataTable();

                if (sDb == cls_Global.DbType.PostGreSql.ToString())
                {
                    DataSet ds = _Global.PgDb.pgSelect(sSwl, cls_PostGreSql.pgTransType.Auto);
                    if (ds.Tables.Count > 0)
                        sRowCnt = ds.Tables[0].Rows[0][0].ToString();
                }
                else if (sDb == cls_Global.DbType.MySql.ToString())
                {
                    DataSet ds = _Global.MyDb.MySelect(sSwl, cls_MySql.MyTransType.Auto);
                    if (ds.Tables.Count > 0)
                        sRowCnt = ds.Tables[0].Rows[0][0].ToString();
                }
            }
            catch (Exception ex)
            {
                Log($"Table Row Count 조회 실패!!!");
                MessageBox.Show("Table Row Count 조회에 실패했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return "";
            }

            return sRowCnt;
        }
        private bool InserBefore(bool bCsvInSert)
        {
            if (!bCsvInSert)
            {
                if (dgv_Data.DataSource == null || dgv_Data.Rows.Count <= 0)
                {
                    MessageBox.Show($"Test Data를 만들어주세요.!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    btn_CreateD.Focus();
                    return false;
                }
            }

            string sTbl = cmb_Table.SelectedItem?.ToString() ?? "";
            if (sTbl == "선택" || sTbl == "")
            {
                MessageBox.Show($"DB 접속 후 Table을 선택해주세요.!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                cmb_Table.Focus();
                return false;
            }
           
            if (!CheckTblRule())
                return false;


                return true;
        }
        private string GetTblRowCnt() //Table 현 row cnt 조회
        {
            try
            {
                Log($"대상 Table : {cmb_Table.Text}");

                string sRow = TblRowCnt(cmb_db.Text, cmb_Table.Text); 
                if (sRow == "")
                    Log($"현재 Row Count : 조회 실패!!!");
                else
                    Log($"현재 Row Count : {sRow}");

        
                return sRow;
            }
            catch (Exception ex)
            {
                return "";
            }
        }
        private async Task<bool> InsertStart( int ISaveRow, DataTable dt )
        {
            try
            {
                string sTbl = cmb_Table.SelectedItem?.ToString();

                if (cmb_db.Text == cls_Global.DbType.PostGreSql.ToString())
                {
                    string sRslt = "";

                    await Task.Run(() =>
                    {
                        sRslt = _Global.PgDb.Pg_BulkInsert_txt(sTbl, dt);
                    });

                    if (!string.IsNullOrEmpty(sRslt))
                    {
                        Log($"===== {ISaveRow}건 저장 실패!!! =====");
                        MessageBox.Show($"저장 실패했습니다!!!\n{sRslt}", "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);

                        _stopwatch.Stop();
                        timer.Stop();

                        return false;
                    }
                    else return true;
                }
                else if (cmb_db.Text == cls_Global.DbType.MySql.ToString())
                {

                    MySqlSetLOCAL_INFILE();
                    string sRslt = "";
                    await Task.Run(() =>
                    {
                        sRslt = _Global.MyDb.My_BulkCopy(sTbl, dt);

                    });

                    if (!string.IsNullOrEmpty(sRslt))
                    {
                        Log($"===== {ISaveRow}건 저장 실패!!! =====");
                        MessageBox.Show($"저장 실패했습니다!!!\n{sRslt}", "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);

                        _stopwatch.Stop();
                        timer.Stop();

                        return false;
                    }
                    else return true;

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"저장 실패했습니다!!!\n{ex.Message}", "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            return false;
        }

        private async Task<bool> InsertStart( int ISaveRow, string sFile = "")
        {
            try
            {
                string sTbl = cmb_Table.SelectedItem?.ToString();
                if (cmb_db.Text == cls_Global.DbType.PostGreSql.ToString())
                {
                    string sRslt = "";
                    await Task.Run(() =>
                    {
                        sRslt = _Global.PgDb.Pg_CSVBulkInsert(sTbl, sFile);
                    });

                    if (!string.IsNullOrEmpty(sRslt))
                    {
                        Log($"===== {ISaveRow}건 저장 실패!!! =====");
                        MessageBox.Show($"저장 실패했습니다!!!\n{sRslt}", "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);

                        _stopwatch.Stop();
                        timer.Stop();

                        return false;
                    }
                    else return true;
                }
                else if (cmb_db.Text == cls_Global.DbType.MySql.ToString())
                {

                    MySqlSetLOCAL_INFILE();
                    string sRslt = "";
                    await Task.Run(() =>
                    {
                        sRslt = _Global.MyDb.My_CsvBulkLoader(sTbl, sFile);

                    });

                    if (!string.IsNullOrEmpty(sRslt))
                    {
                        Log($"===== {ISaveRow}건 저장 실패!!! =====");
                        MessageBox.Show($"저장 실패했습니다!!!\n{sRslt}", "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);

                        _stopwatch.Stop();
                        timer.Stop();

                        return false;
                    }
                    else return true;

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"저장 실패했습니다!!!\n{ex.Message}", "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            return false;
        }

        private DataGridViewButtonColumn dgvBtnCreate()
        {
            DataGridViewButtonColumn btnCol = new DataGridViewButtonColumn();
            btnCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            btnCol.HeaderText = "변경 내용";
            btnCol.UseColumnTextForButtonValue = true;
            btnCol.Text = "보기";
            btnCol.Name = "btnCol";
            return btnCol;
        }
      
        private void SetDgvLog(string sCurrRcnt, int iSaveRcnt,string sDb, string sDbName, string sTbl)
        { 
            try
            {    // 0행 = 버튼 1행 변경내용 , 2행 db정보(db,table,현 Row Cnt) ,3행 저장건수 + 시간 

                string sDbInfo = $"DB 종류 : {sDb}\r\nDB명 : {sDbName}\r\n테이블 : {sTbl}({sCurrRcnt} 건)";
                string sTime = $"{iSaveRcnt}건 저장\r\n{lb_DataTime.Text.Substring(0,8)}"; 

                bool bSameDb = false; //true면 값을 넣고 false면 "" 
               
                if (rtxt_CLog.Text != "")
                {
                    using (StringReader sr = new StringReader(rtxt_CLog.Text))
                    {
                        string[] sLine = sr.ReadLine().Split(']');
                        if (sLine.Count() == 2)
                        {
                            string sDbType = sLine[1].Trim();
                            if (sDb == sDbType) bSameDb = true;
                            else bSameDb = false;
                        }
                    }
                }

                if (dgv_Time.Rows.Count == 0)
                {
                    dgv_Time.Columns.Add(dgvBtnCreate());
                    dgv_Time.Rows.Add();

                    dgv_Time.Columns.Add($"Col{dgv_Time.Columns.Count}", $"변경내용");
                    dgv_Time.Columns[1].Visible = false;
                    
                    if(bSameDb)
                        dgv_Time.Rows[0].Cells[1].Value = rtxt_CLog.Text;
                    else
                        dgv_Time.Rows[0].Cells[1].Value = "";

                    dgv_Time.Columns.Add($"Col{dgv_Time.Columns.Count}", $"DB 정보");
                    dgv_Time.Rows[0].Cells[2].Value = sDbInfo;
                    dgv_Time.Columns.Add($"Col{dgv_Time.Columns.Count}", $"{dgv_Time.Columns.Count - 2}회차");
                    dgv_Time.Rows[0].Cells[3].Value = sTime;

                    dgv_Time.Columns[2].AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;
                    dgv_Time.Columns[3].AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;

                    return;
                }

                if (dgv_Time.Rows[dgv_Time.Rows.Count - 1].Cells[1].Value.ToString() != rtxt_CLog.Text)
                {
                    dgv_Time.Rows.Add();
                    if (bSameDb)
                        dgv_Time.Rows[dgv_Time.Rows.Count - 1].Cells[1].Value = rtxt_CLog.Text;
                    else
                        dgv_Time.Rows[dgv_Time.Rows.Count - 1].Cells[1].Value = "";

                    dgv_Time.Rows[dgv_Time.Rows.Count - 1].Cells[2].Value = sDbInfo;
                    dgv_Time.Rows[dgv_Time.Rows.Count - 1].Cells[3].Value = sTime;

                    return;
                }

                else if (dgv_Time.Rows[dgv_Time.Rows.Count - 1].Cells[1].Value.ToString() == rtxt_CLog.Text)
                {
                    string sCheck1 = dgv_Time.Rows[dgv_Time.Rows.Count - 1].Cells[2].Value.ToString().Split('(')[0].Trim();
                    string sCheck2 = sDbInfo.Split('(')[0].Trim();
                    if (sCheck1 != sCheck2)
                    {
                        dgv_Time.Rows.Add();

                        if (bSameDb)
                            dgv_Time.Rows[dgv_Time.Rows.Count - 1].Cells[1].Value = rtxt_CLog.Text;
                        else
                            dgv_Time.Rows[dgv_Time.Rows.Count - 1].Cells[1].Value = "";

                        dgv_Time.Rows[dgv_Time.Rows.Count - 1].Cells[2].Value = sDbInfo;

                        dgv_Time.Rows[dgv_Time.Rows.Count - 1].Cells[3].Value = sTime;
                        return;
                    }
                    else
                    {
                        int iRow = dgv_Time.Rows.Count - 1;
                        for (int i = 3; i < dgv_Time.ColumnCount; i++)
                        {
                            Object cell = dgv_Time.Rows[iRow].Cells[i].Value ?? "";

                            if (cell.ToString() == "")
                            {
                                dgv_Time.Rows[iRow].Cells[i].Value = sTime;
                                return;
                            }
                            else
                            {
                                if (i == dgv_Time.ColumnCount - 1)
                                {
                                    int index = dgv_Time.Columns.Add($"Col{dgv_Time.Columns.Count}", $"{dgv_Time.Columns.Count - 2}회차");
                                    dgv_Time.Columns[index].AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;

                                    dgv_Time.Rows[iRow].Cells[dgv_Time.Columns.Count - 1].Value = sTime;
                                    return;
                                }
                                continue;
                            }
                        }
                    }
                }
                return;
            }
            catch (Exception ex)
            {
                throw;
            }
        }
        private void InsertAfter(string sCurrRcnt, int iSaveRcnt)
        {
            lb_DataTime.Text = _stopwatch.Elapsed.ToString(@"hh\:mm\:ss\.fff");

            Log($"===== {iSaveRcnt}건 저장 완료. =====");
            Log($"총 걸린 시간 : {lb_DataTime.Text}", true);

            SetDgvLog(sCurrRcnt, iSaveRcnt, cmb_db.Text,ctxt_DBName.Text, cmb_Table.Text); 

            return;
        }

        private bool CheckTblRule()
        {
            try {
                string sMyTbl = $"SELECT COLUMN_NAME,                        " +//이름
                                $"       DATA_TYPE,                          " + //자료형
                                $"       CHARACTER_MAXIMUM_LENGTH            " + //길이
                                $"FROM INFORMATION_SCHEMA.COLUMNS            " +
                                $"WHERE TABLE_SCHEMA = '{ctxt_DBName.Text}'  " +
                                $"  AND TABLE_NAME = '{cmb_Table.Text}'      " +
                                $"ORDER BY ORDINAL_POSITION;                 ";

                string sPgTbl = $"SELECT COLUMN_NAME,                     " +
                                $"       DATA_TYPE,                       " +
                                $"       CHARACTER_MAXIMUM_LENGTH         " +
                                $"  FROM INFORMATION_SCHEMA.COLUMNS       " +
                                $" WHERE TABLE_SCHEMA = 'public'          " +
                                $"   AND TABLE_NAME = '{cmb_Table.Text}'  " +
                                $"ORDER BY ORDINAL_POSITION;              ";

                DataTable rdt = null;

                if (cmb_db.SelectedItem.Equals(cls_Global.DbType.PostGreSql.ToString()))
                {
                    DataSet ds = _Global.PgDb.pgSelect(sPgTbl, cls_PostGreSql.pgTransType.Auto);
                    if (ds.Tables.Count > 0)
                        rdt = ds.Tables[0];
                }
                else if (cmb_db.SelectedItem.Equals(cls_Global.DbType.MySql.ToString()))
                {
                    DataSet ds = _Global.MyDb.MySelect(sMyTbl, cls_MySql.MyTransType.Auto);
                    if (ds.Tables.Count > 0)
                        rdt = ds.Tables[0];
                }

                if (rdt == null || rdt.Rows.Count == 0)
                {
                    Log($"테이블 검증 실패.");
                    MessageBox.Show("테이블 검증에 실패했습니다.!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }

                if (rdt.Rows.Count != 3)
                {
                    Log($"본 프로그램과 조건이 맞지 않는 테이블입니다. \r\n" +
                        $"지원 컬럼 수 : 3개 , 현 테이블 컬럼 수 : {rdt.Rows.Count}");
                    MessageBox.Show("본 프로그램과 조건이 맞지 않는 테이블입니다.!\r\n" +
                        "테이블을 다시 선택해주세요.", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    cmb_Table.Focus();
                    return false;
                }

                for (int i = 0; i < rdt.Rows.Count; i++)
                {
                  
                    if (string.Equals(rdt.Rows[i][1].ToString(), "character varying", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(rdt.Rows[i][1].ToString(), "varchar", StringComparison.OrdinalIgnoreCase))
                    {
                        string sVal = rdt.Rows[i][2].ToString();
                        int.TryParse(sVal, out int iLength);

                        if (iLength < 15)
                        {
                            Log($"본 프로그램과 조건이 맞지 않는 테이블입니다. \r\n" +
                                $"지원 컬럼 길이 : 15, 컬럼 {rdt.Rows[i][0].ToString()}의 길이 : {sVal}");
                            MessageBox.Show("본 프로그램과 조건이 맞지 않는 테이블입니다.!\r\n" +
                            "테이블을 다시 선택해주세요.", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            cmb_Table.Focus();
                            return false;
                        }
                    }
                    else
                    {
                        Log($"본 프로그램과 조건이 맞지 않는 테이블입니다. \r\n" +
                            $"지원 자료형 : varchar, 컬럼 {rdt.Rows[i][0].ToString()}의 자료형 : {rdt.Rows[i][1].ToString()}");
                        MessageBox.Show("본 프로그램과 조건이 맞지 않는 테이블입니다.!\r\n" +
                            "테이블을 다시 선택해주세요.", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        cmb_Table.Focus();
                        return false;
                    }
                     
                }

                return true;
            }
            catch (Exception ex)
            {
                Log($"테이블 검증 실패.");
                MessageBox.Show("테이블 검증에 실패했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }


        private async void btn_Insert_Click(object sender, EventArgs e) //폴더 저장 x
        {
            int SaveRcnt = 0;

            try
            {
                UseWaitCursor = true;
                tbl_Main.Enabled = false;

                if (!InserBefore(false))
                {
                    Log($"저장을 종료합니다.");

                    return;
                }
                else
                    SaveRcnt = dgv_Data?.Rows.Count ?? 0;

                string sCurrRcnt = GetTblRowCnt();

                DataTable dt_Datat = new DataTable();
                if (dgv_Data.DataSource != null)
                    dt_Datat = dgv_Data.DataSource as DataTable;

                lb_DataTime.Text = "00:00:00.000";
                Log($"===== {SaveRcnt}건 저장 진행. =====");

                timer.Start();
                _stopwatch.Restart();

                //bulkInsert
                if (!await InsertStart(SaveRcnt, dt_Datat)) return;

                _stopwatch.Stop();
                timer.Stop();

                InsertAfter(sCurrRcnt, SaveRcnt);

                dgv_Data.DataSource = null;
                dgv_Data.Rows.Clear();
                txt_TestFile.Text = "규칙에 맞는 csv 파일만 가능합니다.";
                 MessageBox.Show("저장 성공했습니다.! (" + lb_DataTime.Text + ")", "알림");
            }
            catch (Exception ex)
            {
                _stopwatch.Stop();
                timer.Stop();
                Log($"===== {SaveRcnt}건 저장 실패!!! =====");
                MessageBox.Show("저장 실패했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                tbl_Main.Enabled = true;
                UseWaitCursor = false;
            }

        }

        private async void btn_FolderInsert_Click(object sender, EventArgs e)
        {
            try
            {
                UseWaitCursor = true;
                tbl_Main.Enabled = false;
                if (!int.TryParse(ctxt_cnt.Text, out int cnt))
                {
                    MessageBox.Show($"저장 횟수는 숫자만 가능합니다.!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                DirectoryInfo di = new DirectoryInfo($"{txt_Folder.Text}");
                FileInfo[] fis = di.GetFiles();

                if (fis.Count() == 0)
                {
                    MessageBox.Show("선택된 폴더에 csv 파일이 없습니다.", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (!InserBefore(true))
                {
                    txt_Folder.Text = "csv 파일만 있는 폴더만 가능합니다.";
                    Log($"저장을 종료합니다.");
                    return ; 
                }
              
                string sCurrRcnt = GetTblRowCnt();
                Log($"[대상 폴더] : {di.Name}");

                int k = cnt - cnt;
                foreach (FileInfo fi in fis)
                {
                    if (cnt == 0)
                        return;

                    DataTable dt = CheckTestData(fi);

                    if (dt == null)
                    {
                        txt_Folder.Text = "csv 파일만 있는 폴더만 가능합니다.";
                        Log($"데이터 검증에 실패했습니다.\r\n 저장을 종료합니다.\r\n파일 경로 : {fi.FullName}");
                        return;
                    }

                    Log($"{++k}회차 - 대상 파일 : {fi.Name}");
                    FileStream fs = fi.Open(FileMode.Open, FileAccess.Read, FileShare.Read);

                    //2. InsertTest
                 
                    int iSaveRcnt = dt.Rows.Count;
                    
                    if (!await FolderInsert(fi.FullName, iSaveRcnt, sCurrRcnt))
                        return;

                    cnt--;
                }


            }
            catch (Exception ex)
            {
                throw;
            }
            finally
            {
                Log($"===== 연속 저장 종료 =====");
                txt_Folder.Text = "csv 파일만 있는 폴더만 가능합니다.";
                tbl_Main.Enabled = true;
                UseWaitCursor = false;
            }
        }

        private async Task<bool> FolderInsert(string sFile, int iSaveRcnt,string sCurrRcnt)
        {
            try
            {
                lb_DataTime.Text = "00:00:00.000";
                Log($"===== {iSaveRcnt}건 저장 진행. =====");

                timer.Start();
                _stopwatch.Restart();
                //bulkInsert 로직
                if (!await InsertStart( iSaveRcnt, sFile))
                {
                    txt_Folder.Text = "csv 파일만 있는 폴더만 가능합니다.";
                    return false;
                }

                _stopwatch.Stop();
                timer.Stop();

                InsertAfter(sCurrRcnt, iSaveRcnt);

                return true;
            }
            catch (Exception ex)
            {
                _stopwatch.Stop();
                timer.Stop();

                Log($"===== {iSaveRcnt}건 INSERT 실패!!! =====");
                txt_Folder.Text = "csv 파일만 있는 폴더만 가능합니다.";
              
                MessageBox.Show("INSERT 실패했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);

                return false;
            }

        }



        public async Task<bool> CreateCsvFile(string filePath, DataTable dt)
        {
            try
            {
                int RowCnt = dt.Rows.Count;
                int ColCnt = dt.Columns.Count;
                int bufferSize = 64 * 1024; // 64KB (65,536 바이트) 파일 쓰기 속도 문제 때문(기본사이즈는 4kb)

                //csv 저장 로직
                using (StreamWriter writer = new StreamWriter(filePath, append: false, new UTF8Encoding(true), bufferSize))
                {
                    await Task.Run(() =>
                    {
                        for (int i = 0; i < RowCnt; i++)
                        {
                            if (i == 0)
                            {
                                string header = "";
                                for (int k = 0; k < ColCnt; k++)
                                {
                                    header += dt.Columns[k].ColumnName;
                                    if (k != ColCnt - 1)
                                        header += ",";
                                }
                                writer.WriteLine(header);
                            }

                            string str = "";
                            for (int k = 0; k < ColCnt; k++)
                            {
                                str += dt.Rows[i][k].ToString();
                                if (k != ColCnt - 1)
                                    str += ",";
                            }
                            writer.WriteLine(str);
                        }
                        return;
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("CSV 파일 저장에 실패했습니다.!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            return true;
        }

        private void btn_open_Click(object sender, EventArgs e)
        {
            try
            {
                string str = "";

                if (cmb_db.SelectedIndex <= 0)
                {
                    MessageBox.Show("DB 서비스 재시작을 위해 DB 및 DB 서비스를 먼저 선택해주세요.!","알림",MessageBoxButtons.OK,MessageBoxIcon.Information);
                    cmb_db.DroppedDown = true;
                    return;
                }

                if (cmb_db.SelectedItem.ToString() == cls_Global.DbType.PostGreSql.ToString())
                    str = "conf files (*.conf)|*.conf";
                else if (cmb_db.SelectedItem.ToString() == cls_Global.DbType.MySql.ToString())
                    str = "ini files (*.ini)|*.ini";

                FileInfo fi = FileOpen(false, str);

                if (fi != null)
                    txt_iniPath.Text = fi.FullName;
                else return;

                Cursor.Current = Cursors.WaitCursor;

                FileStream fs = fi.Open(FileMode.Open, FileAccess.Read, FileShare.Read);

                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    rtxt_File.Text = sr.ReadToEnd();
                }
                rtxt_File.Tag = rtxt_File.Text;
                
                //해당 db 서비스 찾기
                if (fi.Name.Contains("postgres"))
                    cls_Service.FindDatabaseServiceName(cls_Global.DbType.PostGreSql);
                else if (fi.Name.Contains("mysql"))
                    cls_Service.FindDatabaseServiceName(cls_Global.DbType.MySql);

                Cursor.Current = Cursors.Default;
            }
            catch (Exception ex)
            {
                MessageBox.Show("파일을 열지 못 했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return;
        }

        private void btn_S_Ini_Click(object sender, EventArgs e)
        {

            Cursor.Current = Cursors.WaitCursor;

            if (cmb_Ser.SelectedItem == null || cmb_Ser.Text == "선택")
            {
                MessageBox.Show($"DB 및 DB 서비스를 선택해주세요.!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (txt_iniPath.Text == "")
            {
                MessageBox.Show($"파일을 선택해주세요.!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (cmb_Ser.Items.Count > 2)
            {
                if (DialogResult.Cancel ==
                    MessageBox.Show($"파일 저장 후 [{cmb_Ser.Text}] 서비스를 재시작합니다.\r\n" +
                    $"계속 진행하시겠습니까?", "알림", MessageBoxButtons.OKCancel, MessageBoxIcon.Question))
                    return;
            }
            //0. 기존 > 변경 내용 로그로 남기기.
            Log("==========변경 내용==========");
            Log($"DB : {cmb_db.SelectedItem.ToString()}");
            Log($"대상 파일 경로 : {txt_iniPath.Text}");

            string sOriginTxt = rtxt_File.Tag.ToString();


            List<Conf_Changes> changes = cls_Conf.GetConfChanges(sOriginTxt, rtxt_File.Text);
            rtxt_CLog.Clear();
            rtxt_CLog.AppendText($"[DB 종류] {cmb_db.SelectedItem.ToString()}\r\n" +
                                 $"[DB 서비스명] {cmb_Ser.Text}\r\n" );

            foreach (Conf_Changes change in changes)
            {
                Log(change.sLog); 
                rtxt_CLog.AppendText(change.sLog);
            }

            rtxt_CLog.ScrollToCaret();

            Log("=============================");
            //1.기존 파일(txt_iniPath.Text) 백업
            FileInfo fi = new FileInfo(txt_iniPath.Text);
            string backFile = $"{fi.DirectoryName}\\{DateTime.Now.ToString("yyMMddHHmmssfff")}_{fi.Name}";

            try
            {
                Log("===== 저장 및 DB 서비스 재시작 진행 =====");
                Log("1. 기존 파일 백업 중...");

                File.Move(txt_iniPath.Text, backFile);

                Log(" -> 기존 파일 백업 성공.");
                Log($"백업 파일 경로 : {backFile}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("기존 파일 백업에 실패했습니다.!\r\n변경 내용 저장을 취소합니다.\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);

                if (!File.Exists(txt_iniPath.Text) && File.Exists(backFile))
                    File.Move(backFile, txt_iniPath.Text);

                Log(" -> 기존 파일 백업 실패!!!");
                rtxt_CLog.Clear();
                return;
            }

            //2.rtxt_Change 내용을 txt_iniPath.Text 이름의 파일로 저장
            try
            {
                Log("2. 변경 내용 저장 중...");
                File.WriteAllText(
                              txt_iniPath.Text,
                              rtxt_File.Text,
                              new UTF8Encoding(false)
                              );
                Log(" -> 변경 내용 저장 성공.");
                Log($"파일 경로 :{txt_iniPath.Text}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("변경 내용 저장에 실패했습니다.!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
                // 새 INI 저장 실패 시 기존 파일 복원
                if (!File.Exists(txt_iniPath.Text) && File.Exists(backFile))
                    File.Move(backFile, txt_iniPath.Text);
                Log(" -> 변경 내용 저장 실패!!!");
                rtxt_CLog.Clear();
                return;
            }
            //3. db 서비스 재시작 (ex postgresql 서비스)
            try
            {
                Log("3. DB 서비스 재시작 중...");
                //연결 종료
                if (cmb_db.SelectedItem.ToString() == cls_Global.DbType.PostGreSql.ToString())
                    _Global.PgDb?.Pg_Close();
                else if (cmb_db.SelectedItem.ToString() == cls_Global.DbType.MySql.ToString())
                    _Global.MyDb?.My_Close();

                string serviceName = cmb_Ser.SelectedValue.ToString();
                cls_Service.RestartService(serviceName, 30000);
                Log(" -> DB 서비스 재시작 성공.");



            }
            catch (Exception ex)
            {  //4. db 서비스 실패시 기존 ini 파일 되돌리기
                Log(" -> DB 서비스 재시작 실패!!!");
                if (DialogResult.Yes == MessageBox.Show("DB 서비스 재시작에 실패했습니다.!\r\n 파일 변경을 취소하시겠습니까?", "알림",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Error))
                {
                    if (File.Exists(backFile))
                    {
                        File.Copy(backFile, txt_iniPath.Text, true); //덮어쓰기. 기존파일 있어도 덮어씀.
                        Log($" -> 백업 파일 {fi.Name}으로 원복 완료");
                        File.Delete(backFile);
                        if (!File.Exists(backFile))
                            Log(" -> 백업 파일 삭제 성공");
                        else
                            Log(" -> 백업 파일 삭제 실패");
                    }
                }
                btn_ConReset_Click(null, null);
                rtxt_CLog.Clear();
                return;
            }

            Log("===== 저장 및 DB 서비스 재시작 완료 =====");

            txt_iniPath.Text = "";
            rtxt_File.Clear();
            rtxt_File.Tag = null;

            if (pnl_frmFind.Controls.Count > 1)
            {
                foreach (Control c in pnl_frmFind.Controls)
                {
                    if (c is control_findTxt)
                    {
                        pnl_frmFind.Controls.Remove(c);
                        c.Dispose();
                        pnl_frmFind.Visible = false;
                    }
                }
            }

            Cursor.Current = Cursors.Default;

            MessageBox.Show(
                 $"파일 저장 및 DB 서비스 재시작이 완료되었습니다.\r\n다시 DB에 접속하세요.!\r\n" +
                 $"백업 파일:\r\n{backFile}",
                 "알림",
                 MessageBoxButtons.OK,
                 MessageBoxIcon.Information
             );
            btn_ConReset_Click(null, null);

            return;

        }

        public void Log(string sLog, bool isBold = false)
        {
            string logText = $"[{DateTime.Now.ToString("HH:mm:dd")}] {sLog}" + Environment.NewLine;
            int startIndex = rtxt_Log.TextLength;

            rtxt_Log.AppendText(logText);
            rtxt_Log.Select(startIndex, logText.Length);

            using (Font font = new Font(rtxt_Log.Font, isBold ? FontStyle.Bold : FontStyle.Regular))
            {
                rtxt_Log.SelectionFont = font;
            }

            rtxt_Log.Select(rtxt_Log.TextLength, 0);

            rtxt_Log.ScrollToCaret();
        }

        private void cmb_Table_SelectedIndexChanged(object sender, EventArgs e)
        {
            int Index = cmb_Table.SelectedIndex;
            int ItemCnt = cmb_Table.Items.Count - 1;

            if (ItemCnt == Index)
            {
                txt_tbl.ReadOnly = false;
                btn_TblCreate.Enabled = true;
            }
            else
            {
                txt_tbl.ReadOnly = true;
                btn_TblCreate.Enabled = false;
            }
            return;
        }


        private void btn_TestFile_Click(object sender, EventArgs e)
        {
            try
            {
                FileInfo fi = FileOpen(false, "csv files (*.csv)|*.csv|All files (*.*)|*.*");

                if (fi != null)
                    dgv_Time.Text = fi.FullName;
                else
                    return;

                Cursor.Current = Cursors.WaitCursor;

                Log($"파일 불러오는 중...");

                dgv_Data.DataSource = null;
                dgv_Data.Rows.Clear();

                DataTable dt = CheckTestData(fi);

                if (dt != null)
                    dgv_Data.DataSource = dt;
                else
                {
                    Log($"파일 불러오기 실패!!!");
                    MessageBox.Show("파일을 불러오지 못 했습니다.!!!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                Log($"파일 불러오기 완료. : {fi.FullName}");

            }
            catch (Exception ex)
            {
                Log($"파일 불러오기 실패!!!");
                MessageBox.Show("파일을 불러오지 못 했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }


            return;
        }

        private void cmb_db_SelectedIndexChanged(object sender, EventArgs e)
        {
            //DB에 맞는 서비스 목록 조회
            if (cmb_db.SelectedItem.ToString() == "선택") return;

            cls_Service.LoadDbServices(cmb_Ser, cmb_db.SelectedItem.ToString());

            if (cmb_Ser.Items.Count == 2)
                cmb_Ser.SelectedIndex = 1;

       
            cmb_Table.Items.Clear();
            ctxt_ID.HintShow();
            ctxt_PW.HintShow();
            ctxt_Port.HintShow();
            ctxt_DBName.HintShow();
            ctxt_IP.HintShow();

            txt_tbl.ReadOnly = true;
            btn_TblCreate.Enabled = false;
            txt_tbl.Clear();

        }
        private void btn_ConReset_Click(object sender, EventArgs e)
        {
            btn_Con.Enabled = true;
            cmb_db.Enabled = true;

            foreach (Control c in pnl_1_Top.Controls)
            {
                if (c is control_Txt)
                {
                    control_Txt ct = c as control_Txt;
                    ct.Text = "";
                    ct.HintShow();
                }
                else if (c is TextBox)
                    c.Text = "";
                else if (c is ComboBox)
                {
                    ComboBox cb = c as ComboBox;
                    if (cb.DataSource != null)
                        cb.DataSource = null;
                    else
                    {
                        cb.Items.Clear();
                    }
                }

            }
            Set_cmb_db();
            Log("======접속 정보 초기화=====");
            return;
        }

        private void rtxt_File_KeyDown(object sender, KeyEventArgs e)
        {
            // Ctrl + F 단축키 감지
            if (e.Control && e.KeyCode == Keys.F)
            {
                e.SuppressKeyPress = true; 
                AddFindCtrl();
            }
        }
        private void AddFindCtrl()
        {
            control_findTxt c_find = new control_findTxt(rtxt_File);
            
            pnl_frmFind.Controls.Add(c_find);
            c_find.Show();
            pnl_frmFind.BringToFront();
            pnl_frmFind.Visible = true;
            pnl_frmFind.Focus();
            c_find.Focus();

            c_find.CloseRequested += (s, e) =>
            {
                pnl_frmFind.Controls.Remove(c_find);
                c_find.Dispose();
                pnl_frmFind.Visible = false;
            };

            return;
        }

        private FileInfo FileOpen(bool bMutiselect, string sFilter = "All files (*.*)|*.*")
        {
            FileInfo fi;
            OpenFileDialog fOpen = new OpenFileDialog();
            fOpen.Multiselect = bMutiselect;
            fOpen.Filter = sFilter;
            if (fOpen.ShowDialog() == DialogResult.OK)
                fi = new FileInfo(fOpen.FileName);
            else
                return null;

            return fi;
        }

        private void btn_LogSave_Click_1(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                if (rtxt_Log.Text != "")
                {
                    SaveFileDialog fSave = new SaveFileDialog();
                    fSave.Filter = "txt file (*.txt)|*.txt|All files (*.*)|*.* ";

                    if (fSave.ShowDialog() == DialogResult.OK)
                    {
                        using (StreamWriter writer = new StreamWriter(fSave.FileName, append: false, new UTF8Encoding(true)))
                        {
                            writer.Write(rtxt_Log.Text);
                            return;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("파일 저장에 실패했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            Cursor.Current = Cursors.Default;
            return;
        }


        private void ctxt_PW_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
                btn_Con.Focus();
        }

        private void txt_tbl_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true; 
                btn_TblCreate_Click(null, null);
            }
        }

        private void btn_Folder_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fd = new FolderBrowserDialog())
            {
                fd.Description = "폴더를 선택하세요";
                fd.SelectedPath = @"C:\";

                if (fd.ShowDialog() == DialogResult.OK)
                {
                    txt_Folder.Text = fd.SelectedPath;
                    dgv_Data.DataSource = null;
                }
                else return;
            }

            if (txt_Folder.Text.Length > 0)
            {
                //해당 폴더가 모두 csv 파일인지 확인
                foreach (string file in Directory.GetFiles(txt_Folder.Text))
                {
                    if (Path.GetExtension(file).ToLower() != ".csv")
                    {
                        MessageBox.Show($"선택한 폴더에 csv 파일이 아닌 파일이 존재합니다.!\r\n폴더를 다시 선택해주세요.", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        txt_Folder.Text = "csv 파일만 있는 폴더만 가능합니다.";
                        return;
                    }

                }

                Log($"폴더가 선택되었습니다. 횟수 지정 후 연속 저장 기능을 사용할 수 있습니다.");
                MessageBox.Show($"폴더가 선택되었습니다. 횟수 지정 후 연속 저장 기능을 사용할 수 있습니다.!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ctxt_cnt.Focus();
            }
        }

   

        private DataTable CheckTestData(FileInfo fi)
        {
            try
            {
                bool IsFirstRow = true;
                DataTable dt = null;

                using (StreamReader sr = new StreamReader(fi.FullName))
                {
                    string line;

                    while ((line = sr.ReadLine()) != null)
                    {
                        string[] Col = line.Split(',');

                        if (Col.Count() != 3)
                        {
                            MessageBox.Show($"데이터 검증에 실패했습니다.!!! \r\n" +
                                $"테스트용 파일은 총 3개의 컬럼(Col1(pk,varchar(15)),Col2(varchar(15)),Col3,varchar(15))으로 구성되어야 합니다.", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return null;
                        }

                        if (IsFirstRow)
                        {
                            IsFirstRow = false;
                            dt = new DataTable();
                            dt.Columns.Add("Col1", typeof(string));
                            dt.Columns.Add("Col2", typeof(string));
                            dt.Columns.Add("Col3", typeof(string));
                            continue;
                        }

                        foreach (string s in Col)
                        {
                            if (s.Length <= 15) continue;
                            else
                            {
                                MessageBox.Show($"데이터 검증에 실패했습니다.!!! \r\n" +
                                    $"테스트용 파일은 총 3개의 컬럼(Col1(pk,varchar(15)),Col2(varchar(15)),Col3,varchar(15))으로 구성되어야 합니다.\r\n" +
                                    $"잘못된 데이터 : {s}", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                return null;
                            }
                        }
                        dt.Rows.Add(Col);
                    }
                }
                return dt;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"데이터 검증에 실패했습니다.!!!\r\n {ex.Message}", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }

        }

        private async void btn_S_Data_Click(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                if (dgv_Data.Rows.Count > 0)
                {
                    //csv 저장
                    SaveFileDialog fSave = new SaveFileDialog();
                    fSave.Filter = "CSV file (*.csv)|*.csv|All files (*.*)|*.* ";
                    if (fSave.ShowDialog() == DialogResult.OK)
                    {
                        Cursor.Current = Cursors.WaitCursor;
                        DataTable dt = dgv_Data.DataSource as DataTable;
                        if (await CreateCsvFile(fSave.FileName, dt))
                        {
                            Log($"파일 저장 완료.\r\n파일 경로 : {fSave.FileName}");
                        }
                    }
                }
                else
                {
                    MessageBox.Show("저장할 내용이 없습니다.!!!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("파일 저장에 실패했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            Cursor.Current = Cursors.Default;
            return;
        }

        private void txt_Folder_TextChanged(object sender, EventArgs e)
        {
            control_Txt txt = sender as control_Txt;
            if (txt.Text == "" || txt.Text == txt.HintText)
                btn_FInsert.Enabled = false;
            else
                btn_FInsert.Enabled = true;
        }

        private void btn_S_Time_Click(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                if (dgv_Time.Rows.Count <= 0)
                {
                    MessageBox.Show("저장할 내용이 없습니다.!!!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                SaveFileDialog fSave = new SaveFileDialog();
                fSave.Filter = "csv file (*.csv)|*.csv|All files (*.*)|*.* ";

                if (fSave.ShowDialog() == DialogResult.OK)
                {
                    using (StreamWriter writer = new StreamWriter(fSave.FileName, append: false, new UTF8Encoding(true)))
                    {
                        string header = "";
                        for (int k = 1; k < dgv_Time.ColumnCount; k++)//버튼(0행)은 pass
                        {
                            header += dgv_Time.Columns[k].HeaderText;
                            if (k != dgv_Time.ColumnCount - 1)
                                header += ",";
                        }
                        writer.WriteLine(header);

                        for (int i = 0; i < dgv_Time.Rows.Count; i++)
                        {
                            string sCsv = "";

                            for (int k = 1; k < dgv_Time.ColumnCount; k++) //버튼(0행)은 pass
                            {
                                string sVal = $"\"{dgv_Time.Rows[i].Cells[k].Value ?? "".ToString()}\"";
                                if (k== dgv_Time.ColumnCount - 1)
                                    sCsv += sVal;
                                else
                                    sCsv += $"{sVal},";
                            }

                            writer.WriteLine(sCsv);
                        }

                        Log($"파일 저장 완료. \r\n 파일 경로 : {fSave.FileName}");
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("저장에 실패했습니다.!!!\r\n" + ex.Message, "알림", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            Cursor.Current = Cursors.Default;
            return;

        }

        private void dgv_Time_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {
                if (e.ColumnIndex == 0)
                {
                    frm_ChInfo fInfo = new frm_ChInfo(dgv_Time.Rows[e.RowIndex].Cells[1].Value?.ToString()??"");
                    fInfo.Show();
                }
                else return;  
            }

        }

        private void txt_Folder_TextChanged_1(object sender, EventArgs e)
        {
            TextBox txt = sender as TextBox;
            if(txt.Text == "csv 파일만 있는 폴더만 가능합니다." || txt.Text == "")
                btn_FInsert.Enabled = false;
            else
                btn_FInsert.Enabled = true;
        }
    }
}

