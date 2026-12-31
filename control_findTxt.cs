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
    public partial class control_findTxt : UserControl
    {

        public event EventHandler CloseRequested;

        private readonly RichTextBox _targetTextBox;
        private int _searchIndex = 0;
        public control_findTxt()
        {
            InitializeComponent();
        }

        public control_findTxt(RichTextBox richTextBox)
        {
            InitializeComponent();
            _targetTextBox = richTextBox;
            _searchIndex = _targetTextBox.SelectionStart;

            // RichTextBox가 포커스를 잃어도 선택 영역을 표시
            _targetTextBox.HideSelection = false;

            // 검색창이 열릴 때 검색어 입력란에 포커스
            txt_Text.Focus();
        }

    

        private void btn_search_Click(object sender, EventArgs e)
        {
            string searchText = txt_Text.Text;

            if (string.IsNullOrEmpty(searchText))
            {
                MessageBox.Show(
                    "검색할 단어를 입력하세요.",
                    "알림",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                txt_Text.Focus();
                return;
            }

            // RichTextBox.Find 메서드로 텍스트 검색
            int index = _targetTextBox.Find(searchText, _searchIndex, RichTextBoxFinds.None);

            if (index != -1)
            {
                // 텍스트를 찾은 경우: 해당 위치를 선택하고 포커스를 줌
                _targetTextBox.Select(index, searchText.Length);

                // 다음 검색을 위해 인덱스를 발견된 위치 이후로 이동
                _searchIndex = index + searchText.Length;
                btn_search.Focus();
            }
            else
            {
                // 끝까지 찾았는데 없다면 처음부터 다시 검색할지 확인
                if (_searchIndex > 0)
                {
                    _searchIndex = 0;
                    btn_search_Click(sender, e); // 처음부터 재검색 트리거
                }
                else
                {
                    MessageBox.Show("찾는 문자열이 없습니다.!", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    txt_Text.Focus();
                }
            }
        }

        private void btn_close_Click(object sender, EventArgs e)
        {
            // 검색창을 닫을 때 RichTextBox로 포커스를 돌려줌
            _targetTextBox.Focus();
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        private void txt_Text_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
                btn_search_Click(sender, e);
        }
    }
}
