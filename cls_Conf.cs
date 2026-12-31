using Google.Protobuf.WellKnownTypes;
using Org.BouncyCastle.Asn1.X500;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Net.Mime.MediaTypeNames;
using System.Text.RegularExpressions;

namespace DbTuning
{
    public class Conf_Contents
    { 
        public string sItem { get; set; }
        public string sValue { get; set; }
        
        public string sLine { get; set; }
        public int lineNum { get; set; }

    }
    public class Conf_Changes
    {
        public string sItem { get; set; }
        public string sOldValue { get; set; }
        public string sNewValue { get; set; }
        public int iNum { get; set; } // 기존 값이 있었다가 뉴에서 라인 자체가 삭제되었다면 기존 라인번호가 필요.
        public string sLog { get; set; }
    }

    public class cls_Conf
    {
  
        public static Dictionary<string, Conf_Contents> ParseConfig(string stxt)
        {
            Dictionary<string, Conf_Contents> rsult = new Dictionary<string, Conf_Contents>();

            string[] lines = stxt.Split(
                new[] { "\r\n", "\n" },
                StringSplitOptions.None);

            string section = "";

            for (int i = 0; i < lines.Count(); i++)
            {
                Conf_Contents cf = new Conf_Contents();

                string line = lines[i].Trim();

                // 빈 줄, 주석 제외
                if (string.IsNullOrWhiteSpace(line) ||
                    line.StartsWith(";"))
                {
                    continue;
                }
                else if (line == "#") continue;
                else if (Regex.IsMatch(line, @"^#\s*-+$"))
                     continue;
                else if (line.StartsWith("[")) //mysql의 경우 섹션.
                {
                    section = line.Substring(1, line.Length - 1);
                    continue;
                }

                var tmp = line.Split('=');

                if (tmp[0].StartsWith("#"))
                {
                    tmp[0] = tmp[0].Substring(1).Trim();
                    cf.sItem = tmp[0];
                    cf.sValue = line;
                    cf.sLine = line;
                    cf.lineNum = i + 1;

                    rsult[cf.sItem] = cf;
                    continue;

                }

                if (tmp.Count() == 2)
                {
                    cf.sItem = tmp[0].Trim(); 
                    cf.sValue = tmp[1];
                    cf.sLine = line;
                    cf.lineNum = i + 1;
                }
                else if (tmp.Count() == 1)
                {
                    cf.sItem = tmp[0].Trim();
                    cf.sValue = "";
                    cf.sLine = line;
                    cf.lineNum = i + 1;
                }

                if (rsult.ContainsKey(cf.sItem))
                {
                    cf.sItem = $"{section}_" + cf.sItem;
                }

                rsult[cf.sItem] = cf;
            }

            return rsult;
        }

        public static List<Conf_Changes> GetConfChanges(string sOld, string sNew)
        {
            List<Conf_Changes> rsult = new List<Conf_Changes>();
            Dictionary<string, Conf_Contents> dic_Old = ParseConfig(sOld);
            Dictionary<string, Conf_Contents> dic_New = ParseConfig(sNew);

            var allKeys = dic_Old.Keys.Union(dic_New.Keys,StringComparer.OrdinalIgnoreCase);

            foreach (string key in allKeys)
            {
                dic_Old.TryGetValue(key, out Conf_Contents oldConf);
                dic_New.TryGetValue(key, out Conf_Contents newConf);

                string slog = string.Empty;
                int num;

                //주석도 Conf_Contents에 포함됨. 주석제외 sItem, 주석포함 전체 sValue.sLine 
                string sOldVal = string.Empty;
                string sNewVal = string.Empty;

                if (oldConf == null)
                {
                    num = newConf.lineNum;
                    sOldVal = "(내용없음)";
                    slog += $"(내용없음)\r\n    ▶ ";
                }
                else
                {
                    sOldVal = oldConf.sValue;
                    slog += $"{oldConf.sLine}\r\n    ▶ "; //
                }

                if (newConf == null)
                {
                    sNewVal = "(내용없음)";
                    num = oldConf.lineNum;
                    slog += $"(내용없음)\r\n";
                }
                else
                {
                    num = newConf.lineNum;
                    sNewVal = newConf.sValue;
                    slog += $"{newConf.sLine}\r\n";
                }

                if (!string.Equals(
                    sOldVal,
                    sNewVal,
                    StringComparison.Ordinal))
                {
                    rsult.Add(new Conf_Changes
                    {
                        sItem = key,
                        sOldValue = sOldVal,
                        sNewValue = sNewVal,
                        sLog = slog, 
                        iNum = num // 기존 값이 있었다가 뉴에서 라인 자체가 삭제되었다면 기존 라인번호가 필요.

                    });
                }

            }

            rsult = rsult.OrderBy(x => x.iNum).ToList();

            return rsult;
        }

    }
}

