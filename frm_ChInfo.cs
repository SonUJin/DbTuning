using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DbTuning
{
    public partial class frm_ChInfo : Form
    {
        public frm_ChInfo(string sCLog)
        {
            InitializeComponent();
            rtxt_CLog.Text = sCLog;
        }
    }
}
