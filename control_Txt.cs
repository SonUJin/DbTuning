using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DbTuning
{
    internal class control_Txt : TextBox
    {
        private string str_hint = "";
        [Category("HintText"), Description("TextBox 설명")]
        public string HintText
        {
            get { return str_hint; }
            set { str_hint = value; }
        }

        private bool b_First = true;

        private bool b_HintShow = true;

   
        public control_Txt()
        {
            this.MouseClick += txt_MouseClick;
            this.TextChanged += txt_dbname_TextChanged;
            this.KeyPress += txt_dbname_KeyPress;
        }

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            if (!this.DesignMode && !string.IsNullOrEmpty(this.HintText) && string.IsNullOrEmpty(this.Text))
            {
                HintShow();
                ForeColor = Color.Gray;
            }
        }

        public void HintShow()
        {
            this.Text = HintText;
            this.ForeColor = Color.Gray;
            b_HintShow = true;
        }

        public void HintHide()
        {
            this.Text = "";
            this.ForeColor = Color.Black;
            b_HintShow = false;
        }


        private void txt_MouseClick(object sender, MouseEventArgs e)
        {
            control_Txt txt = sender as control_Txt;

            if (b_HintShow) HintHide();
            else
            {
                if (txt.Text.Length > 0)
                    return;
                else HintShow();
            }
        }

        private void txt_dbname_TextChanged(object sender, EventArgs e)
        {
            control_Txt txt = sender as control_Txt;

            if (txt.Text.Length == 0)
            {
                if (!b_HintShow)
                    HintShow();
                else
                    HintHide();
            }
        }

        private void txt_dbname_KeyPress(object sender, KeyPressEventArgs e)
        {
            control_Txt txt = sender as control_Txt;

            if (txt.Text == txt.HintText)
            {
                HintHide();
            }
        }


    }
}
