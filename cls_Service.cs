using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DbTuning
{
    public class DatabaseServiceInfo
    {
        public string DbType { get; set; }
        public string ServiceName { get; set; }
        public string DisplayName { get; set; }
        public string DisplayText
        {
            get
            {
                return string.Format(
                    "{0}",
                    ServiceName);



            }
        }
    }
    public class cls_Service
    {
        // Windows 서비스 재시작
        //관리자 권한 필요
        public static void RestartService(string serviceName, int timeoutMilliseconds)
        {

            using (ServiceController service = new ServiceController(serviceName))
            {
                TimeSpan timeout = TimeSpan.FromMilliseconds(timeoutMilliseconds);

                service.Refresh();

                if (service.Status != ServiceControllerStatus.Stopped &&
                    service.Status != ServiceControllerStatus.StopPending)
                {
                    service.Stop();
                }

                service.WaitForStatus(
                    ServiceControllerStatus.Stopped,
                    timeout);

                service.Start();

                service.WaitForStatus(
                    ServiceControllerStatus.Running,
                    timeout);
            }
        }

        //특정 서비스 조회
        public static string FindDatabaseServiceName(cls_Global.DbType dbType)
        {
            ServiceController[] services = ServiceController.GetServices();

            foreach (ServiceController service in services)
            {
                string serviceName = service.ServiceName.ToLower();
                string displayName = service.DisplayName.ToLower();

                switch (dbType)
                {
                    case cls_Global.DbType.PostGreSql:
                        if (serviceName.Contains("postgres") ||
                       displayName.Contains("postgres"))
                        {
                            return service.ServiceName;
                        }
                        break;
                    case cls_Global.DbType.MySql:
                        if (serviceName.Contains("mysql") ||
                      displayName.Contains("mysql"))
                        {
                            return service.ServiceName;
                        }
                        break;
                }
            }

            return "";
        }

        #region 서비스 목록 조회
        public static void LoadDbServices(ComboBox comboBox, string str_dbType)
        {
            try
            {
                List<DatabaseServiceInfo> services =
                    GetDbServiceList(str_dbType);

                comboBox.DataSource = null;

                if (services.Count == 0)
                {
                    comboBox.Items.Clear();
                    comboBox.Enabled = false;

                    return;
                }

                comboBox.DisplayMember = "DisplayText";
                comboBox.ValueMember = "ServiceName";
                comboBox.DataSource = services;

                comboBox.Enabled = true;

                // 첫 번째 서비스 선택
                comboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                comboBox.DataSource = null;
                comboBox.Items.Clear();
                comboBox.Enabled = false;

                MessageBox.Show(
                    "DB 서비스 목록을 가져오는 중 오류가 발생했습니다.\r\n\r\n" +
                    ex.Message,
                    "알림",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        public static List<DatabaseServiceInfo> GetDbServiceList(string str_dbType)
        {
            List<DatabaseServiceInfo> result =
                new List<DatabaseServiceInfo>();

            result.Add(
                       new DatabaseServiceInfo
                       {
                           DbType = "",
                           ServiceName = "선택",
                           DisplayName = "선택",
                           // PathName = pathName
                       });

            string query =
                "SELECT Name, DisplayName, PathName " +
                "FROM Win32_Service";

            using (ManagementObjectSearcher searcher =
                new ManagementObjectSearcher(query))
            {
                foreach (ManagementObject obj in searcher.Get())
                {
                    string serviceName =
                        Convert.ToString(obj["Name"]);

                    string displayName =
                        Convert.ToString(obj["DisplayName"]);

                    string pathName =
                        Convert.ToString(obj["PathName"]);

                    cls_Global.DbType dbType = new cls_Global.DbType();

                    if (str_dbType == cls_Global.DbType.PostGreSql.ToString())
                    {
                        // PostgreSQL 확인
                        if (!ContainsIgnoreCase(serviceName, "postgres") ||
                            !ContainsIgnoreCase(displayName, "postgres") ||
                            !ContainsIgnoreCase(pathName, "postgres"))
                       continue;
                    }
                    else if (str_dbType == cls_Global.DbType.MySql.ToString())
                    {
                        // MySQL 확인
                        if (!ContainsIgnoreCase(serviceName, "mysql") ||
                                !ContainsIgnoreCase(displayName, "mysql") ||
                                !ContainsIgnoreCase(pathName, "mysqld"))
                            continue;
                    }
                    else
                        continue;


                    result.Add(
                        new DatabaseServiceInfo
                        {
                            DbType = str_dbType,
                            ServiceName = serviceName,
                            DisplayName = displayName,
                        });
                }
            }

            // DB 종류 → 서비스 이름 순으로 정렬
            result.Sort(
                delegate (
                    DatabaseServiceInfo x,
                    DatabaseServiceInfo y)
                {
                    int compare =
                        string.Compare(
                            x.DbType.ToString(),
                            y.DbType.ToString(),
                            StringComparison.OrdinalIgnoreCase);

                    if (compare != 0)
                        return compare;

                    return string.Compare(
                        x.ServiceName,
                        y.ServiceName,
                        StringComparison.OrdinalIgnoreCase);
                });

            return result;
        }

        public static bool ContainsIgnoreCase(
          string source,
          string value)
        {
            if (string.IsNullOrEmpty(source))
                return false;

            return source.IndexOf(
                value,
                StringComparison.OrdinalIgnoreCase) >= 0;
        }

        #endregion
    }
}
