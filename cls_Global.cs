using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DbTuning
{
    public class cls_Global
    {
        public cls_Global() { }

        public enum DbType
        {
            MySql = 0,
            PostGreSql = 1
        }
        public string str_dbName;
        public string str_dbIp;
        public string str_dbPort;
        public string str_dbId;
        public string str_dbPw;
        public cls_PostGreSql PgDb;
        public cls_MySql MyDb;

        public bool Db_Open(DbType db)
        {
            bool bRslt = false;

            if (db == DbType.MySql)
            {
                // MySql 연결 코드
                MyDb = new cls_MySql();
                bRslt = MyDb.MyConnect(str_dbIp, str_dbPort, str_dbId, str_dbPw, str_dbName);
            }
            else if(db == DbType.PostGreSql)
            {
                // PostGreSql 연결 코드
                PgDb = new cls_PostGreSql();
                bRslt = PgDb.pgConnect(str_dbIp, str_dbPort, str_dbId, str_dbPw, str_dbName);
            }

                return bRslt;
        }

   
    }
}


